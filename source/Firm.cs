// Firmer control of the VG-31 Manticore.  F8 changes between it and the way the aircraft was before; only the player's own Manticore.
//  - the flight computer answers more directly, so a turn stops in half the time when the stick is let go
//  - small movements of the stick pitch and roll half as fast, for aiming; the full stick is as fast as before, and so are Q and E
//  - the gun turrets turn and tilt faster
//  - skids do not fold: off the ground the game counts them as up, so weapons and aiming marks are ready without the gear key; they carry the aircraft all the time
using System; using System.Linq; using HarmonyLib; using UnityEngine;
public static class Firm
{
    const string Key = "VG31_Manticore";
    public static bool On = true; static bool Act => On && Host.Help; static bool acted; public static Vector3 Direct = new Vector3(1.6f, 2.6f, 1.6f); public static float Fine = .45f, Traverse = 1.3f, Elevate = 1.16f, Up = 2f, Down = 1f;
    static BepInEx.Logging.ManualLogSource log; static BepInEx.Configuration.ConfigEntry<bool> start; static BepInEx.Configuration.ConfigEntry<KeyCode> key;
    static Aircraft known; static object fbw; static Vector3 old, now; static bool mine, failed;
    static object F(object o, string n) => AccessTools.Field(o.GetType(), n).GetValue(o); static void S(object o, string n, object v) => AccessTools.Field(o.GetType(), n).SetValue(o, v);
    static bool Ours(Aircraft a) => !failed && a != null && a.definition != null && a.definition.jsonKey == Key && GameManager.IsLocalAircraft(a);
    static bool Skids(Aircraft a) => Act && Ours(a) && a.gearState != LandingGear.GearState.Uninitialized;
    static void Fail(Exception e) { if (!failed) log.LogWarning("firm control switched off: " + e); failed = true; }
    public static void Install(Harmony h, BepInEx.Logging.ManualLogSource l, BepInEx.Configuration.ConfigFile c)
    {
        log = l; start = c.Bind("Control", "Firm", true, "Firmer control, faster gun turrets, and skids that need no gear key."); key = c.Bind("Control", "Key", KeyCode.F8, "Changes between firm and earlier control in flight."); On = start.Value;
        HarmonyMethod M(string n) => new HarmonyMethod(typeof(Firm), n);
        h.Patch(AccessTools.Method(typeof(HeloControlsFilter), "Filter"), M(nameof(Before))); h.Patch(AccessTools.Method(typeof(PilotPlayerState), "PlayerControls"), null, M(nameof(Keys)));
        h.Patch(AccessTools.Method(typeof(Turret), "FixedUpdate"), M(nameof(TurretStart)), finalizer: M(nameof(TurretEnd)));
        h.Patch(AccessTools.Method(typeof(Aircraft), "SetGear", new[] { typeof(bool) }), M(nameof(Lever))); h.Patch(AccessTools.Method(typeof(Aircraft), "GearStateChanged"), M(nameof(AtOnce))); h.Patch(AccessTools.Method(typeof(LandingGear), "LandingGear_OnSetGear"), null, M(nameof(Carry)));
    }
    static void Keys()
    {
        if (!Input.GetKeyDown(key.Value) || Host.Shift || !GameManager.GetLocalAircraft(out var a) || !Ours(a)) return;
        if (!Host.Help) { Host.Say("Flight help " + Host.Why); return; }
        Switch(a, !On); start.Value = On; try { SceneSingleton<AircraftActionsReport>.i.ReportText(On ? "Control: FIRM" : "Control: CLASSIC", 3f); } catch (Exception e) { log.LogWarning(e.Message); }
    }
    public static void Switch(Aircraft a, bool on) { On = on; log.LogInfo("control " + (on ? "firm" : "classic")); }
    /// the stick as the flight computer gets it: fine around the middle, the same at the end
    public static float Soft(float x) => Act && !failed ? x * (Fine + (1 - Fine) * Mathf.Abs(x)) : x;
    static void Before(HeloControlsFilter __instance)
    {
        if (failed) return;
        try
        {
            var a = (Aircraft)F(__instance, "aircraft"); if (!Ours(a)) return;
            if (known != a) { known = a; fbw = F(__instance, "heloFlyByWire"); old = now = (Vector3)F(fbw, "directControlFactor"); acted = false; }
            bool act = Act; if (acted && !act) { acted = false; a.SetGear(true); } acted = act;      // without this the gear key is the pilot's: hand it back with the skids counted as down
            var d = act ? Direct : old; if (d != now) S(fbw, "directControlFactor", now = d);
            if (!act || a.disabled) return; bool up = a.gearState == LandingGear.GearState.LockedRetracted, down = a.gearState == LandingGear.GearState.LockedExtended;
            if (down && a.radarAlt > Up || up && a.radarAlt < Down) { mine = true; try { a.SetGear(up); } finally { mine = false; } }
        }
        catch (Exception e) { Fail(e); }
    }
    static void TurretStart(Unit ___attachedUnit, ref float ___traverseRate, ref float ___elevationRate, out bool __state) { __state = Act && ___attachedUnit is Aircraft a && Ours(a); if (__state) { ___traverseRate *= Traverse; ___elevationRate *= Elevate; } }
    static void TurretEnd(ref float ___traverseRate, ref float ___elevationRate, bool __state) { if (__state) { ___traverseRate /= Traverse; ___elevationRate /= Elevate; } }
    static bool Lever(Aircraft __instance) => mine || !Skids(__instance);
    static bool AtOnce(Aircraft __instance, bool gearDeployed) { if (!Skids(__instance)) return true; __instance.SetGear(gearDeployed ? LandingGear.GearState.LockedExtended : LandingGear.GearState.LockedRetracted); return false; }
    static void Carry(LandingGear __instance, Aircraft ___aircraft, ref float ___foldAmount, Transform ___gearHinge, Vector3 ___hingeBaseAngles) { if (!Skids(___aircraft)) return; ___foldAmount = 0; ___gearHinge.localEulerAngles = ___hingeBaseAngles; if (!___aircraft.remoteSim) __instance.enabled = true; }
}
