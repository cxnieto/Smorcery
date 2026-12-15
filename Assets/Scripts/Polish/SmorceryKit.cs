using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Smorcery/Polish Kit", fileName = "SmorceryKit")]
public class SmorceryKit : ScriptableObject
{
    [Serializable]
    public class Layer
    {
        public Sprite sprite;
        public int sortingOrder = -22;
        public float heightFraction = 0.6f;
        public float parallax = 0.2f;
        public float alpha = 0.85f;
        public bool foreground;
    }

    [Serializable]
    public class Room
    {
        public string roomId;
        public Layer[] layers;
        public Color moteColor = new(1f, 0.9f, 0.7f, 0.5f);
        public float moteRate = 6f;
        public float moteRise = 0.15f;
    }

    public Material particleMaterial;
    public Color dustColor = new(0.97f, 0.92f, 0.82f, 0.9f);
    public float hitStopSeconds = 0.05f;
    public float cameraLookAhead = 1.6f;
    public Room[] rooms;

    private static SmorceryKit cached;

    public static SmorceryKit Load()
    {
        if (cached == null) cached = Resources.Load<SmorceryKit>("SmorceryKit");
        return cached;
    }
}
