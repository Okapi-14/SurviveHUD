using UnityEngine;

public class Loot : MonoBehaviour
{
    public ItemKind Kind;
    public int Quantity = 1;

    /// <summary>
    /// Crée et fait apparaître un objet de loot dans le monde.
    /// </summary>
    public static Loot Spawn(ItemKind kind, int quantity, Vector3 position)
    {
        // Choisit la forme primitive selon le type d'objet (Sphère pour la pierre, Cube pour le reste)
        PrimitiveType primitiveType = (kind == ItemKind.Stone) ? PrimitiveType.Sphere : PrimitiveType.Cube;

        GameObject lootObject = GameObject.CreatePrimitive(primitiveType);
        lootObject.name = kind.ToString();
        lootObject.transform.position = position;

        // Ajuste la taille (plus plat pour le bois, cubique par défaut)
        lootObject.transform.localScale = (kind == ItemKind.Wood)
            ? new Vector3(0.65f, 0.15f, 0.15f)
            : new Vector3(0.35f, 0.35f, 0.35f);

        // Applique un matériau et une couleur spécifique en fonction du type d'objet
        var material = new Material(Shader.Find("Standard"));
        lootObject.GetComponent<Renderer>().sharedMaterial = material;

        material.color = kind switch
        {
            ItemKind.Water => new Color(0.2f, 0.45f, 0.7f),  // Bleu
            ItemKind.Food => new Color(0.7f, 0.5f, 0.2f),   // Marron clair / Orange
            ItemKind.Bandage => Color.white,                   // Blanc
            ItemKind.Wood => new Color(0.4f, 0.23f, 0.1f),  // Marron bois
            ItemKind.Stone => Color.gray,                    // Gris
            ItemKind.Ammo => new Color(0.4f, 0.45f, 0.2f),  // Vert kaki
            _ => Color.black                    // Noir par défaut (Armes / Hache)
        };

        // Ajoute et configure le composant Loot
        var lootComponent = lootObject.AddComponent<Loot>();
        lootComponent.Kind = kind;
        lootComponent.Quantity = quantity;

        return lootComponent;
    }
}