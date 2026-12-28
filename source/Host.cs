// Whether the flight help of the VG-31 Manticore may work in this game.  The one who runs the game decides: the host in multiplayer, the player in single player.
//  - the host's plugin tells every player who joins, and again when the host changes the setting
//  - a player who hears nothing, because the host does not have this plugin, flies without the help
//  - right Shift + F8 (left Shift is the throttle) changes the setting for the one who runs the game; it is kept in the settings file, which is also where a dedicated server sets it
using System; using HarmonyLib; using Mirage; using Mirage.Serialization; using NuclearOption.Networking; using UnityEngine;
public struct ManticoreHelpMessage { public byte Form; public bool Help; }
public static class Host
{
    const byte Form = 1; static BepInEx.Logging.ManualLogSource log; static BepInEx.Configuration.ConfigEntry<bool> allow; static BepInEx.Configuration.ConfigEntry<KeyCode> key;
    static bool ready, heard, told; static Aircraft shown; static string last;
    static NetworkManagerNuclearOption Net => NetworkManagerNuclearOption.i;
    static bool Running { get { var n = Net; return n != null && n.Server != null && n.Server.Active; } }
    /// the flight help may work; until everything here is in place it may not
    public static bool Help => ready && (Running ? allow.Value : heard && told);
    public static string Why => !ready ? "no host check" : Running ? (allow.Value ? "on" : "off") : !heard ? "off: the host does not have the VG-31 plugin" : told ? "on, allowed by the host" : "off: switched off by the host";
    public static void Install(Harmony h, BepInEx.Logging.ManualLogSource l, BepInEx.Configuration.ConfigFile c)
    {
        log = l; allow = c.Bind("Host", "FlightHelp", true, "Flight help of the VG-31 (levelling, turns, limits, firm control) in games you host and in single player. Off: nobody in your game has it. In other people's games their setting counts.");
        key = c.Bind("Host", "Key", KeyCode.F8, "Together with the right Shift key: changes FlightHelp while you host or play alone."); allow.SettingChanged += (a, b) => Changed();
        Writer<ManticoreHelpMessage>.Write = (w, m) => { w.WriteByte(m.Form); w.WriteByte((byte)(m.Help ? 1 : 0)); }; Reader<ManticoreHelpMessage>.Read = r => new ManticoreHelpMessage { Form = r.ReadByte(), Help = r.ReadByte() == 1 };
        MessagePacker.RegisterMessage<ManticoreHelpMessage>();      // refuses if a message of the game has the same number
        h.Patch(AccessTools.Method(typeof(NetworkManagerNuclearOption), "ClientStarted"), null, new HarmonyMethod(typeof(Host), nameof(Listen)));
        h.Patch(AccessTools.Method(typeof(NetworkManagerNuclearOption), "OnServerAuthenticated"), null, new HarmonyMethod(typeof(Host), nameof(Greet)));
        h.Patch(AccessTools.Method(typeof(PilotPlayerState), "PlayerControls"), null, new HarmonyMethod(typeof(Host), nameof(Show))); ready = true;
    }
    static ManticoreHelpMessage Now => new ManticoreHelpMessage { Form = Form, Help = allow.Value };
    static void Listen(NetworkManagerNuclearOption __instance) { try { heard = told = false; __instance.Client.MessageHandler.RegisterHandler<ManticoreHelpMessage>(Hear, true); } catch (Exception e) { log.LogWarning("host check: " + e); } }
    static void Hear(INetworkPlayer from, ManticoreHelpMessage m) { if (Running) return; heard = m.Form == Form; told = m.Help; log.LogInfo("flight help " + Why); }
    static void Greet(INetworkPlayer player) { try { if (player != null && !player.IsHost) player.Send(Now); } catch (Exception e) { log.LogWarning("host check: " + e); } }
    static void Changed() { try { log.LogInfo("flight help " + Why); if (Running) Net.Server.SendToAll(Now, authenticatedOnly: true, excludeLocalPlayer: true); } catch (Exception e) { log.LogWarning("host check: " + e); } }
    public static bool Shift => Input.GetKey(KeyCode.RightShift);
    public static void Keys() { if (!ready || !Input.GetKeyDown(key.Value) || !Shift) return; if (Running) Turn(); else last = null; }      // a guest is told again who decides
    public static void Turn() { allow.Value = !allow.Value; }
    public static void Say(string s) { try { SceneSingleton<AircraftActionsReport>.i.ReportText(s, 4f); } catch (Exception e) { log.LogWarning(e.Message); } }
    /// tells the pilot of a Manticore when the help is off, and whenever that changes
    static void Show()
    {
        if (!GameManager.GetLocalAircraft(out var a) || a == null || a.definition == null || a.definition.jsonKey != "VG31_Manticore") return;
        var w = Why; if (shown == a && last == w) return; bool first = shown != a; shown = a; last = w; if (first && Help) return; Say("Flight help " + w);
    }
}
