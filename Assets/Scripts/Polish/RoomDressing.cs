using System.Collections.Generic;
using UnityEngine;

public class RoomDressing : MonoBehaviour
{
    private readonly List<(Transform layer, Vector3 anchor, float factor)> layers = new();
    private Transform cam;
    private Vector2 center;
    private Rect bounds;

    public static void Build(MapRoomReveal room, SmorceryKit.Room config)
    {
        var go = new GameObject($"Dressing_{room.roomId}");
        var dressing = go.AddComponent<RoomDressing>();
        dressing.Create(room.area, config);
    }

    private void Create(Rect area, SmorceryKit.Room config)
    {
        center = area.center;
        bounds = new Rect(area.x - 14f, area.y - 8f, area.width + 28f, area.height + 16f);
        cam = Camera.main != null ? Camera.main.transform : null;

        if (config.layers != null)
            foreach (SmorceryKit.Layer layer in config.layers)
                if (layer.sprite != null) AddLayer(area, layer);

        if (config.moteRate > 0f)
        {
            ParticleSystem motes = Puffs.Make("Motes", transform, new Vector3(center.x, center.y, 0f),
                config.moteColor, config.moteColor * 0.8f, 0.35f, 6f, config.moteRise, true, config.moteRate, -10, "Background");
            ParticleSystem.ShapeModule shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.width, area.height, 1f);
            ParticleSystem.NoiseModule noise = motes.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.3f;
            ParticleSystem.MainModule main = motes.main;
            main.prewarm = true;
            motes.Clear();
            motes.Play();
        }
    }

    private void AddLayer(Rect area, SmorceryKit.Layer layer)
    {
        Vector2 spriteSize = layer.sprite.bounds.size;
        float scale = area.height * layer.heightFraction / spriteSize.y;
        float tileWidth = spriteSize.x * scale;
        int count = Mathf.CeilToInt((area.width + tileWidth) / tileWidth) + 1;

        var root = new GameObject(layer.sprite.name).transform;
        root.SetParent(transform, false);
        float y = area.yMin + spriteSize.y * scale * 0.5f;
        root.position = new Vector3(center.x, y, 0f);

        Color tint = new Color(1f, 1f, 1f, layer.alpha);
        float start = -(count - 1) * tileWidth * 0.5f;
        for (int i = 0; i < count; i++)
        {
            var tile = new GameObject("Tile").AddComponent<SpriteRenderer>();
            tile.transform.SetParent(root, false);
            tile.transform.localPosition = new Vector3(start + i * tileWidth, 0f, 0f);
            tile.transform.localScale = Vector3.one * scale;
            tile.sprite = layer.sprite;
            tile.color = tint;
            tile.sortingLayerName = layer.foreground ? "FX" : "Background";
            tile.sortingOrder = layer.sortingOrder;
        }

        layers.Add((root, root.position, layer.foreground ? -layer.parallax : layer.parallax));
    }

    private void LateUpdate()
    {
        if (cam == null) return;
        bool near = bounds.Contains(cam.position);
        Vector2 offset = (Vector2)cam.position - center;
        foreach ((Transform layer, Vector3 anchor, float factor) in layers)
        {
            if (layer.gameObject.activeSelf != near) layer.gameObject.SetActive(near);
            if (near) layer.position = anchor + new Vector3(offset.x * factor, offset.y * factor * 0.5f, 0f);
        }
    }
}
