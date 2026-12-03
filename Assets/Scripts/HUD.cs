using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interface complète du jeu (uGUI + TextMeshPro), construite entièrement par code.
/// Aucun câblage dans l'inspecteur : le HUD s'ajoute tout seul à chaque chargement de scène
/// contenant un <see cref="Survival"/>. On peut aussi le poser à la main sur un GameObject.
///
/// Hiérarchie de l'information :
///  - permanent    : besoins vitaux (bas gauche), arme et munitions (bas droite), boussole du refuge (haut), viseur ;
///  - contextuel   : endurance (seulement si entamée), saignement, objet ciblé, messages de retour, alerte dégâts ;
///  - à la demande : sac et fabrication (Tab), pause et commandes (Échap).
/// Chaque signal critique combine couleur + texte (+ clignotement), jamais la couleur seule,
/// et tous les textes reposent sur un fond sombre pour rester lisibles sur décor clair ou foncé.
/// </summary>
public class HUD : MonoBehaviour
{
    // ---------------------------------------------------------------- Palette
    static readonly Color PanelBg = new Color(0.07f, 0.08f, 0.07f, 0.82f);
    static readonly Color SlotBg = new Color(0.14f, 0.15f, 0.13f, 0.95f);
    static readonly Color Ink = new Color(0.95f, 0.93f, 0.87f);
    static readonly Color Muted = new Color(0.66f, 0.65f, 0.58f);
    static readonly Color Accent = new Color(0.91f, 0.80f, 0.49f);
    static readonly Color Danger = new Color(0.93f, 0.30f, 0.27f);
    static readonly Color Warn = new Color(0.96f, 0.63f, 0.22f);
    static readonly Color Good = new Color(0.52f, 0.78f, 0.42f);

    static readonly Color HealthCol = new Color(0.86f, 0.27f, 0.25f);
    static readonly Color HungerCol = new Color(0.90f, 0.62f, 0.25f);
    static readonly Color ThirstCol = new Color(0.33f, 0.62f, 0.90f);
    static readonly Color StaminaCol = new Color(0.85f, 0.85f, 0.78f);

    const float Critical = 25f;
    const float ToastDuration = 2.8f;
    const int MaxToasts = 3;
    const float CompassHalfWidth = 200f;

    // ---------------------------------------------------------------- Auto-installation
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Survival.Instance == null || FindAnyObjectByType<HUD>() != null) return;
        new GameObject("HUD").AddComponent<HUD>();
    }

    // ---------------------------------------------------------------- Références UI
    Survival _bound;
    RectTransform _root;
    Image _damageFlash;
    GameObject _hudLayer;

    class VitalRow
    {
        public CanvasGroup group;
        public Image fill;
        public TextMeshProUGUI label, value, state;
        public Color color;
    }
    VitalRow _health, _hunger, _thirst, _stamina;
    GameObject _bleedBadge;
    TextMeshProUGUI _bleedText, _consumables;

    TextMeshProUGUI _weaponName, _ammoBig, _ammoReserve, _weaponHint;
    Image _slotPistol, _slotAxe;
    TextMeshProUGUI _slotPistolText, _slotAxeText;

    GameObject _compass;
    RectTransform _compassMarker;
    TextMeshProUGUI _compassLeft, _compassRight, _compassLabel;

    Image _crossOuter, _crossInner;
    GameObject _prompt;
    TextMeshProUGUI _promptText, _promptWarn;

    RectTransform _toastStack;
    readonly List<(GameObject go, CanvasGroup cg, float t)> _toasts = new List<(GameObject, CanvasGroup, float)>();

    GameObject _inventory;
    TextMeshProUGUI _invHeader;
    readonly List<(Image frame, Image bg, TextMeshProUGUI name, TextMeshProUGUI count, TextMeshProUGUI tag, Button button)> _slots
        = new List<(Image, Image, TextMeshProUGUI, TextMeshProUGUI, TextMeshProUGUI, Button)>();
    TextMeshProUGUI _detailName, _detailDesc, _detailState;
    Button _btnUse, _btnEquip, _btnDrop, _btnCraft;
    TextMeshProUGUI _btnUseText, _btnEquipText, _btnDropText;
    TextMeshProUGUI _craftWood, _craftStone, _craftStatus;
    ItemKind? _selected;

    GameObject _pause, _end;
    TextMeshProUGUI _endTitle, _endBody;
    float _endTime = -1f;
    bool _lastDamageWasHit;

    // ---------------------------------------------------------------- Cycle de vie
    void Awake()
    {
        EnsureEventSystem();
        BuildCanvas();
        BuildVitals();
        BuildWeapon();
        BuildCompass();
        BuildCenter();
        BuildToasts();
        BuildInventory();
        BuildPause();
        BuildEnd();
    }

    void OnEnable() => Bind();
    void Start() => Bind(); // si le HUD est posé dans la scène avant que Survival ne s'initialise

    void Bind()
    {
        if (_bound != null || Survival.Instance == null) return;
        _bound = Survival.Instance;
        _bound.Changed += Refresh;
        _bound.Feedback += OnFeedback;
        _bound.Damaged += OnDamaged;
        _bound.InventoryRequested += OnInventoryRequested;
        _bound.PauseRequested += OnPauseRequested;
        Refresh(); // affichage immédiat, sans attendre le premier événement
    }

    void OnDisable()
    {
        if (_bound == null) return;
        _bound.Changed -= Refresh;
        _bound.Feedback -= OnFeedback;
        _bound.Damaged -= OnDamaged;
        _bound.InventoryRequested -= OnInventoryRequested;
        _bound.PauseRequested -= OnPauseRequested;
        _bound = null;
    }

    void Update()
    {
        // Les animations d'UI utilisent le temps réel pour continuer pendant la pause.
        float dt = Time.unscaledDeltaTime;

        if (_damageFlash.color.a > 0f)
        {
            var c = _damageFlash.color;
            c.a = Mathf.Max(0f, c.a - dt * 1.6f);
            _damageFlash.color = c;
        }

        for (int i = _toasts.Count - 1; i >= 0; i--)
        {
            var (go, cg, t) = _toasts[i];
            t -= dt;
            cg.alpha = Mathf.Clamp01(t / 0.4f);
            if (t <= 0f) { Destroy(go); _toasts.RemoveAt(i); }
            else _toasts[i] = (go, cg, t);
        }
    }

    // ---------------------------------------------------------------- Événements
    void OnInventoryRequested()
    {
        var s = _bound;
        if (s.Paused || s.Dead || s.Won) return;
        s.SetMenuOpen(!s.InventoryOpen);
    }

    void OnPauseRequested()
    {
        var s = _bound;
        if (s.InventoryOpen) { s.SetMenuOpen(false); return; } // Échap ferme d'abord le sac
        s.SetPaused(!s.Paused);
    }

    void OnDamaged(float amount)
    {
        // La perte continue (faim, soif, saignement) arrive par petites valeurs chaque frame.
        _lastDamageWasHit = amount >= 1f;
        if (!_lastDamageWasHit) return;
        _damageFlash.color = new Color(Danger.r, 0f, 0f, Mathf.Clamp(0.15f + amount / 60f, 0.15f, 0.45f));
    }

    void OnFeedback(string message, bool success)
    {
        message = Rephrase(message);
        if (!string.IsNullOrEmpty(message)) ShowToast(message, success);
    }

    /// <summary>Complète les messages bruts du jeu pour qu'ils disent quoi faire ensuite.</summary>
    string Rephrase(string msg)
    {
        var s = _bound;
        switch (msg)
        {
            case "Attaque": return null; // déjà visible via le compteur de munitions
            case "Sac plein": return $"Sac plein ({s.Occupied}/{s.Capacity}) : déposez un objet depuis le sac (Tab)";
            case "Chargeur vide":
                return s.Count(ItemKind.Ammo) > 0 ? "Chargeur vide : [R] pour recharger"
                    : s.Count(ItemKind.Axe) > 0 ? "Plus de munitions : passez à la hache [2]"
                    : "Plus de munitions : fabriquez une hache (Tab)";
            case "Il faut 2 bois et 1 pierre":
                return $"Hache impossible : bois {s.Count(ItemKind.Wood)}/2, pierre {s.Count(ItemKind.Stone)}/1";
            case "Recharge impossible : chargeur plein ou réserve vide":
                return s.Loaded >= s.MagazineSize ? "Chargeur déjà plein" : "Aucune munition en réserve";
            case "Objet absent": return "Vous n'en avez pas dans le sac";
            case "Objet non équipable":
                return s.Count(ItemKind.Axe) == 0 ? "Pas de hache : fabriquez-en une (Tab)" : "Cet objet ne s'équipe pas";
            case "Objet équipé": return "Impossible de déposer l'arme en main";
            default: return msg;
        }
    }

    // ---------------------------------------------------------------- Rafraîchissement
    void Refresh()
    {
        var s = _bound;
        if (s == null) return;

        bool ended = s.Dead || s.Won;
        _hudLayer.SetActive(!ended && !s.Paused);
        _inventory.SetActive(s.InventoryOpen && !ended && !s.Paused);
        _pause.SetActive(s.Paused && !ended);
        _end.SetActive(ended);

        if (ended) { RefreshEnd(s); return; }
        if (s.Paused) return;

        float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
        RefreshVitals(s, pulse);
        RefreshWeapon(s, pulse);
        RefreshCompass(s);
        RefreshCenter(s);
        if (s.InventoryOpen) RefreshInventory(s);
    }

    void RefreshVitals(Survival s, float pulse)
    {
        SetVital(_health, s.Health, pulse, "CRITIQUE", "");
        SetVital(_hunger, s.Hunger, pulse, "AFFAMÉ", "VIDE (santé -)");
        SetVital(_thirst, s.Thirst, pulse, "ASSOIFFÉ", "VIDE (santé -)");
        SetVital(_stamina, s.Stamina, 1f, "ÉPUISÉ", "ÉPUISÉ");

        // L'endurance n'apparaît que lorsqu'elle est entamée.
        float target = s.Stamina < 99.5f ? 1f : 0f;
        _stamina.group.alpha = Mathf.MoveTowards(_stamina.group.alpha, target, Time.unscaledDeltaTime * 3f);

        _bleedBadge.SetActive(s.Bleeding);
        if (s.Bleeding)
        {
            int b = s.Count(ItemKind.Bandage);
            Set(_bleedText, b > 0 ? $"SAIGNEMENT  -  [H] bandage ({b})" : "SAIGNEMENT  -  aucun bandage !");
            _bleedText.alpha = pulse;
        }

        Set(_consumables,
            $"{Key("H", s.Count(ItemKind.Bandage))} Bandage ×{s.Count(ItemKind.Bandage)}     " +
            $"{Key("J", s.Count(ItemKind.Water))} Eau ×{s.Count(ItemKind.Water)}     " +
            $"{Key("K", s.Count(ItemKind.Food))} Ration ×{s.Count(ItemKind.Food)}");
    }

    static string Key(string k, int count) => count > 0 ? $"<color=#E8CC7D>[{k}]</color>" : $"<color=#6E6C62>[{k}]</color>";

    static void SetVital(VitalRow r, float v, float pulse, string lowWord, string emptyWord)
    {
        r.fill.fillAmount = v / 100f;
        Set(r.value, Mathf.CeilToInt(v).ToString());
        bool empty = v <= 0f && emptyWord.Length > 0;
        bool low = v < Critical;
        Set(r.state, empty ? emptyWord : low ? lowWord : "");
        Color c = low ? Color.Lerp(r.color, Danger, 0.5f) : r.color;
        r.fill.color = low ? new Color(c.r, c.g, c.b, pulse) : c;
        r.label.color = low ? Danger : Ink;
        r.value.color = low ? Danger : Ink;
    }

    void RefreshWeapon(Survival s, float pulse)
    {
        bool pistol = s.Equipped == ItemKind.Pistol;
        bool hasAxe = s.Count(ItemKind.Axe) > 0;
        int reserve = s.Count(ItemKind.Ammo);
        Set(_weaponName, s.NameOf(s.Equipped).ToUpper());

        if (pistol)
        {
            Set(_ammoBig, $"{s.Loaded}<size=55%><color=#A8A694> / {s.MagazineSize}</color></size>");
            _ammoBig.color = s.Loaded == 0 ? Danger : Ink;
            Set(_ammoReserve, $"Réserve : {reserve}");
            if (s.Loaded == 0)
            {
                Set(_weaponHint, reserve > 0 ? "CHARGEUR VIDE  -  [R] recharger"
                    : hasAxe ? "PLUS DE MUNITIONS  -  [2] hache" : "PLUS DE MUNITIONS");
                _weaponHint.color = Danger;
                _weaponHint.alpha = pulse;
            }
            else
            {
                Set(_weaponHint, s.Loaded < s.MagazineSize && reserve > 0 ? "[R] recharger" : "");
                _weaponHint.color = Muted;
            }
        }
        else
        {
            Set(_ammoBig, "<size=55%>Mêlée</size>");
            _ammoBig.color = Ink;
            Set(_ammoReserve, $"Munitions : {reserve}");
            Set(_weaponHint, "Portée courte : approchez-vous");
            _weaponHint.color = Muted;
        }

        SetSlot(_slotPistol, _slotPistolText, "1", "Pistolet", s.Count(ItemKind.Pistol) > 0, pistol);
        SetSlot(_slotAxe, _slotAxeText, "2", "Hache", hasAxe, s.Equipped == ItemKind.Axe);
    }

    static void SetSlot(Image bg, TextMeshProUGUI text, string key, string name, bool owned, bool active)
    {
        bg.color = active ? Accent : SlotBg;
        Set(text, owned ? $"[{key}] {name}" : $"[{key}] -");
        text.color = active ? new Color(0.1f, 0.1f, 0.08f) : owned ? Ink : Muted;
    }

    void RefreshCompass(Survival s)
    {
        _compass.SetActive(s.Refuge != null);
        if (!s.Refuge) return;

        Vector3 to = s.Refuge.position - s.transform.position; to.y = 0f;
        Vector3 fwd = s.transform.forward; fwd.y = 0f;
        float angle = Vector3.SignedAngle(fwd, to, Vector3.up);

        _compassMarker.anchoredPosition = new Vector2(Mathf.Clamp(angle / 90f, -1f, 1f) * CompassHalfWidth, 0f);
        _compassMarker.gameObject.SetActive(Mathf.Abs(angle) <= 90f);
        _compassLeft.gameObject.SetActive(angle < -90f);
        _compassRight.gameObject.SetActive(angle > 90f);

        float d = s.RefugeDistance;
        Set(_compassLabel, d < 12f ? $"REFUGE  ·  {d:0} m  -  entrez dans la tour" : $"REFUGE  ·  {d:0} m");
    }

    void RefreshCenter(Survival s)
    {
        bool aiming = !s.MenuOpen;
        _crossOuter.gameObject.SetActive(aiming);

        var target = s.Target;
        bool hasTarget = aiming && target != null;
        _crossInner.color = hasTarget ? Accent : Ink;
        _prompt.SetActive(hasTarget);
        if (!hasTarget) return;

        Set(_promptText, $"<color=#E8CC7D>[E]</color> Ramasser  {s.NameOf(target.Kind)} ×{target.Quantity}");
        bool full = s.Count(target.Kind) == 0 && s.Occupied >= s.Capacity;
        _promptWarn.gameObject.SetActive(full);
        if (full) Set(_promptWarn, $"Sac plein ({s.Occupied}/{s.Capacity}) : déposez un objet (Tab)");
    }

    void RefreshInventory(Survival s)
    {
        Set(_invHeader, $"SAC  <color=#A8A694>{s.Occupied} / {s.Capacity} emplacements</color>");

        if (_selected.HasValue && s.Count(_selected.Value) == 0) _selected = null;
        if (!_selected.HasValue && s.Items.Count > 0) _selected = s.Items[0].kind;

        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            bool filled = i < s.Items.Count;
            slot.button.interactable = filled;
            if (!filled)
            {
                Set(slot.name, "vide"); slot.name.color = Muted;
                Set(slot.count, ""); Set(slot.tag, "");
                slot.frame.color = Color.clear;
                slot.bg.color = new Color(SlotBg.r, SlotBg.g, SlotBg.b, 0.45f);
                continue;
            }
            var st = s.Items[i];
            bool equipped = s.Equipped == st.kind;
            Set(slot.name, s.NameOf(st.kind)); slot.name.color = Ink;
            Set(slot.count, $"×{st.count}");
            Set(slot.tag, equipped ? "EN MAIN" : "");
            slot.frame.color = _selected == st.kind ? Accent : Color.clear;              // sélection = cadre
            slot.bg.color = equipped ? new Color(0.30f, 0.27f, 0.17f, 1f) : SlotBg;     // en main = fond + étiquette
        }

        RefreshDetails(s);
        RefreshCraft(s);
    }

    void RefreshDetails(Survival s)
    {
        if (!_selected.HasValue)
        {
            Set(_detailName, "Sac vide");
            Set(_detailDesc, "Visez un objet au sol et appuyez sur [E] pour le ramasser.");
            Set(_detailState, "");
            _btnUse.gameObject.SetActive(false);
            _btnEquip.gameObject.SetActive(false);
            _btnDrop.gameObject.SetActive(false);
            return;
        }

        var k = _selected.Value;
        int n = s.Count(k);
        bool equipped = s.Equipped == k;
        Set(_detailName, $"{s.NameOf(k)}  <color=#A8A694>×{n}</color>");
        Set(_detailDesc, Describe(k));
        Set(_detailState, equipped ? "EN MAIN" : "");

        bool consumable = k == ItemKind.Water || k == ItemKind.Food || k == ItemKind.Bandage;
        bool equippable = k == ItemKind.Axe || k == ItemKind.Pistol;

        _btnUse.gameObject.SetActive(consumable);
        if (consumable)
        {
            string reason = UseBlocker(s, k);
            _btnUse.interactable = reason == null;
            Set(_btnUseText, reason ?? "Utiliser");
        }

        _btnEquip.gameObject.SetActive(equippable);
        if (equippable)
        {
            _btnEquip.interactable = !equipped;
            Set(_btnEquipText, equipped ? "Déjà en main" : "Équiper");
        }

        _btnDrop.gameObject.SetActive(true);
        bool dropBlocked = equipped && n == 1;
        _btnDrop.interactable = !dropBlocked;
        Set(_btnDropText, dropBlocked ? "En main : non déposable" : "Déposer 1 au sol");
    }

    static string UseBlocker(Survival s, ItemKind k)
    {
        switch (k)
        {
            case ItemKind.Water: return s.Thirst >= 100f ? "Soif déjà étanchée" : null;
            case ItemKind.Food: return s.Hunger >= 100f ? "Déjà rassasié" : null;
            case ItemKind.Bandage: return s.Health >= 100f && !s.Bleeding ? "Aucun soin nécessaire" : null;
        }
        return null;
    }

    static string Describe(ItemKind k) => k switch
    {
        ItemKind.Water => "Boire : +40 hydratation.\nRaccourci en jeu : [J]",
        ItemKind.Food => "Manger : +35 satiété.\nRaccourci en jeu : [K]",
        ItemKind.Bandage => "Soigner : +30 santé et arrête le saignement.\nRaccourci en jeu : [H]",
        ItemKind.Wood => "Matériau de fabrication.\n2 bois + 1 pierre = hache.",
        ItemKind.Stone => "Matériau de fabrication.\n2 bois + 1 pierre = hache.",
        ItemKind.Ammo => "Munitions de pistolet.\nRechargez en jeu avec [R].",
        ItemKind.Axe => "Arme de mêlée : portée courte, frappe forte.\nRaccourci en jeu : [2]",
        _ => "Arme à distance, chargeur de 6 balles.\nRaccourci en jeu : [1]",
    };

    void RefreshCraft(Survival s)
    {
        int wood = s.Count(ItemKind.Wood), stone = s.Count(ItemKind.Stone);
        Set(_craftWood, Requirement("Bois", wood, 2));
        Set(_craftStone, Requirement("Pierre", stone, 1));

        string blocker = null;
        if (wood < 2 || stone < 1) blocker = "Matériaux manquants : fouillez les cabanes";
        else if (s.Count(ItemKind.Axe) == 0 && s.Occupied >= s.Capacity) blocker = "Sac plein : libérez un emplacement";

        _btnCraft.interactable = blocker == null;
        Set(_craftStatus, blocker ?? (s.Count(ItemKind.Axe) > 0 ? "Prêt (vous avez déjà une hache)" : "Prêt à fabriquer"));
        _craftStatus.color = blocker == null ? Good : Warn;
    }

    static string Requirement(string name, int have, int need) => have >= need
        ? $"<color=#84C76B>OK</color>  {name}  {have}/{need}"
        : $"<color=#EE4D45>MANQUE</color>  {name}  {have}/{need}";

    void RefreshEnd(Survival s)
    {
        if (_endTime < 0f) _endTime = Time.timeSinceLevelLoad;
        int t = Mathf.FloorToInt(_endTime);
        string time = $"{t / 60}:{t % 60:00}";
        if (s.Won)
        {
            Set(_endTitle, "REFUGE ATTEINT");
            _endTitle.color = Good;
            Set(_endBody, $"Vous avez survécu {time}.\nSanté restante : {Mathf.CeilToInt(s.Health)}");
        }
        else
        {
            Set(_endTitle, "VOUS ÊTES MORT");
            _endTitle.color = Danger;
            string cause = _lastDamageWasHit ? "Tué par un hostile."
                : s.Bleeding ? "Le saignement n'a pas été soigné (bandage : [H])."
                : "Faim ou soif à zéro : la santé a fondu.";
            Set(_endBody, $"{cause}\nTemps de survie : {time}   ·   Refuge à {s.RefugeDistance:0} m");
        }
    }

    // ---------------------------------------------------------------- Construction
    void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        es.transform.SetParent(transform, false);
    }

    void BuildCanvas()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        _root = (RectTransform)transform;

        _damageFlash = Img("Damage flash", _root, new Color(0, 0, 0, 0));
        Stretch(_damageFlash.rectTransform);

        var layer = NewRect("HUD layer", _root);
        Stretch(layer);
        _hudLayer = layer.gameObject;
    }

    void BuildVitals()
    {
        var panel = Img("Vitals", _hudLayer.transform, PanelBg).rectTransform;
        Place(panel, Vector2.zero, Vector2.zero, new Vector2(32, 32), new Vector2(580, 214));
        var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 14, 14);
        layout.spacing = 6;
        layout.childControlHeight = layout.childControlWidth = true;
        layout.childForceExpandHeight = false;

        _health = Vital(panel, "SANTÉ", HealthCol);
        _hunger = Vital(panel, "SATIÉTÉ", HungerCol);
        _thirst = Vital(panel, "HYDRATATION", ThirstCol);
        _stamina = Vital(panel, "ENDURANCE", StaminaCol);
        _stamina.group.alpha = 0f;

        _consumables = Txt("Consumables", panel, 19, Muted, TextAlignmentOptions.Left);
        Height(_consumables.gameObject, 30);

        var bleed = Img("Bleeding", _hudLayer.transform, new Color(0.40f, 0.05f, 0.05f, 0.92f)).rectTransform;
        Place(bleed, Vector2.zero, Vector2.zero, new Vector2(32, 256), new Vector2(580, 44));
        _bleedText = Txt("Text", bleed, 22, Ink, TextAlignmentOptions.Center);
        _bleedText.fontStyle = FontStyles.Bold;
        Stretch(_bleedText.rectTransform);
        _bleedBadge = bleed.gameObject;
    }

    VitalRow Vital(Transform parent, string name, Color color)
    {
        var row = NewRect(name, parent);
        Height(row.gameObject, 30);
        var r = new VitalRow { color = color, group = row.gameObject.AddComponent<CanvasGroup>() };

        r.label = Txt("Label", row, 20, Ink, TextAlignmentOptions.Left);
        r.label.text = name;
        r.label.fontStyle = FontStyles.Bold;
        r.label.textWrappingMode = TextWrappingModes.NoWrap;
        Place(r.label.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(176, 30));

        var back = Img("Bar", row, new Color(0, 0, 0, 0.55f)).rectTransform;
        Place(back, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(178, 0), new Vector2(190, 14));
        r.fill = Img("Fill", back, color);
        r.fill.sprite = WhiteSprite();
        r.fill.type = Image.Type.Filled;
        r.fill.fillMethod = Image.FillMethod.Horizontal;
        Stretch(r.fill.rectTransform, 2);

        r.value = Txt("Value", row, 20, Ink, TextAlignmentOptions.Right);
        r.value.fontStyle = FontStyles.Bold;
        Place(r.value.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(372, 0), new Vector2(40, 30));

        r.state = Txt("State", row, 16, Danger, TextAlignmentOptions.Left);
        r.state.fontStyle = FontStyles.Bold;
        r.state.textWrappingMode = TextWrappingModes.NoWrap;
        Place(r.state.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(420, 0), new Vector2(124, 30));
        return r;
    }

    void BuildWeapon()
    {
        var panel = Img("Weapon", _hudLayer.transform, PanelBg).rectTransform;
        Place(panel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 32), new Vector2(360, 214));

        _weaponName = Txt("Name", panel, 20, Accent, TextAlignmentOptions.TopLeft);
        _weaponName.fontStyle = FontStyles.Bold;
        Place(_weaponName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -12), new Vector2(160, 28));

        _ammoReserve = Txt("Reserve", panel, 19, Muted, TextAlignmentOptions.TopRight);
        Place(_ammoReserve.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -14), new Vector2(160, 26));

        _ammoBig = Txt("Ammo", panel, 56, Ink, TextAlignmentOptions.TopLeft);
        _ammoBig.fontStyle = FontStyles.Bold;
        Place(_ammoBig.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -40), new Vector2(300, 64));

        _weaponHint = Txt("Hint", panel, 18, Muted, TextAlignmentOptions.Left);
        _weaponHint.fontStyle = FontStyles.Bold;
        _weaponHint.textWrappingMode = TextWrappingModes.NoWrap;
        Place(_weaponHint.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -110), new Vector2(324, 28));

        (_slotPistol, _slotPistolText) = HotbarSlot(panel, new Vector2(18, 16));
        (_slotAxe, _slotAxeText) = HotbarSlot(panel, new Vector2(186, 16));
    }

    static (Image, TextMeshProUGUI) HotbarSlot(Transform parent, Vector2 pos)
    {
        var bg = Img("Slot", parent, SlotBg);
        Place(bg.rectTransform, Vector2.zero, Vector2.zero, pos, new Vector2(156, 46));
        var t = Txt("Text", bg.transform, 19, Ink, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        Stretch(t.rectTransform);
        return (bg, t);
    }

    void BuildCompass()
    {
        var panel = Img("Compass", _hudLayer.transform, PanelBg).rectTransform;
        Place(panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(CompassHalfWidth * 2 + 70, 74));
        _compass = panel.gameObject;

        var strip = Img("Strip", panel, new Color(1, 1, 1, 0.2f)).rectTransform;
        Place(strip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -21), new Vector2(CompassHalfWidth * 2, 2), new Vector2(0.5f, 0.5f));
        var tick = Img("Center tick", panel, Ink).rectTransform;
        Place(tick, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(2, 22));

        _compassMarker = Img("Refuge marker", strip, Accent).rectTransform;
        Place(_compassMarker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));
        _compassMarker.localRotation = Quaternion.Euler(0, 0, 45);

        _compassLeft = Txt("Behind left", panel, 24, Accent, TextAlignmentOptions.Center);
        _compassLeft.fontStyle = FontStyles.Bold;
        _compassLeft.text = "<<";
        Place(_compassLeft.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(2, -6), new Vector2(36, 30));
        _compassRight = Txt("Behind right", panel, 24, Accent, TextAlignmentOptions.Center);
        _compassRight.fontStyle = FontStyles.Bold;
        _compassRight.text = ">>";
        Place(_compassRight.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-2, -6), new Vector2(36, 30));

        _compassLabel = Txt("Label", panel, 20, Ink, TextAlignmentOptions.Center);
        _compassLabel.fontStyle = FontStyles.Bold;
        Place(_compassLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(CompassHalfWidth * 2 + 40, 28));
    }

    void BuildCenter()
    {
        // Viseur discret : point clair cerclé de sombre, lisible sur tout fond.
        _crossOuter = Img("Crosshair", _hudLayer.transform, new Color(0, 0, 0, 0.7f));
        Place(_crossOuter.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8));
        _crossInner = Img("Dot", _crossOuter.transform, Ink);
        Stretch(_crossInner.rectTransform, 2);

        // Invite d'interaction sous le centre, sans masquer la cible.
        var prompt = Img("Interaction", _hudLayer.transform, PanelBg).rectTransform;
        Place(prompt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(560, 0), new Vector2(0.5f, 1));
        prompt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var v = prompt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(16, 16, 8, 8);
        v.childControlHeight = v.childControlWidth = true;
        v.childForceExpandHeight = false;
        _promptText = Txt("Text", prompt, 22, Ink, TextAlignmentOptions.Center);
        _promptWarn = Txt("Warning", prompt, 18, Warn, TextAlignmentOptions.Center);
        _promptWarn.fontStyle = FontStyles.Bold;
        _prompt = prompt.gameObject;
    }

    void BuildToasts()
    {
        // En bas au centre, sous les menus ouverts ; replacé au premier plan à chaque message.
        _toastStack = NewRect("Feedback", _root);
        Place(_toastStack, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(640, 0), new Vector2(0.5f, 0));
        var v = _toastStack.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 6;
        v.childAlignment = TextAnchor.LowerCenter;
        v.childControlHeight = v.childControlWidth = true;
        v.childForceExpandHeight = v.childForceExpandWidth = false;
        _toastStack.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    void ShowToast(string message, bool success)
    {
        if (_toasts.Count >= MaxToasts) { Destroy(_toasts[0].go); _toasts.RemoveAt(0); }

        var bg = Img("Toast", _toastStack, PanelBg);
        var h = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(10, 16, 6, 6);
        h.spacing = 10;
        h.childControlHeight = h.childControlWidth = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        h.childAlignment = TextAnchor.MiddleLeft;

        // Étiquette textuelle + couleur : le statut ne repose jamais sur la couleur seule.
        var tag = Img("Tag", bg.transform, success ? Good : Danger);
        var tagLayout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
        tagLayout.padding = new RectOffset(8, 8, 2, 2);
        tagLayout.childControlHeight = tagLayout.childControlWidth = true;
        tagLayout.childAlignment = TextAnchor.MiddleCenter;
        tagLayout.childForceExpandWidth = tagLayout.childForceExpandHeight = false;
        var tagText = Txt("Text", tag.transform, 16, new Color(0.08f, 0.08f, 0.06f), TextAlignmentOptions.Center);
        tagText.fontStyle = FontStyles.Bold;
        tagText.text = success ? "OK" : "REFUS";

        var text = Txt("Text", bg.transform, 21, Ink, TextAlignmentOptions.Left);
        text.text = message;

        var cg = bg.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        _toasts.Add((bg.gameObject, cg, ToastDuration));
        _toastStack.SetAsLastSibling(); // toujours au premier plan, menus compris
    }

    void BuildInventory()
    {
        var dim = Img("Inventory", _root, new Color(0, 0, 0, 0.45f));
        Stretch(dim.rectTransform);
        _inventory = dim.gameObject;

        var panel = Img("Panel", dim.transform, new Color(0.08f, 0.09f, 0.08f, 0.96f)).rectTransform;
        Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 580), new Vector2(0.5f, 0.5f));

        _invHeader = Txt("Header", panel, 28, Accent, TextAlignmentOptions.Left);
        _invHeader.fontStyle = FontStyles.Bold;
        Place(_invHeader.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -20), new Vector2(460, 40));

        var hint = Txt("Hint", panel, 17, Muted, TextAlignmentOptions.Right);
        hint.text = "Cliquez un objet pour le sélectionner  ·  [Tab] ou [Échap] : fermer";
        Place(hint.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), new Vector2(500, 30));

        // Grille : une case par type d'objet, quantités empilées.
        var grid = NewRect("Grid", panel);
        Place(grid, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -80), new Vector2(456, 300));
        var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
        gl.cellSize = new Vector2(144, 144);
        gl.spacing = new Vector2(12, 12);
        gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gl.constraintCount = 3;
        int capacity = Survival.Instance ? Survival.Instance.Capacity : 6;
        for (int i = 0; i < capacity; i++) _slots.Add(InventorySlot(grid, i));

        // Détails et actions de l'objet sélectionné.
        var details = Img("Details", panel, SlotBg).rectTransform;
        Place(details, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -80), new Vector2(440, 300));
        _detailName = Txt("Name", details, 28, Ink, TextAlignmentOptions.TopLeft);
        _detailName.fontStyle = FontStyles.Bold;
        Place(_detailName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -16), new Vector2(-40, 40), new Vector2(0.5f, 1));
        _detailState = Txt("State", details, 18, Accent, TextAlignmentOptions.TopRight);
        _detailState.fontStyle = FontStyles.Bold;
        Place(_detailState.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -24), new Vector2(150, 28));
        _detailDesc = Txt("Description", details, 20, Muted, TextAlignmentOptions.TopLeft);
        Place(_detailDesc.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -64), new Vector2(-40, 90), new Vector2(0.5f, 1));

        (_btnUse, _btnUseText) = Btn(details, "Utiliser", new Vector2(20, 76), new Vector2(400, 46),
            () => { if (_selected.HasValue) _bound.Use(_selected.Value); });
        (_btnEquip, _btnEquipText) = Btn(details, "Équiper", new Vector2(20, 76), new Vector2(400, 46),
            () => { if (_selected.HasValue) _bound.Equip(_selected.Value); });
        (_btnDrop, _btnDropText) = Btn(details, "Déposer 1 au sol", new Vector2(20, 20), new Vector2(400, 46),
            () => { if (_selected.HasValue) _bound.Drop(_selected.Value); }, secondary: true);

        // Fabrication : les conditions sont visibles avant d'essayer.
        var craft = Img("Craft", panel, SlotBg).rectTransform;
        Place(craft, Vector2.zero, new Vector2(1, 0), new Vector2(0, 28), new Vector2(-56, 140), new Vector2(0.5f, 0));
        var title = Txt("Title", craft, 22, Accent, TextAlignmentOptions.TopLeft);
        title.fontStyle = FontStyles.Bold;
        title.text = "FABRICATION  ·  Hache";
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -14), new Vector2(400, 30));
        _craftWood = Txt("Wood", craft, 20, Ink, TextAlignmentOptions.Left);
        Place(_craftWood.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -54), new Vector2(240, 28));
        _craftStone = Txt("Stone", craft, 20, Ink, TextAlignmentOptions.Left);
        Place(_craftStone.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -54), new Vector2(240, 28));
        _craftStatus = Txt("Status", craft, 18, Warn, TextAlignmentOptions.Left);
        _craftStatus.fontStyle = FontStyles.Bold;
        Place(_craftStatus.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -94), new Vector2(520, 28));
        (_btnCraft, _) = Btn(craft, "Fabriquer la hache", new Vector2(-20, 0), new Vector2(300, 60), () => _bound.Craft(),
            anchor: new Vector2(1, 0.5f));

        _inventory.SetActive(false);
    }

    (Image, Image, TextMeshProUGUI, TextMeshProUGUI, TextMeshProUGUI, Button) InventorySlot(Transform grid, int index)
    {
        var frame = Img($"Slot {index + 1}", grid, Color.clear);
        var bg = Img("Background", frame.transform, SlotBg);
        bg.raycastTarget = true;
        Stretch(bg.rectTransform, 4);

        var button = frame.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.colorMultiplier = 2f; // permet d'éclaircir au survol un fond déjà sombre
        colors.normalColor = colors.selectedColor = colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        colors.highlightedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            Deselect();
            if (_bound != null && index < _bound.Items.Count) { _selected = _bound.Items[index].kind; Refresh(); }
        });

        var name = Txt("Name", bg.transform, 21, Ink, TextAlignmentOptions.Center);
        name.fontStyle = FontStyles.Bold;
        Place(name.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 16), new Vector2(-12, 30), new Vector2(0.5f, 0.5f));
        var count = Txt("Count", bg.transform, 26, Accent, TextAlignmentOptions.Center);
        Place(count.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -16), new Vector2(-12, 34), new Vector2(0.5f, 0.5f));
        var tag = Txt("Tag", bg.transform, 15, Accent, TextAlignmentOptions.Bottom);
        tag.fontStyle = FontStyles.Bold;
        Place(tag.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 6), new Vector2(0, 22), new Vector2(0.5f, 0));
        return (frame, bg, name, count, tag, button);
    }

    void BuildPause()
    {
        var dim = Img("Pause", _root, new Color(0, 0, 0, 0.7f));
        Stretch(dim.rectTransform);
        _pause = dim.gameObject;

        var panel = Img("Panel", dim.transform, new Color(0.08f, 0.09f, 0.08f, 0.97f)).rectTransform;
        Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 560), new Vector2(0.5f, 0.5f));

        var title = Txt("Title", panel, 44, Accent, TextAlignmentOptions.Top);
        title.fontStyle = FontStyles.Bold;
        title.text = "PAUSE";
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -26), new Vector2(0, 60), new Vector2(0.5f, 1));

        var top = new Vector2(0.5f, 1);
        Btn(panel, "Reprendre  [Échap]", new Vector2(0, -100), new Vector2(380, 56), () => _bound.SetPaused(false), anchor: top);
        Btn(panel, "Recommencer  [F5]", new Vector2(0, -166), new Vector2(380, 56), () => _bound.Restart(), anchor: top, secondary: true);

        var controls = Txt("Controls", panel, 19, Muted, TextAlignmentOptions.TopLeft);
        controls.text =
            "<color=#E8CC7D>COMMANDES</color>\n" +
            "ZQSD / WASD : se déplacer      Maj : sprinter      Espace : sauter\n" +
            "Clic gauche : attaquer      R : recharger      1 / 2 : pistolet / hache\n" +
            "E : ramasser      H : bandage      J : eau      K : ration\n" +
            "C : fabriquer une hache      Tab : sac      Échap : pause\n\n" +
            "<color=#E8CC7D>OBJECTIF</color>  Rejoindre la tour du refuge (suivez la boussole en haut de l'écran).";
        Place(controls.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 28), new Vector2(-72, 240), new Vector2(0.5f, 0));

        _pause.SetActive(false);
    }

    void BuildEnd()
    {
        var dim = Img("End", _root, new Color(0, 0, 0, 0.8f));
        Stretch(dim.rectTransform);
        _end = dim.gameObject;

        var center = new Vector2(0.5f, 0.5f);
        _endTitle = Txt("Title", dim.transform, 72, Ink, TextAlignmentOptions.Center);
        _endTitle.fontStyle = FontStyles.Bold;
        Place(_endTitle.rectTransform, center, center, new Vector2(0, 120), new Vector2(1200, 100), center);
        _endBody = Txt("Body", dim.transform, 26, Muted, TextAlignmentOptions.Center);
        Place(_endBody.rectTransform, center, center, new Vector2(0, 20), new Vector2(1200, 90), center);
        Btn(dim.transform, "Recommencer  [F5]", new Vector2(0, -90), new Vector2(380, 60), () => _bound.Restart(), anchor: center);

        _end.SetActive(false);
    }

    // ---------------------------------------------------------------- Fabriques uGUI
    static Sprite _white;
    static Sprite WhiteSprite()
    {
        if (_white == null)
            _white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        return _white;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image Img(string name, Transform parent, Color color)
    {
        var img = NewRect(name, parent).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI Txt(string name, Transform parent, float size, Color color, TextAlignmentOptions align)
    {
        var t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }

    static (Button, TextMeshProUGUI) Btn(Transform parent, string label, Vector2 pos, Vector2 size, UnityAction onClick,
        Vector2? anchor = null, bool secondary = false)
    {
        var a = anchor ?? Vector2.zero;
        var bg = Img(label, parent, Color.white);
        bg.raycastTarget = true;
        Place(bg.rectTransform, a, a, pos, size, a);

        var b = bg.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.normalColor = secondary ? new Color(0.24f, 0.24f, 0.21f) : new Color(0.58f, 0.49f, 0.27f);
        colors.highlightedColor = secondary ? new Color(0.36f, 0.36f, 0.32f) : new Color(0.74f, 0.63f, 0.36f);
        colors.pressedColor = Accent;
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.17f, 0.17f, 0.15f, 0.9f);
        b.colors = colors;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(() => { Deselect(); onClick(); });

        var t = Txt("Label", bg.transform, 21, Ink, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        t.text = label;
        Stretch(t.rectTransform);
        return (b, t);
    }

    /// <summary>Évite qu'un bouton resté sélectionné ne se déclenche avec Espace/Entrée pendant le jeu.</summary>
    static void Deselect()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot ?? anchorMin;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void Height(GameObject go, float h)
    {
        var le = go.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = h;
    }

    static void Set(TextMeshProUGUI t, string value)
    {
        if (t.text != value) t.text = value;
    }
}
