using UnityEngine;
using UnityEngine.UI;

/// <summary>Voile rouge plein écran à chaque coup reçu (ignore la perte continue faim/soif/saignement).</summary>
public class DamageFlash : SurvivalUI
{
    [SerializeField] Image overlay;
    [SerializeField] float fadeSpeed = 1.6f;

    protected override void Subscribe(Survival s) => s.Damaged += OnDamaged;
    protected override void Unsubscribe(Survival s) => s.Damaged -= OnDamaged;
    protected override void Refresh() { }

    void OnDamaged(float amount)
    {
        if (amount < 1f) return;
        overlay.color = new Color(UIStyle.Danger.r, 0f, 0f, Mathf.Clamp(0.15f + amount / 60f, 0.15f, 0.45f));
    }

    void Update()
    {
        var c = overlay.color;
        if (c.a <= 0f) return;
        c.a = Mathf.Max(0f, c.a - Time.unscaledDeltaTime * fadeSpeed);
        overlay.color = c;
    }
}
