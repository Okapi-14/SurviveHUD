using TMPro;
using UnityEngine;

/// <summary>Au-dessus de la barre d'objets : arme en main, chargeur, réserve et consigne de rechargement.</summary>
public class WeaponPanel : SurvivalUI
{
    [SerializeField] TMP_Text weaponName;
    [SerializeField] TMP_Text ammo;
    [SerializeField] TMP_Text reserve;
    [SerializeField] TMP_Text hint;

    protected override void Refresh()
    {
        bool hasAxe = S.Count(ItemKind.Axe) > 0;
        int stock = S.Count(ItemKind.Ammo);
        weaponName.SetIfChanged($"{S.NameOf(S.Equipped).ToUpper()}  <color=#A8A694><size=75%>[1] pistolet  [2] hache</size></color>");

        if (S.Equipped == ItemKind.Pistol)
        {
            ammo.SetIfChanged($"{S.Loaded}<size=60%><color=#A8A694> / {S.MagazineSize}</color></size>");
            ammo.color = S.Loaded == 0 ? UIStyle.Danger : UIStyle.Ink;
            reserve.SetIfChanged($"Réserve : {stock}");
            if (S.Loaded == 0)
            {
                hint.SetIfChanged(stock > 0 ? "VIDE - [R] recharger" : hasAxe ? "PLUS DE MUNITIONS - [2]" : "PLUS DE MUNITIONS");
                hint.color = UIStyle.Danger;
                hint.alpha = UIStyle.Pulse;
            }
            else
            {
                hint.SetIfChanged(S.Loaded < S.MagazineSize && stock > 0 ? "[R] recharger" : "");
                hint.color = UIStyle.Muted;
            }
        }
        else
        {
            ammo.SetIfChanged("<size=60%>Mêlée</size>");
            ammo.color = UIStyle.Ink;
            reserve.SetIfChanged($"Munitions : {stock}");
            hint.SetIfChanged("Portée courte");
            hint.color = UIStyle.Muted;
        }
    }
}
