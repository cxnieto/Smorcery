using UnityEngine;

public static class SaveSystem
{
    public static void Save(string scene, string stashId)
    {
        PlayerPrefs.SetString("scene", scene);
        PlayerPrefs.SetString("stash", stashId);
        PlayerPrefs.Save();
        GameEvents.OnGameSaved?.Invoke();
    }

    public static bool HasSave()
    {
        return PlayerPrefs.GetString("scene", "") != "";
    }

    public static string GetScene()
    {
        return PlayerPrefs.GetString("scene", "");
    }

    public static string GetStash()
    {
        return PlayerPrefs.GetString("stash", "");
    }

    public static void Delete()
    {
        PlayerPrefs.DeleteKey("scene");
        PlayerPrefs.DeleteKey("stash");
    }
}
