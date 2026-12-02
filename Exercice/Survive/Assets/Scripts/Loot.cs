using UnityEngine;

public class Loot : MonoBehaviour
{
    public ItemKind Kind;
    public int Quantity = 1;

    public static Loot Spawn(ItemKind k, int n, Vector3 p)
    {
        var o =
            GameObject.CreatePrimitive(k == ItemKind.Stone ? PrimitiveType.Sphere : PrimitiveType.Cube);
        o.name = k.ToString();
        o.transform.position = p;
        o.transform.localScale =
            k == ItemKind.Wood ? new Vector3(.65f, .15f, .15f) : new Vector3(.35f, .35f, .35f);
        var mat = new Material(Shader.Find("Standard"));
        o.GetComponent<Renderer>().sharedMaterial = mat;
        mat.color = k switch
        {
            ItemKind.Water => new Color(.2f, .45f, .7f),
            ItemKind.Food => new Color(.7f, .5f, .2f),
            ItemKind.Bandage => Color.white,
            ItemKind.Wood => new Color(.4f, .23f, .1f),
            ItemKind.Stone => Color.gray,
            ItemKind.Ammo => new Color(.4f, .45f, .2f),
            _ => Color.black
        };
        var l = o.AddComponent<Loot>();
        l.Kind = k;
        l.Quantity = n;
        return l;
    }
}
