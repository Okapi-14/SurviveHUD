using UnityEngine;

/// <summary>
/// Pile de messages en bas au centre. Reformule les messages bruts du jeu pour dire quoi faire ensuite.
/// </summary>
public class FeedbackToasts : SurvivalUI
{
    [SerializeField] Toast template;
    [SerializeField] RectTransform stack;
    [SerializeField] int maxToasts = 3;
    [SerializeField] float duration = 2.8f;

    protected override void Subscribe(Survival s) => s.Feedback += OnFeedback;
    protected override void Unsubscribe(Survival s) => s.Feedback -= OnFeedback;
    protected override void Refresh() { }

    void OnFeedback(string message, bool success)
    {
        message = Rephrase(message);
        if (string.IsNullOrEmpty(message)) return;

        while (stack.childCount >= maxToasts)
        {
            var oldest = stack.GetChild(0);
            oldest.SetParent(null);
            Destroy(oldest.gameObject);
        }
        Instantiate(template, stack).Show(message, success, duration);
    }

    string Rephrase(string msg)
    {
        switch (msg)
        {
            case "Attaque": return null; // déjà visible via le compteur de munitions
            case "Sac plein": return $"Sac plein ({S.Occupied}/{S.Capacity}) : déposez un objet depuis le sac (Tab)";
            case "Chargeur vide":
                return S.Count(ItemKind.Ammo) > 0 ? "Chargeur vide : [R] pour recharger"
                    : S.Count(ItemKind.Axe) > 0 ? "Plus de munitions : passez à la hache [2]"
                    : "Plus de munitions : fabriquez une hache (Tab)";
            case "Il faut 2 bois et 1 pierre":
                return $"Hache impossible : bois {S.Count(ItemKind.Wood)}/2, pierre {S.Count(ItemKind.Stone)}/1";
            case "Recharge impossible : chargeur plein ou réserve vide":
                return S.Loaded >= S.MagazineSize ? "Chargeur déjà plein" : "Aucune munition en réserve";
            case "Objet absent": return "Vous n'en avez pas dans le sac";
            case "Objet non équipable":
                return S.Count(ItemKind.Axe) == 0 ? "Pas de hache : fabriquez-en une (Tab)" : "Cet objet ne s'équipe pas";
            case "Objet équipé": return "Impossible de déposer l'arme en main";
            default: return msg;
        }
    }
}
