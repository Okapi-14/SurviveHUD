using TMPro;
using UnityEngine;

/// <summary>Haut centre : direction du refuge sur une bande (±90°), flèches s'il est derrière, distance.</summary>
public class RefugeCompass : SurvivalUI
{
    [SerializeField] CanvasGroup group;
    [SerializeField] RectTransform marker;
    [SerializeField] float halfWidth = 200f;
    [SerializeField] GameObject behindLeft;
    [SerializeField] GameObject behindRight;
    [SerializeField] TMP_Text label;

    protected override void Refresh()
    {
        group.alpha = S.Refuge ? 1f : 0f;
        if (!S.Refuge) return;

        Vector3 to = S.Refuge.position - S.transform.position; to.y = 0f;
        Vector3 fwd = S.transform.forward; fwd.y = 0f;
        float angle = Vector3.SignedAngle(fwd, to, Vector3.up);

        marker.anchoredPosition = new Vector2(Mathf.Clamp(angle / 90f, -1f, 1f) * halfWidth, 0f);
        marker.gameObject.SetActive(Mathf.Abs(angle) <= 90f);
        behindLeft.SetActive(angle < -90f);
        behindRight.SetActive(angle > 90f);

        float d = S.RefugeDistance;
        label.SetIfChanged(d < 12f ? $"REFUGE  ·  {d:0} m  -  entrez dans la tour" : $"REFUGE  ·  {d:0} m");
    }
}
