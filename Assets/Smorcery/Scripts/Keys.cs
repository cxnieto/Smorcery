using System;
using UnityEngine;
using UnityEngine.InputSystem;

public static class Keys
{
    public static readonly string[] Names = { "Left", "Right", "Up", "Down", "Jump", "Attack", "Magic", "Charge", "Dash", "Cookie", "Use", "Whistle", "Map", "Pause" };

    static readonly string[][] Paths =
    {
        new[] { "<Keyboard>/a", "<Gamepad>/leftStick/left", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left" },
        new[] { "<Keyboard>/d", "<Gamepad>/leftStick/right", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right" },
        new[] { "<Keyboard>/w", "<Gamepad>/leftStick/up", "<Keyboard>/upArrow", "<Gamepad>/dpad/up" },
        new[] { "<Keyboard>/s", "<Gamepad>/leftStick/down", "<Keyboard>/downArrow", "<Gamepad>/dpad/down" },
        new[] { "<Keyboard>/space", "<Gamepad>/buttonSouth" },
        new[] { "<Mouse>/leftButton", "<Gamepad>/buttonWest", "<Keyboard>/j" },
        new[] { "<Mouse>/rightButton", "<Gamepad>/buttonEast", "<Keyboard>/k" },
        new[] { "<Keyboard>/f", "<Gamepad>/buttonNorth" },
        new[] { "<Keyboard>/leftShift", "<Gamepad>/rightTrigger", "<Keyboard>/l" },
        new[] { "<Keyboard>/q", "<Gamepad>/leftTrigger" },
        new[] { "<Keyboard>/e", "<Gamepad>/rightShoulder" },
        new[] { "<Keyboard>/r", "<Gamepad>/leftShoulder" },
        new[] { "<Keyboard>/m", "<Gamepad>/select" },
        new[] { "<Keyboard>/escape", "<Gamepad>/start" },
    };

    static InputActionMap map;

    static InputActionMap Map
    {
        get
        {
            if (map != null) return map;
            map = new InputActionMap("play");
            for (int i = 0; i < Names.Length; i++)
            {
                var a = map.AddAction(Names[i], InputActionType.Button);
                foreach (string p in Paths[i]) a.AddBinding(p);
            }
            Load();
            map.Enable();
            return map;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clean() => map = null;

    public static bool OnPad => Gamepad.current != null && (Keyboard.current == null || Gamepad.current.lastUpdateTime > Math.Max(Keyboard.current.lastUpdateTime, Mouse.current?.lastUpdateTime ?? 0));

    // a tap that starts and ends between two frames still counts
    static bool Held(string n) => Map[n].IsPressed() || Map[n].WasPressedThisFrame();
    public static bool Hit(string n) => Map[n].WasPressedThisFrame();

    public static Pad Read()
    {
        return new Pad
        {
            x = (Held("Right") ? 1 : 0) - (Held("Left") ? 1 : 0), y = (Held("Up") ? 1 : 0) - (Held("Down") ? 1 : 0),
            jump = Held("Jump"), attack = Held("Attack"), magic = Held("Magic"), charge = Held("Charge"), dash = Held("Dash"), ult = Held("Cookie"), use = Held("Use"), whistle = Held("Whistle"),
        };
    }

    public static string Label(string n, bool pad)
    {
        string s = Map[n].GetBindingDisplayString(pad ? 1 : 0, InputBinding.DisplayStringOptions.DontIncludeInteractions);
        return s switch { "LMB" => "Left click", "RMB" => "Right click", _ => s };
    }

    public static string Label(string n) => Label(n, OnPad);

    public static void Rebind(string n, bool pad, Action done)
    {
        var a = Map[n];
        Map.Disable();
        a.PerformInteractiveRebinding(pad ? 1 : 0)
            .WithControlsHavingToMatchPath(pad ? "<Gamepad>" : "<Keyboard>")
            .WithControlsHavingToMatchPath(pad ? "<Gamepad>" : "<Mouse>")
            .WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta").WithControlsExcluding("<Mouse>/scroll").WithControlsExcluding("<Pointer>/position")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnCancel(o => Finish(o, done))
            .OnComplete(o => Finish(o, done))
            .Start();
    }

    static void Finish(InputActionRebindingExtensions.RebindingOperation o, Action done)
    {
        o.Dispose();
        Map.Enable();
        Store();
        done();
    }

    // bindings made in code get a new id every run, so overrides are saved by action and slot
    static void Store()
    {
        var all = new System.Collections.Generic.List<string>();
        foreach (var a in Map.actions)
            for (int i = 0; i < a.bindings.Count; i++)
                if (!string.IsNullOrEmpty(a.bindings[i].overridePath)) all.Add($"{a.name}|{i}|{a.bindings[i].overridePath}");
        Options.Bindings = string.Join("\n", all);
        PlayerPrefs.Save();
    }

    static void Load()
    {
        foreach (string line in Options.Bindings.Split('\n'))
        {
            var w = line.Split('|');
            if (w.Length == 3 && map.FindAction(w[0]) is { } a && int.TryParse(w[1], out int i) && i < a.bindings.Count) a.ApplyBindingOverride(i, w[2]);
        }
    }

    public static void Reset()
    {
        Map.RemoveAllBindingOverrides();
        Options.Bindings = "";
    }
}
