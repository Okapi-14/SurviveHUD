using TMPro;
using UnityEngine;

/// <summary>
/// Haut gauche, façon chasse : longue jauge de santé, endurance juste dessous (toujours visible),
/// puis satiété et hydratation plus courtes, et l'alerte de saignement.
/// </summary>
public class VitalsPanel : SurvivalUI
{
    [SerializeField] VitalBar health;
    [SerializeField] VitalBar stamina;
    [SerializeField] VitalBar hunger;
    [SerializeField] VitalBar thirst;
    [SerializeField] GameObject bleedBadge;
    [SerializeField] TMP_Text bleedText;

    protected override void Refresh()
    {
        float pulse = UIStyle.Pulse;
        health.Show(S.Health, pulse);
        stamina.Show(S.Stamina, pulse);
        hunger.Show(S.Hunger, pulse);
        thirst.Show(S.Thirst, pulse);

        bleedBadge.SetActive(S.Bleeding);
        if (!S.Bleeding) return;
        int b = S.Count(ItemKind.Bandage);
        bleedText.SetIfChanged(b > 0 ? $"SAIGNEMENT  -  [H] bandage ({b})" : "SAIGNEMENT  -  aucun bandage !");
        bleedText.alpha = pulse;
    }
}
