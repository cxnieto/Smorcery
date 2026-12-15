using UnityEngine;
using UnityEngine.SceneManagement;

public static class PolishBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SmorceryKit kit = SmorceryKit.Load();
        if (kit == null) return;

        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null) return;

        if (player.GetComponent<PlayerFx>() == null) player.gameObject.AddComponent<PlayerFx>();
        new GameObject("HitStop").AddComponent<HitStop>().Init(kit.hitStopSeconds);

        if (kit.rooms == null) return;
        foreach (MapRoomReveal room in Object.FindObjectsByType<MapRoomReveal>(FindObjectsSortMode.None))
            foreach (SmorceryKit.Room config in kit.rooms)
                if (config.roomId == room.roomId) RoomDressing.Build(room, config);
    }
}
