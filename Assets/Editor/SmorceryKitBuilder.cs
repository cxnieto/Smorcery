using UnityEditor;
using UnityEngine;

public static class SmorceryKitBuilder
{
    private const string KitPath = "Assets/Resources/SmorceryKit.asset";
    private const string Layers = "Assets/Sprites/World/Layers/";

    [InitializeOnLoadMethod]
    private static void AutoCreate() => EditorApplication.delayCall += () =>
    {
        if (AssetDatabase.LoadAssetAtPath<SmorceryKit>(KitPath) == null) Create();
    };

    [MenuItem("Smorcery/Rebuild Polish Kit")]
    public static void Create()
    {
        var kit = ScriptableObject.CreateInstance<SmorceryKit>();
        kit.particleMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Particle.mat");
        kit.rooms = new[]
        {
            Room("start", new Color(1f, 0.92f, 0.55f, 0.9f), 10f, 0.1f),
            Room("pantry", new Color(1f, 0.88f, 0.7f, 0.6f), 14f, 0.12f,
                Layer("mid_pantry", -22, 0.55f, 0.25f, 0.7f)),
            Room("library", new Color(1f, 0.9f, 0.75f, 0.6f), 10f, 0.1f),
            Room("tower", new Color(0.85f, 0.9f, 1f, 0.6f), 8f, 0.1f),
            Room("cellar", new Color(0.55f, 1f, 0.85f, 0.7f), 16f, 0.2f,
                Layer("mid_cellar", -22, 0.5f, 0.25f, 0.8f),
                Layer("fore_cellar", 30, 0.12f, 0.15f, 0.9f, true)),
            Room("dump", new Color(1f, 0.6f, 0.3f, 0.8f), 18f, 0.4f,
                Layer("far_dump", -24, 0.9f, 0.4f, 0.6f),
                Layer("mid_dump", -22, 0.45f, 0.25f, 0.85f)),
        };

        AssetDatabase.DeleteAsset(KitPath);
        AssetDatabase.CreateAsset(kit, KitPath);
        AssetDatabase.SaveAssets();
        Debug.Log("[Smorcery] Polish kit created");
    }

    private static SmorceryKit.Room Room(string id, Color motes, float rate, float rise, params SmorceryKit.Layer[] layers) =>
        new() { roomId = id, moteColor = motes, moteRate = rate, moteRise = rise, layers = layers };

    private static SmorceryKit.Layer Layer(string sprite, int order, float height, float parallax, float alpha, bool foreground = false) =>
        new()
        {
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Layers + sprite + ".png"),
            sortingOrder = order,
            heightFraction = height,
            parallax = parallax,
            alpha = alpha,
            foreground = foreground
        };
}
