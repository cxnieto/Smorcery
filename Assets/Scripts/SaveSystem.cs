using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public string scene = "";
    public string stash = "";
    public string entryPortal = "";
    public bool arrivalWaveDone;
    public List<string> usedPortals = new List<string>();
    public List<string> usedStashes = new List<string>();
    public List<string> defeated = new List<string>();
    public List<string> discoveredPortals = new List<string>();
    public List<string> revealedRooms = new List<string>();
}

public static class SaveSystem
{
    static SaveData data;
    static bool runSaved;
    static float runHealth;
    static float runCharge;
    static float runUlt;

    static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    static SaveData Data
    {
        get
        {
            if (data == null)
                data = Load();
            return data;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        data = null;
        runSaved = false;
    }

    static SaveData Load()
    {
        if (!File.Exists(FilePath))
            return new SaveData();

        try
        {
            SaveData loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            return loaded ?? new SaveData();
        }
        catch (ArgumentException)
        {
            return new SaveData();
        }
    }

    static void Write()
    {
        File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
    }

    static void Add(List<string> list, string id)
    {
        if (list.Contains(id))
            return;
        list.Add(id);
        Write();
    }

    public static void Save(string scene, string stashId)
    {
        Data.scene = scene;
        Data.stash = stashId;
        Data.entryPortal = "";
        Write();
        GameEvents.OnGameSaved?.Invoke();
    }

    public static void SaveEntry(string scene, string portalId)
    {
        Data.scene = scene;
        Data.stash = "";
        Data.entryPortal = portalId;
        Data.arrivalWaveDone = false;
        Data.defeated.Clear();
        Write();
        GameEvents.OnGameSaved?.Invoke();
    }

    public static void MarkPortalUsed(string portalId) => Add(Data.usedPortals, portalId);
    public static bool IsPortalUsed(string portalId) => Data.usedPortals.Contains(portalId);
    public static void MarkPortalDiscovered(string portalId) => Add(Data.discoveredPortals, portalId);
    public static bool IsPortalDiscovered(string portalId) => Data.discoveredPortals.Contains(portalId);
    public static void RevealRoom(string roomId) => Add(Data.revealedRooms, roomId);
    public static bool IsRoomRevealed(string roomId) => Data.revealedRooms.Contains(roomId);
    public static void MarkStashUsed(string stashId) => Add(Data.usedStashes, stashId);
    public static bool IsStashUsed(string stashId) => Data.usedStashes.Contains(stashId);
    public static void MarkDefeated(string enemyId) => Add(Data.defeated, enemyId);
    public static bool IsDefeated(string enemyId) => Data.defeated.Contains(enemyId);

    public static bool TakeArrivalWave()
    {
        if (Data.arrivalWaveDone)
            return false;
        Data.arrivalWaveDone = true;
        Write();
        return true;
    }

    public static string GetScene()
    {
        return Data.scene;
    }

    public static string GetStash()
    {
        return Data.stash;
    }

    public static string GetEntry()
    {
        return Data.entryPortal;
    }

    public static void ClearRun()
    {
        runSaved = false;
    }

    public static void SaveRun(PlayerController player)
    {
        PlayerMagic magic = player.GetComponent<PlayerMagic>();
        runHealth = player.GetComponent<Health>().currentHealth;
        runCharge = magic.charge;
        runUlt = magic.ult;
        runSaved = true;
    }

    public static void ApplyRun(PlayerController player)
    {
        if (!runSaved)
            return;
        player.GetComponent<Health>().SetHealth(runHealth);
        player.GetComponent<PlayerMagic>().SetState(runCharge, runUlt);
    }

    public static void Delete()
    {
        data = new SaveData();
        if (File.Exists(FilePath))
            File.Delete(FilePath);
    }
}
