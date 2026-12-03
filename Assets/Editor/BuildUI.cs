using System;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Génère l'interface dans la scène ouverte : un objet « UI » (UIRouter) et un Canvas par écran
/// (HUD, Sac, Pause, Fin, Messages). Tout est ensuite modifiable dans l'éditeur :
/// références câblées dans l'inspecteur, boutons reliés par des listeners persistants.
/// Menu : Survive > Build UI (remplace l'objet « UI » existant).
/// </summary>
public static class BuildUI
{
    const string RootName = "UI";
    const float CompassHalfWidth = 200f;

    [MenuItem("Survive/Build UI")]
    static void BuildFromMenu()
    {
        if (GameObject.Find(RootName) != null &&
            !EditorUtility.DisplayDialog("Survive", "Remplacer l'interface existante (objet « UI ») ?", "Remplacer", "Annuler"))
            return;
        Build();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    /// <summary>Point d'entrée batchmode : ouvre la scène de départ, construit l'UI et sauvegarde.</summary>
    public static void BuildAndSave()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Survive.unity");
        Build();
        EditorSceneManager.SaveScene(scene);
    }

    public static void Build()
    {
        var old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        EnsureEventSystem();

        var root = new GameObject(RootName);
        var router = root.AddComponent<UIRouter>();

        var hud = NewCanvas("HUD Canvas", root.transform, 0, interactive: false);
        BuildDamageFlash(hud);
        BuildVitals(hud);
        BuildWeapon(hud);
        BuildItemBar(hud);
        BuildCompass(hud);
        BuildInteraction(hud);

        var inventory = NewCanvas("Inventory Canvas", root.transform, 10, interactive: true);
        BuildInventory(inventory);

        var pause = NewCanvas("Pause Canvas", root.transform, 20, interactive: true);
        BuildPause(pause, router);

        var end = NewCanvas("End Canvas", root.transform, 30, interactive: true);
        BuildEnd(end, router);

        var feedback = NewCanvas("Feedback Canvas", root.transform, 40, interactive: false);
        BuildFeedback(feedback);

        // Les menus démarrent masqués ; UIRouter gère ensuite l'affichage.
        inventory.GetComponent<Canvas>().enabled = false;
        pause.GetComponent<Canvas>().enabled = false;
        end.GetComponent<Canvas>().enabled = false;

        Wire(router,
            ("hudCanvas", hud.GetComponent<Canvas>()),
            ("inventoryCanvas", inventory.GetComponent<Canvas>()),
            ("pauseCanvas", pause.GetComponent<Canvas>()),
            ("endCanvas", end.GetComponent<Canvas>()));

        Selection.activeGameObject = root;
    }

    // ---------------------------------------------------------------- HUD
    static void BuildDamageFlash(RectTransform canvas)
    {
        var overlay = Img("Damage Flash", canvas, new Color(0, 0, 0, 0));
        Stretch(overlay.rectTransform);
        Wire(overlay.gameObject.AddComponent<DamageFlash>(), ("overlay", overlay));
    }

    static void BuildVitals(RectTransform canvas)
    {
        // Pas de panneau de fond : jauges flottantes encadrées de sombre, lisibles sur ciel clair comme en sous-bois.
        var panel = NewRect("Vitals", canvas);
        Place(panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -28), new Vector2(780, 140));

        var health = Vital(panel, "Health", 0, new Vector2(640, 26), UIStyle.HealthCol, null, "CRITIQUE", "", 22);
        var stamina = Vital(panel, "Stamina", -32, new Vector2(540, 16), UIStyle.StaminaCol, null, "ÉPUISÉ", "ÉPUISÉ", 17);
        var hunger = Vital(panel, "Hunger", -56, new Vector2(270, 12), UIStyle.HungerCol, "Satiété", "AFFAMÉ", "VIDE (santé -)", 15);
        var thirst = Vital(panel, "Thirst", -76, new Vector2(270, 12), UIStyle.ThirstCol, "Hydratation", "ASSOIFFÉ", "VIDE (santé -)", 15);

        var bleed = Img("Bleeding", panel, new Color(0.40f, 0.05f, 0.05f, 0.92f)).rectTransform;
        Place(bleed, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -100), new Vector2(360, 32));
        var bleedText = Txt("Text", bleed, 18, UIStyle.Ink, TextAlignmentOptions.Center, bold: true);
        Stretch(bleedText.rectTransform);
        bleed.gameObject.SetActive(false);

        Wire(panel.gameObject.AddComponent<VitalsPanel>(),
            ("health", health), ("stamina", stamina), ("hunger", hunger), ("thirst", thirst),
            ("bleedBadge", bleed.gameObject), ("bleedText", bleedText));
    }

    /// <summary>Jauge : cadre sombre, piste, remplissage. Libellé optionnel, valeur et état écrits à droite.</summary>
    static VitalBar Vital(Transform parent, string name, float y, Vector2 size, Color color, string labelText,
        string lowWord, string emptyWord, float fontSize)
    {
        var row = NewRect(name, parent);
        Place(row, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(780, size.y));

        var frame = Img("Frame", row, UIStyle.BarFrame).rectTransform;
        Place(frame, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, size);
        var track = NewRect("Track", frame);
        Stretch(track, 3);
        var fill = Img("Fill", track, color);
        Stretch(fill.rectTransform); // VitalBar règle anchorMax.x selon la valeur

        float x = size.x + 10;
        TextMeshProUGUI label = null;
        if (labelText != null)
        {
            label = Txt("Label", row, fontSize, UIStyle.Ink, TextAlignmentOptions.Left, bold: true);
            label.text = labelText;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Place(label.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(110, 24));
            x += 110;
        }

        var value = Txt("Value", row, fontSize, UIStyle.Ink, TextAlignmentOptions.Left, bold: true);
        value.textWrappingMode = TextWrappingModes.NoWrap;
        Place(value.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(44, 28));

        var state = Txt("State", row, fontSize - 2, UIStyle.Danger, TextAlignmentOptions.Left, bold: true);
        state.textWrappingMode = TextWrappingModes.NoWrap;
        Place(state.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 46, 0), new Vector2(160, 28));

        var bar = row.gameObject.AddComponent<VitalBar>();
        Wire(bar, ("label", label), ("fill", fill), ("value", value), ("state", state),
            ("color", color), ("lowWord", lowWord), ("emptyWord", emptyWord));
        return bar;
    }

    static void BuildWeapon(RectTransform canvas)
    {
        var panel = Img("Weapon", canvas, UIStyle.PanelBg).rectTransform;
        Place(panel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 244), new Vector2(400, 70));

        var name = Txt("Name", panel, 18, UIStyle.Accent, TextAlignmentOptions.Left, bold: true);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -8), new Vector2(280, 26));

        var ammo = Txt("Ammo", panel, 34, UIStyle.Ink, TextAlignmentOptions.Right, bold: true);
        Place(ammo.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(110, 50));

        var reserve = Txt("Reserve", panel, 16, UIStyle.Muted, TextAlignmentOptions.Left);
        Place(reserve.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 8), new Vector2(120, 24));

        var hint = Txt("Hint", panel, 16, UIStyle.Muted, TextAlignmentOptions.Left, bold: true);
        hint.textWrappingMode = TextWrappingModes.NoWrap;
        Place(hint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(134, 8), new Vector2(160, 24));

        Wire(panel.gameObject.AddComponent<WeaponPanel>(),
            ("weaponName", name), ("ammo", ammo), ("reserve", reserve), ("hint", hint));
    }

    static void BuildItemBar(RectTransform canvas)
    {
        var bar = NewRect("Item Bar", canvas);
        Place(bar, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 32), new Vector2(400, 200));

        var plate = Img("Name Plate", bar, UIStyle.PanelBg).rectTransform;
        Place(plate, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 66), new Vector2(0.5f, 0));
        var name = Txt("Name", plate, 22, UIStyle.Ink, TextAlignmentOptions.Center, bold: true);
        Place(name.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -6), new Vector2(-20, 30), new Vector2(0.5f, 1));
        var hint = Txt("Action Hint", plate, 15, UIStyle.Muted, TextAlignmentOptions.Center);
        Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 6), new Vector2(-20, 22), new Vector2(0.5f, 0));

        var previous = BuildItemSlot(bar, "Previous", new Vector2(-104, 78), 72, UIStyle.BarFrame);
        var next = BuildItemSlot(bar, "Next", new Vector2(104, 78), 72, UIStyle.BarFrame);
        var current = BuildItemSlot(bar, "Current", new Vector2(0, 76), 108, UIStyle.Accent);

        Wire(bar.gameObject.AddComponent<ItemBar>(),
            ("previous", previous), ("current", current), ("next", next), ("itemName", name), ("actionHint", hint));
    }

    static ItemBarSlot BuildItemSlot(Transform parent, string name, Vector2 pos, float size, Color border)
    {
        var frame = Img(name, parent, border);
        Place(frame.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), pos, new Vector2(size, size), new Vector2(0.5f, 0));
        var group = frame.gameObject.AddComponent<CanvasGroup>();
        var bg = Img("Background", frame.transform, new Color(0.06f, 0.07f, 0.06f, 0.92f));
        Stretch(bg.rectTransform, 3);
        var icon = Img("Icon", bg.transform, Color.white);
        Stretch(icon.rectTransform, size * 0.14f);
        var abbrev = Txt("Abbrev", icon.transform, size * 0.24f, UIStyle.Dark, TextAlignmentOptions.Center, bold: true);
        abbrev.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(abbrev.rectTransform);
        abbrev.rectTransform.offsetMin = new Vector2(0, size * 0.14f); // laisse la place à la pastille de quantité

        var pill = Img("Count Pill", bg.transform, new Color(0, 0, 0, 0.85f));
        Place(pill.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-2, 2), new Vector2(size * 0.42f, size * 0.26f));
        var count = Txt("Count", pill.transform, size * 0.2f, UIStyle.Ink, TextAlignmentOptions.Center, bold: true);
        Stretch(count.rectTransform);

        var slot = frame.gameObject.AddComponent<ItemBarSlot>();
        Wire(slot, ("group", group), ("icon", icon), ("abbrev", abbrev), ("countPill", pill.gameObject), ("count", count));
        return slot;
    }

    static void BuildCompass(RectTransform canvas)
    {
        var panel = Img("Refuge Compass", canvas, UIStyle.PanelBg).rectTransform;
        Place(panel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-32, -24), new Vector2(CompassHalfWidth * 2 + 70, 74)); // haut droite, place de la minimap
        var group = panel.gameObject.AddComponent<CanvasGroup>();

        var strip = Img("Strip", panel, new Color(1, 1, 1, 0.2f)).rectTransform;
        Place(strip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -21), new Vector2(CompassHalfWidth * 2, 2), new Vector2(0.5f, 0.5f));
        var tick = Img("Center Tick", panel, UIStyle.Ink).rectTransform;
        Place(tick, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(2, 22));

        var marker = Img("Refuge Marker", strip, UIStyle.Accent).rectTransform;
        Place(marker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));
        marker.localRotation = Quaternion.Euler(0, 0, 45);

        var left = Txt("Behind Left", panel, 24, UIStyle.Accent, TextAlignmentOptions.Center, bold: true);
        left.text = "<<";
        Place(left.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(2, -6), new Vector2(36, 30));
        left.gameObject.SetActive(false);
        var right = Txt("Behind Right", panel, 24, UIStyle.Accent, TextAlignmentOptions.Center, bold: true);
        right.text = ">>";
        Place(right.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-2, -6), new Vector2(36, 30));
        right.gameObject.SetActive(false);

        var label = Txt("Label", panel, 20, UIStyle.Ink, TextAlignmentOptions.Center, bold: true);
        label.text = "REFUGE";
        Place(label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(CompassHalfWidth * 2 + 40, 28));

        Wire(panel.gameObject.AddComponent<RefugeCompass>(),
            ("group", group), ("marker", marker), ("halfWidth", CompassHalfWidth),
            ("behindLeft", left.gameObject), ("behindRight", right.gameObject), ("label", label));
    }

    static void BuildInteraction(RectTransform canvas)
    {
        var root = NewRect("Interaction", canvas);
        Stretch(root);

        // Viseur discret : point clair cerclé de sombre, lisible sur tout fond.
        var cross = Img("Crosshair", root, new Color(0, 0, 0, 0.7f));
        Place(cross.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8), new Vector2(0.5f, 0.5f));
        var dot = Img("Dot", cross.transform, UIStyle.Ink);
        Stretch(dot.rectTransform, 2);

        // Invite sous le centre, sans masquer la cible.
        var prompt = Img("Prompt", root, UIStyle.PanelBg).rectTransform;
        Place(prompt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(560, 0), new Vector2(0.5f, 1));
        prompt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var v = prompt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(16, 16, 8, 8);
        v.childControlHeight = v.childControlWidth = true;
        v.childForceExpandHeight = false;
        var text = Txt("Text", prompt, 22, UIStyle.Ink, TextAlignmentOptions.Center);
        var warning = Txt("Warning", prompt, 18, UIStyle.Warn, TextAlignmentOptions.Center, bold: true);
        prompt.gameObject.SetActive(false);

        Wire(root.gameObject.AddComponent<InteractionPrompt>(),
            ("crosshair", cross.gameObject), ("crosshairDot", dot), ("prompt", prompt.gameObject),
            ("promptText", text), ("warning", warning));
    }

    // ---------------------------------------------------------------- Messages
    static void BuildFeedback(RectTransform canvas)
    {
        var stack = NewRect("Stack", canvas);
        Place(stack, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(640, 0), new Vector2(0.5f, 0));
        var v = stack.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 6;
        v.childAlignment = TextAnchor.LowerCenter;
        v.childControlHeight = v.childControlWidth = true;
        v.childForceExpandHeight = v.childForceExpandWidth = false;
        stack.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Modèle inactif dupliqué pour chaque message.
        var toast = Img("Toast Template", canvas, UIStyle.PanelBg);
        var h = toast.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(10, 16, 6, 6);
        h.spacing = 10;
        h.childControlHeight = h.childControlWidth = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        h.childAlignment = TextAnchor.MiddleLeft;

        var badge = Img("Badge", toast.transform, UIStyle.Good);
        var bl = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
        bl.padding = new RectOffset(8, 8, 2, 2);
        bl.childControlHeight = bl.childControlWidth = true;
        bl.childForceExpandWidth = bl.childForceExpandHeight = false;
        bl.childAlignment = TextAnchor.MiddleCenter;
        var badgeText = Txt("Text", badge.transform, 16, UIStyle.Dark, TextAlignmentOptions.Center, bold: true);
        badgeText.text = "OK";
        var message = Txt("Message", toast.transform, 21, UIStyle.Ink, TextAlignmentOptions.Left);
        message.text = "Message";
        var group = toast.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        var t = toast.gameObject.AddComponent<Toast>();
        Wire(t, ("badge", badge), ("badgeText", badgeText), ("message", message), ("group", group));
        toast.gameObject.SetActive(false);

        Wire(canvas.gameObject.AddComponent<FeedbackToasts>(), ("template", t), ("stack", stack));
    }

    // ---------------------------------------------------------------- Sac
    static void BuildInventory(RectTransform canvas)
    {
        var dim = Img("Dim", canvas, new Color(0, 0, 0, 0.45f));
        Stretch(dim.rectTransform);

        var panel = Img("Panel", canvas, UIStyle.MenuBg).rectTransform;
        Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 580), new Vector2(0.5f, 0.5f));
        var menu = panel.gameObject.AddComponent<InventoryMenu>();

        var header = Txt("Header", panel, 28, UIStyle.Accent, TextAlignmentOptions.Left, bold: true);
        header.text = "SAC";
        Place(header.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -20), new Vector2(460, 40));

        var hint = Txt("Hint", panel, 17, UIStyle.Muted, TextAlignmentOptions.Right);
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
        var survival = Object.FindAnyObjectByType<Survival>();
        int capacity = survival != null ? survival.Capacity : 6;
        var slots = new InventorySlot[capacity];
        for (int i = 0; i < capacity; i++) slots[i] = BuildSlot(grid, i, menu);

        // Détails et actions.
        var details = Img("Details", panel, UIStyle.SlotBg).rectTransform;
        Place(details, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -80), new Vector2(440, 300));
        var detailName = Txt("Name", details, 28, UIStyle.Ink, TextAlignmentOptions.TopLeft, bold: true);
        Place(detailName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -16), new Vector2(-40, 40), new Vector2(0.5f, 1));
        var detailState = Txt("State", details, 18, UIStyle.Accent, TextAlignmentOptions.TopRight, bold: true);
        Place(detailState.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -24), new Vector2(150, 28));
        var detailDesc = Txt("Description", details, 20, UIStyle.Muted, TextAlignmentOptions.TopLeft);
        Place(detailDesc.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -64), new Vector2(-40, 90), new Vector2(0.5f, 1));

        var (use, useLabel) = Btn(details, "Utiliser", new Vector2(20, 76), new Vector2(400, 46), menu.UseSelected);
        var (equip, equipLabel) = Btn(details, "Équiper", new Vector2(20, 76), new Vector2(400, 46), menu.EquipSelected);
        var (drop, dropLabel) = Btn(details, "Déposer 1 au sol", new Vector2(20, 20), new Vector2(400, 46), menu.DropSelected, secondary: true);

        // Fabrication : conditions visibles avant d'essayer.
        var craft = Img("Craft", panel, UIStyle.SlotBg).rectTransform;
        Place(craft, Vector2.zero, new Vector2(1, 0), new Vector2(0, 28), new Vector2(-56, 140), new Vector2(0.5f, 0));
        var title = Txt("Title", craft, 22, UIStyle.Accent, TextAlignmentOptions.TopLeft, bold: true);
        title.text = "FABRICATION  ·  Hache";
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -14), new Vector2(400, 30));
        var wood = Txt("Wood", craft, 20, UIStyle.Ink, TextAlignmentOptions.Left);
        Place(wood.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -54), new Vector2(240, 28));
        var stone = Txt("Stone", craft, 20, UIStyle.Ink, TextAlignmentOptions.Left);
        Place(stone.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -54), new Vector2(240, 28));
        var status = Txt("Status", craft, 18, UIStyle.Warn, TextAlignmentOptions.Left, bold: true);
        Place(status.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -94), new Vector2(520, 28));
        var (craftButton, _) = Btn(craft, "Fabriquer la hache", new Vector2(-20, 0), new Vector2(300, 60), menu.Craft,
            anchor: new Vector2(1, 0.5f));

        Wire(menu,
            ("header", header), ("slots", slots),
            ("detailName", detailName), ("detailState", detailState), ("detailDescription", detailDesc),
            ("useButton", use), ("useLabel", useLabel), ("equipButton", equip), ("equipLabel", equipLabel),
            ("dropButton", drop), ("dropLabel", dropLabel),
            ("woodRequirement", wood), ("stoneRequirement", stone), ("craftStatus", status), ("craftButton", craftButton));
    }

    static InventorySlot BuildSlot(Transform grid, int index, InventoryMenu menu)
    {
        var frame = Img($"Slot {index + 1}", grid, Color.clear);
        var bg = Img("Background", frame.transform, UIStyle.SlotBg);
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

        var name = Txt("Name", bg.transform, 21, UIStyle.Ink, TextAlignmentOptions.Center, bold: true);
        name.text = "vide";
        Place(name.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 16), new Vector2(-12, 30), new Vector2(0.5f, 0.5f));
        var count = Txt("Count", bg.transform, 26, UIStyle.Accent, TextAlignmentOptions.Center);
        Place(count.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -16), new Vector2(-12, 34), new Vector2(0.5f, 0.5f));
        var tag = Txt("Equipped Tag", bg.transform, 15, UIStyle.Accent, TextAlignmentOptions.Bottom, bold: true);
        Place(tag.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 6), new Vector2(0, 22), new Vector2(0.5f, 0));

        var slot = frame.gameObject.AddComponent<InventorySlot>();
        Wire(slot, ("menu", menu), ("index", index), ("button", button), ("frame", frame), ("background", bg),
            ("itemName", name), ("count", count), ("equippedTag", tag));
        UnityEventTools.AddPersistentListener(button.onClick, slot.Click);
        return slot;
    }

    // ---------------------------------------------------------------- Pause et fin
    static void BuildPause(RectTransform canvas, UIRouter router)
    {
        var dim = Img("Dim", canvas, new Color(0, 0, 0, 0.7f));
        Stretch(dim.rectTransform);

        var panel = Img("Panel", canvas, new Color(0.08f, 0.09f, 0.08f, 0.97f)).rectTransform;
        Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 560), new Vector2(0.5f, 0.5f));

        var title = Txt("Title", panel, 44, UIStyle.Accent, TextAlignmentOptions.Top, bold: true);
        title.text = "PAUSE";
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -26), new Vector2(0, 60), new Vector2(0.5f, 1));

        var top = new Vector2(0.5f, 1);
        Btn(panel, "Reprendre  [Échap]", new Vector2(0, -100), new Vector2(380, 56), router.Resume, anchor: top);
        Btn(panel, "Recommencer  [F5]", new Vector2(0, -166), new Vector2(380, 56), router.Restart, anchor: top, secondary: true);

        var controls = Txt("Controls", panel, 19, UIStyle.Muted, TextAlignmentOptions.TopLeft);
        controls.text =
            "<color=#E8CC7D>COMMANDES</color>\n" +
            "ZQSD / WASD : se déplacer      Maj : sprinter      Espace : sauter\n" +
            "Clic gauche : attaquer      R : recharger      1 / 2 : pistolet / hache\n" +
            "E : ramasser      H : bandage      J : eau      K : ration\n" +
            "C : fabriquer une hache      Tab : sac      Échap : pause\n" +
            "Molette : choisir un objet      F : utiliser l'objet choisi\n\n" +
            "<color=#E8CC7D>OBJECTIF</color>  Rejoindre la tour du refuge (suivez la boussole en haut de l'écran).";
        Place(controls.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 28), new Vector2(-72, 240), new Vector2(0.5f, 0));
    }

    static void BuildEnd(RectTransform canvas, UIRouter router)
    {
        var dim = Img("Dim", canvas, new Color(0, 0, 0, 0.8f));
        Stretch(dim.rectTransform);

        var center = new Vector2(0.5f, 0.5f);
        var title = Txt("Title", canvas, 72, UIStyle.Ink, TextAlignmentOptions.Center, bold: true);
        Place(title.rectTransform, center, center, new Vector2(0, 120), new Vector2(1200, 100), center);
        var body = Txt("Body", canvas, 26, UIStyle.Muted, TextAlignmentOptions.Center);
        Place(body.rectTransform, center, center, new Vector2(0, 20), new Vector2(1200, 90), center);
        Btn(canvas, "Recommencer  [F5]", new Vector2(0, -90), new Vector2(380, 60), router.Restart, anchor: center);

        Wire(canvas.gameObject.AddComponent<EndScreen>(), ("title", title), ("body", body));
    }

    // ---------------------------------------------------------------- Fabriques
    static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    static RectTransform NewCanvas(string name, Transform parent, int order, bool interactive)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        if (interactive) go.AddComponent<GraphicRaycaster>();
        return (RectTransform)go.transform;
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

    static TextMeshProUGUI Txt(string name, Transform parent, float size, Color color, TextAlignmentOptions align, bool bold = false)
    {
        var t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = "";
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        if (bold) t.fontStyle = FontStyles.Bold;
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
        colors.pressedColor = UIStyle.Accent;
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.17f, 0.17f, 0.15f, 0.9f);
        b.colors = colors;
        // Pas de navigation clavier : Espace / Entrée restent aux commandes du jeu.
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        UnityEventTools.AddPersistentListener(b.onClick, onClick);

        var t = Txt("Label", bg.transform, 21, UIStyle.Ink, TextAlignmentOptions.Center, bold: true);
        t.text = label;
        Stretch(t.rectTransform);
        return (b, t);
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

    /// <summary>Renseigne des champs [SerializeField] privés, comme un glisser-déposer dans l'inspecteur.</summary>
    static void Wire(Object target, params (string field, object value)[] fields)
    {
        var so = new SerializedObject(target);
        foreach (var (field, value) in fields)
        {
            var p = so.FindProperty(field) ?? throw new ArgumentException($"{target.GetType().Name}.{field} introuvable");
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case Object[] array:
                    p.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                    break;
                case Object o: p.objectReferenceValue = o; break;
                case Color c: p.colorValue = c; break;
                case string s: p.stringValue = s; break;
                case float f: p.floatValue = f; break;
                case int n: p.intValue = n; break;
                default: throw new ArgumentException($"Type non géré pour {field}");
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
