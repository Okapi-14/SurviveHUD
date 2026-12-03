using TMPro;
using UnityEngine;

/// <summary>
/// Bas droite, façon chasse : objet sélectionné au centre, voisins de chaque côté, nom en dessous.
/// Molette : changer d'objet. F : action de l'objet (utiliser, équiper, recharger, fabriquer).
/// </summary>
public class ItemBar : SurvivalUI
{
    [SerializeField] ItemBarSlot previous;
    [SerializeField] ItemBarSlot current;
    [SerializeField] ItemBarSlot next;
    [SerializeField] TMP_Text itemName;
    [SerializeField] TMP_Text actionHint;
    [SerializeField] KeyCode useKey = KeyCode.F;

    ItemKind? _selected;

    void Update()
    {
        if (S == null || S.MenuOpen || S.Dead || S.Won) return;

        float wheel = Input.mouseScrollDelta.y;
        if (wheel > 0.01f) Cycle(-1);
        else if (wheel < -0.01f) Cycle(1);

        if (Input.GetKeyDown(useKey)) UseSelected();
    }

    int SelectedIndex()
    {
        if (S.Items.Count == 0) return -1;
        int i = _selected.HasValue ? S.Items.FindIndex(st => st.kind == _selected.Value) : -1;
        if (i < 0) { i = 0; _selected = S.Items[0].kind; }
        return i;
    }

    void Cycle(int step)
    {
        int i = SelectedIndex();
        if (i < 0) return;
        int n = S.Items.Count;
        _selected = S.Items[((i + step) % n + n) % n].kind;
        Refresh();
    }

    void UseSelected()
    {
        if (SelectedIndex() < 0) return;
        switch (_selected.Value)
        {
            case ItemKind.Ammo: S.Reload(); break;
            case ItemKind.Wood:
            case ItemKind.Stone: S.Craft(); break;
            default: S.Use(_selected.Value); break; // consomme, ou équipe une arme
        }
    }

    static string ActionOf(ItemKind k) => k switch
    {
        ItemKind.Water or ItemKind.Food or ItemKind.Bandage => "Utiliser",
        ItemKind.Axe or ItemKind.Pistol => "Équiper",
        ItemKind.Ammo => "Recharger",
        _ => "Fabriquer une hache",
    };

    protected override void Refresh()
    {
        int i = SelectedIndex();
        int n = S.Items.Count;
        if (i < 0)
        {
            previous.Hide();
            next.Hide();
            current.ShowEmpty();
            itemName.SetIfChanged("Sac vide");
            actionHint.SetIfChanged("[E] ramasser un objet visé");
            return;
        }

        var st = S.Items[i];
        current.Show(st.kind, st.count);
        if (n > 1)
        {
            var p = S.Items[(i - 1 + n) % n];
            var q = S.Items[(i + 1) % n];
            previous.Show(p.kind, p.count);
            next.Show(q.kind, q.count);
        }
        else { previous.Hide(); next.Hide(); }

        bool equipped = st.kind == S.Equipped;
        itemName.SetIfChanged(equipped
            ? $"{S.NameOf(st.kind)}  <color=#E8CC7D><size=70%>EN MAIN</size></color>"
            : $"{S.NameOf(st.kind)}  <color=#A8A694>×{st.count}</color>");
        actionHint.SetIfChanged(equipped
            ? "<color=#E8CC7D>[Molette]</color> changer"
            : $"<color=#E8CC7D>[{useKey}]</color> {ActionOf(st.kind)}    <color=#E8CC7D>[Molette]</color> changer");
    }
}
