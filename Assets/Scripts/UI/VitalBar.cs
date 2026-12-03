using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Une ligne de besoin vital : libellé, jauge, valeur et état écrit (jamais la couleur seule).</summary>
public class VitalBar : MonoBehaviour
{
    [Tooltip("Optionnel : libellé écrit à côté de la jauge.")]
    [SerializeField] TMP_Text label;
    [SerializeField] Image fill;
    [SerializeField] TMP_Text value;
    [SerializeField] TMP_Text state;
    [SerializeField] Color color = Color.white;
    [SerializeField] string lowWord = "CRITIQUE";
    [Tooltip("Texte affiché à 0. Vide = même texte que lowWord.")]
    [SerializeField] string emptyWord = "";

    public void Show(float v, float pulse)
    {
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v / 100f), 1f);
        value.SetIfChanged(Mathf.CeilToInt(v).ToString());

        bool low = v < UIStyle.Critical;
        bool empty = v <= 0f && emptyWord.Length > 0;
        state.SetIfChanged(empty ? emptyWord : low ? lowWord : "");

        Color c = low ? Color.Lerp(color, UIStyle.Danger, 0.5f) : color;
        fill.color = low ? new Color(c.r, c.g, c.b, pulse) : c;
        if (label != null) label.color = low ? UIStyle.Danger : UIStyle.Ink;
        value.color = low ? UIStyle.Danger : UIStyle.Ink;
    }
}
