using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Palette et petits utilitaires partagés par tous les écrans.</summary>
public static class UIStyle
{
    public static readonly Color PanelBg = new Color(0.07f, 0.08f, 0.07f, 0.82f);
    public static readonly Color MenuBg = new Color(0.08f, 0.09f, 0.08f, 0.96f);
    public static readonly Color SlotBg = new Color(0.14f, 0.15f, 0.13f, 0.95f);
    public static readonly Color EquippedBg = new Color(0.30f, 0.27f, 0.17f, 1f);
    public static readonly Color Ink = new Color(0.95f, 0.93f, 0.87f);
    public static readonly Color Muted = new Color(0.66f, 0.65f, 0.58f);
    public static readonly Color Dark = new Color(0.08f, 0.08f, 0.06f);
    public static readonly Color Accent = new Color(0.91f, 0.80f, 0.49f);
    public static readonly Color Danger = new Color(0.93f, 0.30f, 0.27f);
    public static readonly Color Warn = new Color(0.96f, 0.63f, 0.22f);
    public static readonly Color Good = new Color(0.52f, 0.78f, 0.42f);

    public static readonly Color HealthCol = new Color(0.40f, 0.78f, 0.30f);
    public static readonly Color HungerCol = new Color(0.90f, 0.62f, 0.25f);
    public static readonly Color ThirstCol = new Color(0.33f, 0.62f, 0.90f);
    public static readonly Color StaminaCol = new Color(0.95f, 0.80f, 0.25f);
    public static readonly Color BarFrame = new Color(0.02f, 0.03f, 0.02f, 0.75f);

    public const float Critical = 25f;

    /// <summary>Couleur d'icône d'un objet (reprend celle du loot dans le monde).</summary>
    public static Color ItemColor(ItemKind k) => k switch
    {
        ItemKind.Water => new Color(0.25f, 0.52f, 0.80f),
        ItemKind.Food => new Color(0.78f, 0.56f, 0.24f),
        ItemKind.Bandage => new Color(0.92f, 0.92f, 0.90f),
        ItemKind.Wood => new Color(0.52f, 0.32f, 0.16f),
        ItemKind.Stone => new Color(0.58f, 0.58f, 0.58f),
        ItemKind.Ammo => new Color(0.50f, 0.56f, 0.26f),
        ItemKind.Axe => new Color(0.62f, 0.44f, 0.30f),
        _ => new Color(0.42f, 0.44f, 0.48f),
    };

    /// <summary>Abréviation affichée dans l'icône (pas de sprites dans ce prototype).</summary>
    public static string ItemAbbrev(ItemKind k) => k switch
    {
        ItemKind.Water => "EAU",
        ItemKind.Food => "RAT",
        ItemKind.Bandage => "BDG",
        ItemKind.Wood => "BOIS",
        ItemKind.Stone => "PIER",
        ItemKind.Ammo => "MUN",
        ItemKind.Axe => "HACH",
        _ => "PIST",
    };

    /// <summary>Clignotement commun aux alertes (temps réel : continue pendant la pause).</summary>
    public static float Pulse => 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));

    /// <summary>N'affecte le texte que s'il change (évite de reconstruire le maillage TMP à chaque frame).</summary>
    public static void SetIfChanged(this TMP_Text t, string value)
    {
        if (t != null && t.text != value) t.text = value;
    }

    /// <summary>Touche en accent si l'action est disponible, grisée sinon.</summary>
    public static string Key(string key, bool available) =>
        available ? $"<color=#E8CC7D>[{key}]</color>" : $"<color=#6E6C62>[{key}]</color>";

    /// <summary>Évite qu'un bouton resté sélectionné ne se déclenche avec Espace/Entrée pendant le jeu.</summary>
    public static void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
