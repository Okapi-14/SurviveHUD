using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Centre : viseur discret et invite de ramassage placée sous la cible pour ne pas la masquer.</summary>
public class InteractionPrompt : SurvivalUI
{
    [SerializeField] GameObject crosshair;
    [SerializeField] Image crosshairDot;
    [SerializeField] GameObject prompt;
    [SerializeField] TMP_Text promptText;
    [SerializeField] TMP_Text warning;

    protected override void Refresh()
    {
        bool aiming = !S.MenuOpen;
        crosshair.SetActive(aiming);

        var target = S.Target;
        bool hasTarget = aiming && target != null;
        crosshairDot.color = hasTarget ? UIStyle.Accent : UIStyle.Ink;
        prompt.SetActive(hasTarget);
        if (!hasTarget) return;

        promptText.SetIfChanged($"<color=#E8CC7D>[E]</color> Ramasser  {S.NameOf(target.Kind)} ×{target.Quantity}");
        bool full = S.Count(target.Kind) == 0 && S.Occupied >= S.Capacity;
        warning.gameObject.SetActive(full);
        if (full) warning.SetIfChanged($"Sac plein ({S.Occupied}/{S.Capacity}) : déposez un objet (Tab)");
    }
}
