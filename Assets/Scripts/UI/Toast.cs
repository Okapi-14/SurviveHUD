using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Un message de retour : étiquette OK / REFUS (texte + couleur) puis texte, s'efface seul.</summary>
public class Toast : MonoBehaviour
{
    [SerializeField] Image badge;
    [SerializeField] TMP_Text badgeText;
    [SerializeField] TMP_Text message;
    [SerializeField] CanvasGroup group;

    float _remaining;

    public void Show(string text, bool success, float duration)
    {
        badge.color = success ? UIStyle.Good : UIStyle.Danger;
        badgeText.text = success ? "OK" : "REFUS";
        message.text = text;
        _remaining = duration;
        gameObject.SetActive(true);
    }

    void Update()
    {
        _remaining -= Time.unscaledDeltaTime;
        group.alpha = Mathf.Clamp01(_remaining / 0.4f);
        if (_remaining <= 0f) Destroy(gameObject);
    }
}
