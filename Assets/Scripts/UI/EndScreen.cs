using TMPro;
using UnityEngine;

/// <summary>Fin de partie : titre, cause de la mort ou bilan de victoire, temps de survie.</summary>
public class EndScreen : SurvivalUI
{
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text body;

    float _endTime = -1f;
    bool _lastDamageWasHit;

    protected override void Subscribe(Survival s) => s.Damaged += OnDamaged;
    protected override void Unsubscribe(Survival s) => s.Damaged -= OnDamaged;

    // La perte continue (faim, soif, saignement) arrive par petites valeurs chaque frame.
    void OnDamaged(float amount) => _lastDamageWasHit = amount >= 1f;

    protected override void Refresh()
    {
        if (!S.Dead && !S.Won) return;

        if (_endTime < 0f) _endTime = Time.timeSinceLevelLoad;
        int t = Mathf.FloorToInt(_endTime);
        string time = $"{t / 60}:{t % 60:00}";

        if (S.Won)
        {
            title.SetIfChanged("REFUGE ATTEINT");
            title.color = UIStyle.Good;
            body.SetIfChanged($"Vous avez survécu {time}.\nSanté restante : {Mathf.CeilToInt(S.Health)}");
        }
        else
        {
            title.SetIfChanged("VOUS ÊTES MORT");
            title.color = UIStyle.Danger;
            string cause = _lastDamageWasHit ? "Tué par un hostile."
                : S.Bleeding ? "Le saignement n'a pas été soigné (bandage : [H])."
                : "Faim ou soif à zéro : la santé a fondu.";
            body.SetIfChanged($"{cause}\nTemps de survie : {time}   ·   Refuge à {S.RefugeDistance:0} m");
        }
    }
}
