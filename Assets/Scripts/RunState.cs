using UnityEngine;

public static class RunState
{
    static bool saved;
    static int health;
    static float heat;
    static int burn;
    static int ult;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        saved = false;
    }

    public static void Clear()
    {
        saved = false;
    }

    public static void Save(PlayerController player)
    {
        saved = true;
        health = player.GetComponent<Health>().currentHealth;
        PlayerMagic magic = player.GetComponent<PlayerMagic>();
        heat = magic.heat;
        burn = magic.burn;
        ult = player.GetComponent<PlayerUlti>().Charge;
    }

    public static void Apply(PlayerController player)
    {
        if (!saved)
            return;
        player.GetComponent<Health>().SetHealth(health);
        player.GetComponent<PlayerMagic>().SetState(heat, burn);
        player.GetComponent<PlayerUlti>().SetCharge(ult);
    }
}
