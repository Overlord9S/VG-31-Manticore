// Keeps the weapon menu of the VG-31 Manticore to the game's own weapons and its own.  Other weapon mods add theirs to every aircraft they find; no other aircraft and no other mod is touched.
// It also ends the range shown for the Super Hellfire at 25 km: the game works that number out from the height of the launch, and in thin air it grows.
using System; using System.Collections.Generic; using System.Linq; using BepInEx; using HarmonyLib; using UnityEngine; using UnityEngine.SceneManagement;
[assembly: System.Reflection.AssemblyVersion("1.0.23.0")] [assembly: System.Reflection.AssemblyFileVersion("1.0.23.0")]
[BepInPlugin("vg31.manticore.loadout", "VG-31 Manticore Loadout", "1.0.23")]
public class ManticoreLoadout : BaseUnityPlugin
{
    static readonly HashSet<string> Own = new HashSet<string> { "turret_30mmHE_750", "RocketPod1_single", "Rocket2_4Pod", "VG31_UR70_pod19", "VG31_HR160_quad", "VG31_SuperHellfire_quad", "VG31_SuperHellfire_double", "AGM1_quad", "AGM1_double_compact", "ATGM1_quad", "AGM_heavy_single", "AGM_scanner1_double_compact", "IRMS1_triple", "IRMS1_double", "AAM3_single", "AAM1_single", "AAM2_single", "VG31_Viper_single", "VG31_Viper_double", "gunpod_20mm", "ECMPod1" };
    static readonly HashSet<string> Places = new HashSet<string> { "gun_L", "hp_in_L", "hp_mid_L", "hp_out_L" }, Sets = new HashSet<string> { "Wing Guns", "Inner Pylons", "Middle Pylons", "Outer Pylons" };
    static BepInEx.Logging.ManualLogSource log;
    void Update() => Host.Keys();
    void Awake() { log = Logger; var h = new Harmony("vg31.manticore.loadout"); foreach (var n in new[] { "GetAvailableWeaponsNonAlloc", "MountAllowedHardpoint" }) h.Patch(AccessTools.Method(typeof(WeaponChecker), n), new HarmonyMethod(typeof(ManticoreLoadout), nameof(Clean))); h.Patch(AccessTools.Method(typeof(Missile), "CalcRange"), null, new HarmonyMethod(typeof(ManticoreLoadout), nameof(Reach))); SceneManager.sceneLoaded += (a, b) => Prefab(); try { RocketSight.Install(h, Logger); } catch (Exception e) { Logger.LogWarning("no rocket sight: " + e); } try { Host.Install(h, Logger, Config); } catch (Exception e) { Logger.LogWarning("no host check, so no flight help: " + e); } try { Handling.Install(h, Logger); } catch (Exception e) { Logger.LogWarning("no handling help: " + e); } try { Firm.Install(h, Logger, Config); } catch (Exception e) { Logger.LogWarning("no firm control: " + e); } try { Covers.Install(h, Logger); } catch (Exception e) { Logger.LogWarning("no cover pictures: " + e); } try { Scope.Install(h, Logger); } catch (Exception e) { Logger.LogWarning("no radar picture: " + e); } }
    /// the lists on the aircraft itself, for the mission editor, which reads them without asking the weapon checker
    static void Prefab()
    {
        try { if (Encyclopedia.i == null) return; var d = Encyclopedia.i.aircraft.FirstOrDefault(a => a != null && a.jsonKey == "VG31_Manticore"); if (d == null || d.unitPrefab == null) return; var wm = d.unitPrefab.GetComponentInChildren<WeaponManager>(true); if (wm != null) foreach (var s in wm.hardpointSets) Clean(s); }
        catch (Exception e) { log.LogWarning(e); }
    }
    static void Reach(Missile __instance, ref float __result, ref float noEscapeDistance) { if (__instance.definition == null || __instance.definition.jsonKey != "VG31_SuperHellfire") return; __result = Mathf.Min(__result, 25000f); noEscapeDistance = Mathf.Min(noEscapeDistance, 25000f); }
    static void Clean(HardpointSet hardpointSet)
    {
        var s = hardpointSet; if (s == null || s.weaponOptions == null || s.hardpoints == null || s.hardpoints.Count == 0 || !Sets.Contains(s.name)) return;
        var t = s.hardpoints[0].transform; if (t == null || !Places.Contains(t.name)) return;
        var gone = s.weaponOptions.Where(m => m != null && !Own.Contains(m.jsonKey)).Select(m => m.mountName).ToArray(); if (gone.Length == 0) return;
        s.weaponOptions.RemoveAll(m => m != null && !Own.Contains(m.jsonKey)); log.LogInfo($"{s.name}: left out {gone.Length} weapons of other mods: {string.Join(", ", gone)}");
    }
}
