using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sac (Tab) : grille, détails de l'objet sélectionné, actions et fabrication de la hache.</summary>
public class InventoryMenu : SurvivalUI
{
    [Header("Grille")]
    [SerializeField] TMP_Text header;
    [SerializeField] InventorySlot[] slots;

    [Header("Détails")]
    [SerializeField] TMP_Text detailName;
    [SerializeField] TMP_Text detailState;
    [SerializeField] TMP_Text detailDescription;
    [SerializeField] Button useButton;
    [SerializeField] TMP_Text useLabel;
    [SerializeField] Button equipButton;
    [SerializeField] TMP_Text equipLabel;
    [SerializeField] Button dropButton;
    [SerializeField] TMP_Text dropLabel;

    [Header("Fabrication")]
    [SerializeField] TMP_Text woodRequirement;
    [SerializeField] TMP_Text stoneRequirement;
    [SerializeField] TMP_Text craftStatus;
    [SerializeField] Button craftButton;

    ItemKind? _selected;

    protected override void Refresh()
    {
        if (!S.InventoryOpen) return;

        header.SetIfChanged($"SAC  <color=#A8A694>{S.Occupied} / {S.Capacity} emplacements</color>");

        if (_selected.HasValue && S.Count(_selected.Value) == 0) _selected = null;
        if (!_selected.HasValue && S.Items.Count > 0) _selected = S.Items[0].kind;

        for (int i = 0; i < slots.Length; i++)
        {
            if (i >= S.Items.Count) { slots[i].ShowEmpty(); continue; }
            var st = S.Items[i];
            slots[i].Show(S.NameOf(st.kind), st.count, _selected == st.kind, S.Equipped == st.kind);
        }

        RefreshDetails();
        RefreshCraft();
    }

    void RefreshDetails()
    {
        if (!_selected.HasValue)
        {
            detailName.SetIfChanged("Sac vide");
            detailDescription.SetIfChanged("Visez un objet au sol et appuyez sur [E] pour le ramasser.");
            detailState.SetIfChanged("");
            useButton.gameObject.SetActive(false);
            equipButton.gameObject.SetActive(false);
            dropButton.gameObject.SetActive(false);
            return;
        }

        var k = _selected.Value;
        int n = S.Count(k);
        bool equipped = S.Equipped == k;
        detailName.SetIfChanged($"{S.NameOf(k)}  <color=#A8A694>×{n}</color>");
        detailDescription.SetIfChanged(Describe(k));
        detailState.SetIfChanged(equipped ? "EN MAIN" : "");

        bool consumable = k == ItemKind.Water || k == ItemKind.Food || k == ItemKind.Bandage;
        useButton.gameObject.SetActive(consumable);
        if (consumable)
        {
            string reason = UseBlocker(k);
            useButton.interactable = reason == null;
            useLabel.SetIfChanged(reason ?? "Utiliser");
        }

        bool equippable = k == ItemKind.Axe || k == ItemKind.Pistol;
        equipButton.gameObject.SetActive(equippable);
        if (equippable)
        {
            equipButton.interactable = !equipped;
            equipLabel.SetIfChanged(equipped ? "Déjà en main" : "Équiper");
        }

        dropButton.gameObject.SetActive(true);
        bool dropBlocked = equipped && n == 1;
        dropButton.interactable = !dropBlocked;
        dropLabel.SetIfChanged(dropBlocked ? "En main : non déposable" : "Déposer 1 au sol");
    }

    void RefreshCraft()
    {
        int wood = S.Count(ItemKind.Wood), stone = S.Count(ItemKind.Stone);
        woodRequirement.SetIfChanged(Requirement("Bois", wood, 2));
        stoneRequirement.SetIfChanged(Requirement("Pierre", stone, 1));

        string blocker = null;
        if (wood < 2 || stone < 1) blocker = "Matériaux manquants : fouillez les cabanes";
        else if (S.Count(ItemKind.Axe) == 0 && S.Occupied >= S.Capacity) blocker = "Sac plein : libérez un emplacement";

        craftButton.interactable = blocker == null;
        craftStatus.SetIfChanged(blocker ?? (S.Count(ItemKind.Axe) > 0 ? "Prêt (vous avez déjà une hache)" : "Prêt à fabriquer"));
        craftStatus.color = blocker == null ? UIStyle.Good : UIStyle.Warn;
    }

    string UseBlocker(ItemKind k)
    {
        switch (k)
        {
            case ItemKind.Water: return S.Thirst >= 100f ? "Soif déjà étanchée" : null;
            case ItemKind.Food: return S.Hunger >= 100f ? "Déjà rassasié" : null;
            case ItemKind.Bandage: return S.Health >= 100f && !S.Bleeding ? "Aucun soin nécessaire" : null;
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

    static string Requirement(string name, int have, int need) => have >= need
        ? $"<color=#84C76B>OK</color>  {name}  {have}/{need}"
        : $"<color=#EE4D45>MANQUE</color>  {name}  {have}/{need}";

    // --- Boutons (câblés dans l'inspecteur)
    public void Select(int index)
    {
        UIStyle.ClearSelection();
        if (S != null && index < S.Items.Count) { _selected = S.Items[index].kind; Refresh(); }
    }

    public void UseSelected() { UIStyle.ClearSelection(); if (_selected.HasValue) S.Use(_selected.Value); }
    public void EquipSelected() { UIStyle.ClearSelection(); if (_selected.HasValue) S.Equip(_selected.Value); }
    public void DropSelected() { UIStyle.ClearSelection(); if (_selected.HasValue) S.Drop(_selected.Value); }
    public void Craft() { UIStyle.ClearSelection(); S.Craft(); }
}
