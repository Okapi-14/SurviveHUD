using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Case du sac. Sélection = cadre ; en main = fond doré + étiquette « EN MAIN ».</summary>
public class InventorySlot : MonoBehaviour
{
    [SerializeField] InventoryMenu menu;
    [SerializeField] int index;
    [SerializeField] Button button;
    [SerializeField] Image frame;
    [SerializeField] Image background;
    [SerializeField] TMP_Text itemName;
    [SerializeField] TMP_Text count;
    [SerializeField] TMP_Text equippedTag;

    public void Click() => menu.Select(index); // câblé sur le Button dans l'inspecteur

    public void ShowEmpty()
    {
        button.interactable = false;
        itemName.SetIfChanged("vide");
        itemName.color = UIStyle.Muted;
        count.SetIfChanged("");
        equippedTag.SetIfChanged("");
        frame.color = Color.clear;
        background.color = new Color(UIStyle.SlotBg.r, UIStyle.SlotBg.g, UIStyle.SlotBg.b, 0.45f);
    }

    public void Show(string name, int quantity, bool selected, bool equipped)
    {
        button.interactable = true;
        itemName.SetIfChanged(name);
        itemName.color = UIStyle.Ink;
        count.SetIfChanged($"×{quantity}");
        equippedTag.SetIfChanged(equipped ? "EN MAIN" : "");
        frame.color = selected ? UIStyle.Accent : Color.clear;
        background.color = equipped ? UIStyle.EquippedBg : UIStyle.SlotBg;
    }
}
