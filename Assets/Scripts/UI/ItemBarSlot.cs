using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Case de la barre d'objets : icône colorée + abréviation, quantité dans une pastille.</summary>
public class ItemBarSlot : MonoBehaviour
{
    [SerializeField] CanvasGroup group;
    [SerializeField] Image icon;
    [SerializeField] TMP_Text abbrev;
    [SerializeField] GameObject countPill;
    [SerializeField] TMP_Text count;

    public void Show(ItemKind kind, int quantity)
    {
        group.alpha = 1f;
        var c = UIStyle.ItemColor(kind);
        icon.color = c;
        abbrev.SetIfChanged(UIStyle.ItemAbbrev(kind));
        // Texte sombre sur icône claire, clair sur icône sombre.
        abbrev.color = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) > 0.55f ? UIStyle.Dark : UIStyle.Ink;
        countPill.SetActive(true);
        count.SetIfChanged(quantity.ToString());
    }

    public void Hide() => group.alpha = 0f;

    public void ShowEmpty()
    {
        group.alpha = 1f;
        icon.color = new Color(1f, 1f, 1f, 0.06f);
        abbrev.SetIfChanged("");
        countPill.SetActive(false);
    }
}
