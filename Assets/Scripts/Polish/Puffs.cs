using UnityEngine;

public static class Puffs
{
    public static ParticleSystem Make(string name, Transform parent, Vector3 position, Color colorA, Color colorB,
                                      float size, float lifetime, float speed, bool loop, float rate = 0f,
                                      int sortingOrder = 6, string sortingLayer = "FX")
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.loop = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        main.playOnAwake = false;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = loop ? rate : 0f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystem.SizeOverLifetimeModule grow = system.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, loop ? 1f : 0.6f, 1f, loop ? 0.6f : 1.4f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = SoftMaterial();
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = sortingOrder;

        system.Play();
        return system;
    }

    private static Material soft;

    private static Material SoftMaterial()
    {
        if (soft != null) return soft;
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
            float a = Mathf.Clamp01(1f - d);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * (3f - 2f * a) * 255f));
        }
        texture.SetPixels32(pixels);
        texture.Apply();

        soft = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
        return soft;
    }
}
