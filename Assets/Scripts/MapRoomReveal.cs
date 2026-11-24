using UnityEngine;

public class MapRoomReveal : MonoBehaviour
{
    public string roomId;
    public Rect area;
    public GameObject fog;

    Transform player;

    void Start()
    {
        PlayerController controller = FindAnyObjectByType<PlayerController>();
        if (controller != null)
            player = controller.transform;
        if (SaveSystem.IsRoomRevealed(roomId))
            Reveal();
    }

    void Update()
    {
        if (player != null && area.Contains(player.position))
        {
            SaveSystem.RevealRoom(roomId);
            Reveal();
        }
    }

    void Reveal()
    {
        fog.SetActive(false);
        enabled = false;
    }
}
