using UnityEngine;

public class MusicArea : MonoBehaviour
{
    public Rect area;
    public Music music = Music.Castle;

    Transform player;
    bool inside;

    void Start()
    {
        PlayerController controller = FindAnyObjectByType<PlayerController>();
        if (controller != null)
            player = controller.transform;
    }

    void Update()
    {
        if (player == null)
            return;
        bool now = area.Contains(player.position);
        if (now && !inside)
            AudioManager.SetMusic(music);
        inside = now;
    }
}
