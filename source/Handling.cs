// How the VG-31 Manticore follows its pilot.  Works between the stick and the game's own flight computer, only on the player's own Manticore:
//  - slow and hands off: the aircraft levels itself, so it hovers without holding the mouse against it
//  - auto hover: the fans lean back to brake and the nose stays low (the game's own way lifts it 25 degrees)
//  - banked: the nose comes round by itself and the fans stand up to pull the aircraft into the turn
//  - fast and hands off: the fans give up the lift that is not needed, so the aircraft flies level instead of climbing; nose up more than 3 degrees climbs
//  - Q and E: turn freely in the hover; at speed they swing the nose about 30 degrees off the path, no further
using System; using System.Collections.Generic; using System.Linq; using HarmonyLib; using UnityEngine;
public static class Handling
{
    const string Key = "VG31_Manticore"; const float Deg = Mathf.Rad2Deg;
    public static bool On = true; static bool Act => On && Host.Help;      // the test helper compares with and without
    static BepInEx.Logging.ManualLogSource log; static bool failed; static float lean; static Aircraft known; static object fbw, hover; static ConstantSpeedProp[] fans; static bool set; static float oldGain, oldVane; static Vector3 oldDiff; static TiltWingController tilting; static float back, cut, sum, kept, gas;
    static object F(object o, string n) => AccessTools.Field(o.GetType(), n).GetValue(o); static void S(object o, string n, object v) => AccessTools.Field(o.GetType(), n).SetValue(o, v);
    public static void Install(Harmony h, BepInEx.Logging.ManualLogSource l)
    {
        log = l; h.Patch(AccessTools.Method(typeof(HeloControlsFilter), "Filter"), new HarmonyMethod(typeof(Handling), nameof(Before)));
        h.Patch(AccessTools.Method(typeof(TiltWingController), "FixedUpdate"), new HarmonyMethod(typeof(Handling), nameof(TiltStart)), new HarmonyMethod(typeof(Handling), nameof(TiltEnd)));
        h.Patch(AccessTools.Method(typeof(ConstantSpeedProp), "FixedUpdate"), new HarmonyMethod(typeof(Handling), nameof(CutStart)), finalizer: new HarmonyMethod(typeof(Handling), nameof(CutEnd)));      // blade angle and engine power both follow the throttle
        h.Patch(AccessTools.Method(AccessTools.Inner(typeof(TiltWingController), "RotatorInput"), "Animate"), new HarmonyMethod(typeof(Handling), nameof(Lean)));
    }
    static void Fail(Exception e) { if (!failed) log.LogWarning("handling switched off: " + e); failed = true; back = 0; cut = 0; }
    static void Learn(Aircraft a, HeloControlsFilter f)
    {
        known = a; fbw = F(f, "heloFlyByWire"); hover = F(f, "autoHover"); oldGain = (float)F(hover, "errorGain"); oldVane = (float)F(fbw, "yawWeathervaneStrength"); back = 0; cut = sum = 0; set = false; tilting = a.GetComponentInChildren<TiltWingController>(true);
        fans = UnityEngine.Object.FindObjectsByType<ConstantSpeedProp>(FindObjectsSortMode.None).Where(p => (Aircraft)F(p, "aircraft") == a).ToArray(); if (fans.Length > 0) oldDiff = (Vector3)F(fans[0], "differentialControlFactors");
    }
    static void Values(bool on) { set = on; S(hover, "errorGain", on ? HoverLean : oldGain); S(fbw, "yawWeathervaneStrength", on ? Vane : oldVane); foreach (var p in fans) if (p != null) S(p, "differentialControlFactors", on ? new Vector3(oldDiff.x, oldDiff.y, oldDiff.z * Diff) : oldDiff); }
    public static float HoverLean = .04f, Vane = .4f, Diff = 1.5f, Level = .02f, MostSlip = 36, FastYaw = .45f, LevelP = .05f, LevelI = .02f, MostCut = .8f, Keep = .03f, MostAoA = 22, MostDown = 35, Hold = .06f, Turn = 1, Stand = .2f, SlowYaw = .5f;
    /// how much of the stick is left this many degrees before a limit; never turns the stick round, or the limit itself would throw the aircraft over
    static float Room(float degrees) => Mathf.Clamp01(Hold * degrees);
    static float Fade(float x, float full, float none) => Mathf.Clamp01((none - x) / (none - full));
    static void Before(HeloControlsFilter __instance, ControlInputs inputs)
    {
        if (failed) return;
        try
        {
            var a = (Aircraft)F(__instance, "aircraft"); if (a == null || a.definition == null || a.definition.jsonKey != Key || !GameManager.IsLocalAircraft(a) || a.rb == null) return;
            if (known != a) Learn(a, __instance); if (set != Act) Values(Act); back = 0; float was = cut; cut = 0; if (!Act || a.radarAlt < 1) { sum = 0; return; }
            var t = a.transform; var v = t.InverseTransformDirection(a.rb.linearVelocity); float speed = new Vector2(a.rb.linearVelocity.x, a.rb.linearVelocity.z).magnitude, bank = Mathf.Atan2(-t.right.y, t.up.y) * Deg, nose = Mathf.Asin(Mathf.Clamp(t.forward.y, -1, 1)) * Deg;      // speed is over the ground, so a straight climb counts as slow; right wing down and nose up are positive; stick pitch forward is positive
            float pitch = Firm.Soft(inputs.pitch), roll = Firm.Soft(inputs.roll), yaw = inputs.yaw;
            float free = Fade(v.z, 12, 32), slip = Mathf.Atan2(v.x, Mathf.Max(v.z, .1f)) * Deg, slipMax = Mathf.Lerp(MostSlip, 180, free);
            S(fbw, "yawWeathervaneStrength", Vane * (1 - .8f * Mathf.Abs(yaw)) * (1 - Fade(v.z, 10, 25)));      // Q and E held: the pull back into the wind lets go
            if (a.IsAutoHoverEnabled()) { back = Mathf.Clamp(v.z * .02f, -.18f, .18f); inputs.yaw = Mathf.Clamp(yaw, -Room(slipMax - slip), Room(slipMax + slip)); return; }
            float slow = Fade(speed, 18, 40), upright = Mathf.Clamp01((t.up.y - .2f) / .3f);
            // hands off and slow: back to level
            float still = Mathf.Clamp01(1 - Mathf.Abs(inputs.pitch) / .3f), flat = Mathf.Clamp01(1 - Mathf.Abs(inputs.roll) / .3f);
            pitch += Mathf.Clamp(nose * Level, -.3f, .3f) * slow * still; roll += Mathf.Clamp(-bank * Level, -.3f, .3f) * slow * flat;
            // hands off in the hover: the fans and a little bank take off the last of the speed
            float hover = Fade(speed, 10, 18) * Fade(inputs.throttle, .5f, .7f); roll += Mathf.Clamp(-v.x * .02f, -.1f, .1f) * hover * flat; float brake = Mathf.Clamp(v.z * .015f, -.12f, .12f) * hover * still;
            // fast: the nose stays where the pilot left it; the air would otherwise lift it a degree a second
            if (Mathf.Abs(inputs.pitch) > .06f || Mathf.Abs(bank) > 20 || slow > .5f) kept = nose; else pitch += Mathf.Clamp((nose - kept) * Keep, -.2f, .2f) * (1 - slow);
            // slow: the mouse to the side also turns the nose
            yaw += inputs.roll * SlowYaw * slow * upright;
            // banked at speed: the rates of a level turn at this bank go in before the flight computer, which would otherwise hold the nose where it is
            float fast = 1 - Fade(speed, 15, 35); var b = Mathf.Clamp(bank, -65, 65) / Deg; float w = 9.81f / Mathf.Max(speed, 20) * Turn * fast * upright, most = (float)((Vector3)F(fbw, "maxAngularVel")).x, mosty = ((Vector3)F(fbw, "maxAngularVel")).y;
            pitch -= w * Mathf.Sin(b) * Mathf.Tan(b) / most; yaw += w * Mathf.Sin(b) / mosty;
            // and the fans stand up to carry it round
            back = Stand * fast * upright * Mathf.Clamp01((1 / Mathf.Cos(b) - 1) * .8f + Mathf.Clamp01(-inputs.pitch) * .7f) + brake;
            // fast, hands off and not banked hard: no climb the pilot did not ask for.  Only takes thrust away, never adds; the throttle itself stays where the pilot put it
            float cruise = (1 - Fade(v.z, 30, 45)) * still * Fade(Mathf.Abs(bank), 30, 50) * upright, climb = a.rb.linearVelocity.y - a.speed * Mathf.Sin(Mathf.Max(nose - 3, 0) / Deg);
            if (cruise >= .5f) sum += inputs.throttle - gas; gas = inputs.throttle;      // a moved throttle does not make it jump or sink
            sum = cruise < .5f ? Mathf.MoveTowards(sum, 0, Time.fixedDeltaTime * .3f) : Mathf.Clamp(sum + climb * LevelI * Time.fixedDeltaTime, 0, MostCut);
            cut = Mathf.MoveTowards(was, Mathf.Clamp(climb * LevelP + sum, 0, MostCut) * cruise, Time.fixedDeltaTime * 1.5f);
            // the nose may lead the flight path only so far: beyond that the air throws the aircraft sideways or flat against the wind.  In the hover it is free
            float aoa = Mathf.Atan2(-v.y, Mathf.Max(v.z, .1f)) * Deg, aoaMax = Mathf.Lerp(MostAoA, 180, free), downMax = Mathf.Lerp(MostDown, 180, free);
            yaw = Mathf.Clamp(yaw, -Mathf.Min(Mathf.Lerp(FastYaw, 1, free), Room(slipMax - slip)), Mathf.Min(Mathf.Lerp(FastYaw, 1, free), Room(slipMax + slip))); pitch = Mathf.Clamp(pitch, -Room(aoaMax - aoa), Room(downMax + aoa));
            inputs.pitch = Mathf.Clamp(pitch, -1, 1); inputs.roll = Mathf.Clamp(roll, -1, 1); inputs.yaw = Mathf.Clamp(yaw, -1, 1);
        }
        catch (Exception e) { Fail(e); }
    }
    static bool Ours(ConstantSpeedProp p) { if (failed || cut <= 0 || fans == null) return false; foreach (var f in fans) if ((object)f == p) return true; return false; }
    static void CutStart(ConstantSpeedProp __instance, ControlInputs ___controlInputs, out float __state) { __state = -1; if (!Ours(__instance)) return; __state = ___controlInputs.throttle; ___controlInputs.throttle = Mathf.Max(__state - cut, Mathf.Min(__state, .1f)); }
    static void CutEnd(ControlInputs ___controlInputs, float __state) { if (__state >= 0) ___controlInputs.throttle = __state; }
    static bool mine; static void TiltStart(TiltWingController __instance) { mine = !failed && Act && known != null && __instance == tilting; lean = mine ? Mathf.MoveTowards(lean, back, Time.fixedDeltaTime * .5f) : lean; } static void TiltEnd() { mine = false; }
    static void Lean(ref float tiltCorrection) { if (mine) tiltCorrection -= lean; }
}
