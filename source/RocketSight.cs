// Impact point for the unguided rockets of the VG-31 Manticore.  The game shows where bombs will fall but not rockets; this adds a mark on the ground where the next rocket will land, its distance and flight time,
// a small range scale, and how far off a locked target the shot would be.  The path is worked out with the rules the game itself flies the rocket by (Missile.MotorThrust, Missile.ApplyAero), with values read from the rocket.
using System; using System.Collections.Generic; using System.Linq; using HarmonyLib; using UnityEngine; using UnityEngine.UI; using TMPro; using NuclearOption.UIStyleSystem; using NuclearOption.PhysicalHUD;
public class RocketSight : MonoBehaviour
{
    /// how near a shot has to pass to count as on target, metres
    static readonly Dictionary<string, float> Near = new Dictionary<string, float> { { "VG31_UR70", 6f }, { "VG31_HR160", 12f } };
    public static bool HasImpact; public static GlobalPosition Impact; public static float Range, FlightTime; public static double Cost; public static int Frames;      /* time spent, ms */ public static bool HasLead; public static GlobalPosition Lead; public static string Said = "", Into = "";
    static BepInEx.Logging.ManualLogSource log; static Sprite ring, solid, caret, ex; static bool failed;
    static object F(object o, string n) => AccessTools.Field(o.GetType(), n).GetValue(o);

    public static void Install(Harmony h, BepInEx.Logging.ManualLogSource l)
    {
        log = l; foreach (var t in new[] { typeof(HUDBoresightState), typeof(PhysicalHUDBoresightState) }) { h.Patch(AccessTools.Method(t, "SetHUDWeaponState", new[] { t == typeof(HUDBoresightState) ? typeof(Image) : typeof(MeshRenderer), typeof(Aircraft), typeof(WeaponStation) }), null, new HarmonyMethod(typeof(RocketSight), nameof(Chosen))); h.Patch(AccessTools.Method(t, "UpdateWeaponDisplay"), null, new HarmonyMethod(typeof(RocketSight), nameof(Frame))); }
    }
    static void Chosen(HUDWeaponState __instance, WeaponStation weaponStation)
    {
        try
        {
            var s = __instance.GetComponent<RocketSight>(); var m = weaponStation?.WeaponInfo?.weaponPrefab != null ? weaponStation.WeaponInfo.weaponPrefab.GetComponent<Missile>() : null; var key = m != null && m.definition != null ? m.definition.jsonKey : null;
            if (key == null || !Near.ContainsKey(key)) { if (s != null) { s.station = null; s.Hide(); } HasImpact = false; return; }
            if (s == null) { s = __instance.gameObject.AddComponent<RocketSight>(); s.Build(__instance); }
            s.Load(weaponStation, m, Near[key]);
        }
        catch (Exception e) { Fail(e); }
    }
    static void Frame(HUDWeaponState __instance, Aircraft aircraft, List<Unit> targetList)
    {
        if (failed) return; try { var s = __instance.GetComponent<RocketSight>(); if (s != null && s.station != null) { var t0 = System.Diagnostics.Stopwatch.GetTimestamp(); s.Show(aircraft, targetList); Cost += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; Frames++; } } catch (Exception e) { Fail(e); try { __instance.GetComponent<RocketSight>().Hide(); } catch { } }
    }
    static void Fail(Exception e) { if (!failed) log.LogWarning("rocket sight switched off: " + e); failed = true; HasImpact = false; }

    // ---- the rocket
    WeaponStation station; WeaponInfo info; int next; float near, mass, thrust, burn, fuel, fin, extra, rail; AnimationCurve lift, drag; readonly List<Vector3> path = new List<Vector3>(); readonly List<float> times = new List<float>();
    // the large pods are fired in salvos, so their mark is the middle of the pattern; the heavy rockets go in pairs
    void Load(WeaponStation st, Missile m, float n)
    {
        station = st; info = st.WeaponInfo; near = n; next = st.Weapons.Count > 30 ? 999 : 2; var mo = ((Array)F(m, "motors")).GetValue(0); mass = (float)F(m, "mass"); thrust = (float)F(mo, "thrust"); burn = (float)F(mo, "burnTime"); fuel = (float)F(mo, "fuelMass"); fin = (float)F(m, "finArea"); extra = (float)F(m, "supersonicDrag"); lift = (AnimationCurve)F(m, "liftCurve"); drag = (AnimationCurve)F(m, "dragCurve");
        var w = st.Weapons.OfType<MountedMissile>().FirstOrDefault(); rail = w != null && (float)F(w, "railLength") > 0 ? (float)F(w, "railSpeed") : 0;      // the game adds the rail speed only when there is a rail to run along
    }
    /// flies one rocket from the middle of the loaded tubes and looks for the first thing in its way
    bool Fly(Aircraft a, Vector3 from, Vector3 f, out Vector3 hit, out float time)
    {
        path.Clear(); times.Clear(); times.Add(0); float dt = Time.fixedDeltaTime, m = mass, left = fuel, rate = fuel / burn, y0 = from.GlobalY() - from.y; var wind = NetworkSceneSingleton<LevelInfo>.i.GetWind(from.ToGlobalPosition()); Vector3 p = from, v = a.rb.linearVelocity + f * rail, mark = from + f * 8f; int n = 0; time = 0; path.Add(p); float rho = LevelInfo.GetAirDensity(from.y + y0), c = LevelInfo.GetSpeedOfSound(from.y + y0);
        while (time < 20f)
        {
            float step = left > 0 ? dt : 2 * dt; time += step; var acc = new Vector3(0, -9.81f, 0); if (left > 0) { left -= rate * step; m -= rate * step; acc += f * (thrust / m); }
            var air = v - wind; float s2 = air.sqrMagnitude, s = Mathf.Sqrt(s2), al = Vector3.Angle(f, air) * Mathf.Deg2Rad, q = .5f * rho * s2 * fin, d = drag.Evaluate(al) * q, sp = v.magnitude;
            if (extra > 0) { if (sp > 1.1f * c) d *= 1 + extra; else if (sp > .9f * c) { float u = (.1f - Mathf.Min(Mathf.Abs((c - sp) / c), .1f)) / .1f; d *= 1 + u * u * u * (extra + .15f); } }
            if (s > 1) acc += (-air / s * d - Vector3.Cross(Vector3.Cross(f, air), air).normalized * (lift.Evaluate(al) * q)) / m;
            v += acc * step; p += v * step; path.Add(p); times.Add(time);
            if (++n % 5 == 0) { rho = LevelInfo.GetAirDensity(p.y + y0); c = LevelInfo.GetSpeedOfSound(p.y + y0); if (Blocked(a, mark, p, y0, out hit)) { time -= (p - hit).magnitude / v.magnitude; return true; } mark = p; }
        }
        hit = p; return false;
    }
    /// how long the rocket needs to get as far as this point (past the end of the path: at its last speed)
    float TimeTo(Vector3 q)
    {
        float far = (q - path[0]).magnitude, was = 0; int e = path.Count - 1; for (int i = 1; i <= e; i++) { float d = (path[i] - path[0]).magnitude; if (d >= far) return Mathf.Lerp(times[i - 1], times[i], (far - was) / Mathf.Max(d - was, .001f)); was = d; }
        return times[e] + (far - was) / Mathf.Max((path[e] - path[e - 1]).magnitude / Mathf.Max(times[e] - times[e - 1], .001f), 1);
    }
    static readonly RaycastHit[] hits = new RaycastHit[16];
    static bool Blocked(Aircraft a, Vector3 p, Vector3 q, float y0, out Vector3 hit)
    {
        var d = q - p; float len = d.magnitude, best = float.MaxValue; int k = -1; hit = q; if (len < .01f) return false; int n = Physics.RaycastNonAlloc(p, d / len, hits, len, PhysicsLayers.OnlySolid, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) { if (hits[i].distance >= best || hits[i].collider.transform.root == a.transform.root || hits[i].collider.GetComponentInParent<Missile>() != null) continue; best = hits[i].distance; k = i; }
        if (q.y + y0 < 0) { float w = p.y + y0 <= 0 ? 0 : len * (p.y + y0) / (p.y - q.y); best = Mathf.Min(best, w); }
        if (best > len) return false; hit = p + d / len * best; Into = k < 0 ? "water" : hits[k].collider.name; return true;
    }

    // ---- the display: the game has a flat one on the screen and one in space in front of the pilot; both get the same marks
    class Mark
    {
        public Image flat; public MeshRenderer solid3;
        public void Off() { if (flat != null) flat.enabled = false; if (solid3 != null) solid3.enabled = false; }
        public void Put(Vector3 p, float w, float h, float turn, Color c)
        {
            var t = flat != null ? flat.transform : solid3.transform; t.localPosition = p; t.localRotation = Quaternion.Euler(0, 0, turn);
            if (flat != null) { flat.rectTransform.sizeDelta = new Vector2(w, h); flat.color = c; flat.enabled = true; } else { t.localScale = new Vector3(w, h, 1); HUDMeshRendererHelper.SetColor(solid3, c); solid3.enabled = true; }
        }
    }
    const float Unit3 = .072f;      // one pixel of the flat display (1080 lines high) in units of the other
    Image cross; MeshRenderer cross3; Mark pip, line, bar, tickMin, tickMax, now, aim, lead, way; Mark[] all; TMP_Text text; float textSize;
    static Sprite Paint(int n, Func<float, float, float> ink) { var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; var px = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(ink(x + .5f - n / 2f, y + .5f - n / 2f))); t.SetPixels(px); t.Apply(true, true); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f)); }
    static void Strip(GameObject g, params Type[] keep) { foreach (var b in g.GetComponents<MonoBehaviour>()) if (!keep.Any(k => k.IsInstanceOfType(b))) DestroyImmediate(b); }
    Mark Make(string n, Sprite s, MeshRenderer like)
    {
        if (like == null) { var g = new GameObject("vg31_" + n, typeof(RectTransform)); g.layer = gameObject.layer; g.transform.SetParent(transform, false); var i = g.AddComponent<Image>(); i.sprite = s; i.raycastTarget = false; return new Mark { flat = i }; }
        var o = Instantiate(like.gameObject, transform); o.name = "vg31_" + n; Strip(o); var r = o.GetComponent<MeshRenderer>(); if (s != null) HUDMeshRendererHelper.SetBaseMap(r, s.texture); return new Mark { solid3 = r };
    }
    void Build(HUDWeaponState o)
    {
        if (ring == null) { ring = Paint(128, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return Mathf.Max(4.5f - Mathf.Abs(r - 40), 8.5f - r) + (r > 40 && r < 60 ? Mathf.Max(0, 3.4f - Mathf.Min(Mathf.Abs(x), Mathf.Abs(y))) : 0); }); solid = Paint(4, (x, y) => 1); caret = Paint(32, (x, y) => 14 - Mathf.Abs(x) - Mathf.Abs(y)); ex = Paint(64, (x, y) => Mathf.Min(5f - Mathf.Abs(Mathf.Abs(x) - Mathf.Abs(y)) * .707f, 30 - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)))); }
        MeshRenderer lineLike = null; TMP_Text hint;
        if (o is PhysicalHUDBoresightState) { cross3 = (MeshRenderer)F(o, "boresightCrosshair"); lineLike = (MeshRenderer)F(o, "leadLine"); hint = (TMP_Text)F(o, "fireHintText"); } else { cross = (Image)F(o, "boresight"); hint = (TMP_Text)F(o, "hint"); }
        Mark Bar(string n) => Make(n, lineLike == null ? solid : null, lineLike);
        line = Bar("line"); bar = Bar("bar"); tickMin = Bar("min"); tickMax = Bar("max"); aim = Bar("target"); now = Make("now", caret, cross3); pip = Make("impact", ring, cross3); way = Bar("way"); lead = Make("lead", ex, cross3); all = new[] { way, lead, line, bar, tickMin, tickMax, aim, now, pip };
        text = Instantiate(hint.gameObject, transform).GetComponent<TMP_Text>(); Strip(text.gameObject, typeof(TMP_Text)); text.name = "vg31_text"; text.raycastTarget = false; text.enabled = true; text.text = ""; text.alignment = TextAlignmentOptions.Top; text.enableAutoSizing = false; textSize = cross3 != null ? 12 : 15; text.fontSize = textSize; text.textWrappingMode = TextWrappingModes.NoWrap; text.lineSpacing = 0;
        var r = text.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(.5f, 1); r.sizeDelta = cross3 != null ? new Vector2(30, 6) : new Vector2(260, 60); r.localScale = Vector3.one; r.localRotation = Quaternion.identity; Hide();
    }
    void Hide() { if (all == null) return; foreach (var m in all) m.Off(); text.enabled = false; }
    void Show(Aircraft a, List<Unit> targets)
    {
        HasImpact = false; bool on = cross3 != null ? cross3.enabled : cross.enabled; if (a == null || a.rb == null || station.Ammo <= 0 || !on) { Hide(); return; }
        Vector3 from = Vector3.zero, dir = Vector3.zero; int n = 0; foreach (var w in station.Weapons) if (n < next && w != null && w.gameObject.activeInHierarchy && w.GetAmmoLoaded() > 0) { from += w.transform.position; dir += w.transform.forward; n++; } if (n == 0) { Hide(); return; } from /= n; dir.Normalize();
        bool ground = Fly(a, from, dir, out var hit, out var t); var theme = ThemeManager.Active.ColorTheme; float min = info.targetRequirements.minRange, max = info.targetRequirements.maxRange, range = (hit - a.transform.position).magnitude;
        HasImpact = ground; Impact = hit.ToGlobalPosition(); Range = range; FlightTime = t;
        Unit tgt = targets != null && targets.Count > 0 ? targets[0] : null; if (tgt != null && (tgt.disabled || !a.NetworkHQ.IsTargetPositionAccurate(tgt, 10))) tgt = null;
        // where a driving target will be when the rockets get there
        HasLead = false; var tp = Vector3.zero; if (tgt != null) { var tv = tgt.rb != null ? tgt.rb.linearVelocity : Vector3.zero; tp = tgt.transform.position; if (tv.sqrMagnitude > 1) { for (int i = 0; i < 3; i++) tp = tgt.transform.position + tv * TimeTo(tp); HasLead = (tp - a.transform.position).magnitude < max * 1.5f; Lead = tp.ToGlobalPosition(); } }
        bool good = ground && range >= min && range <= max; string word = !ground ? "NO IMPACT" : range < min ? "TOO CLOSE" : range > max ? $"MAX {max / 1000:0.0} KM" : "";
        if (tgt != null && good)
        {
            float miss = (hit - tp).magnitude; for (int i = 1; i < path.Count; i++) { var e = path[i] - path[i - 1]; var k = Mathf.Clamp01(Vector3.Dot(tp - path[i - 1], e) / Mathf.Max(e.sqrMagnitude, .001f)); miss = Mathf.Min(miss, (path[i - 1] + e * k - tp).magnitude); }
            var flat = Vector3.ProjectOnPlane(tp - a.transform.position, Vector3.up).normalized; var off = Vector3.ProjectOnPlane(hit - tp, Vector3.up); float along = Vector3.Dot(off, flat), side = Vector3.Dot(off, Vector3.Cross(Vector3.up, flat));
            word = miss <= near + tgt.maxRadius * .5f ? "ON TARGET" : Mathf.Abs(along) >= Mathf.Abs(side) ? $"{(along > 0 ? "LONG" : "SHORT")} {Mathf.Abs(along):0} M" : $"{(side > 0 ? "RIGHT" : "LEFT")} {Mathf.Abs(side):0} M";
        }
        Said = word; var col = good ? theme.AllClear : theme.Warning; var cam = SceneSingleton<CameraStateManager>.i.mainCamera; float u = 1; var c = cross3 != null ? cross3.transform.localPosition : cross.transform.localPosition; var root = cross3 != null ? SceneSingleton<PhysicalHUDRoot>.i : null; if (root != null) u = Unit3 * root.CzmRatio;
        Vector3 Spot(Vector3 world, out bool front) { if (root != null) return CameraHelper.WorldToCollimatedLocal(cam, transform, world, out front, root.CollimationDistance); var sc = cam.WorldToScreenPoint(world); front = sc.z > 0; sc.z = 0; var l = transform.InverseTransformPoint(sc); l.z = 0; return l; }
        var at = Spot(hit, out var seen); lead.Off(); way.Off();
        if (HasLead) { var to = Spot(tp, out var ahead); var tank = Spot(tgt.transform.position, out var ahead2); if (ahead && ahead2) { var lc = word == "ON TARGET" ? theme.AllClear : theme.Warning; lead.Put(to, 15 * u, 15 * u, 0, lc); var wd = to - tank; float wl = wd.magnitude - 8 * u; if (wl > 6 * u) way.Put(tank + wd.normalized * (wl / 2), wl, 1.8f * u, Mathf.Atan2(wd.y, wd.x) * Mathf.Rad2Deg, lc); } }
        if (ground && seen) pip.Put(at, 34 * u, 34 * u, 0, col); else pip.Off();
        var dl = at - c; float gap = dl.magnitude - (36 + 17) * u; if (ground && seen && gap > 4 * u) line.Put(c + dl.normalized * (36 * u + gap / 2), gap, 1.8f * u, Mathf.Atan2(dl.y, dl.x) * Mathf.Rad2Deg, col); else line.Off();
        var o = c + Vector3.down * 82 * u; Vector3 X(float r) => o + Vector3.right * (Mathf.Clamp01(r / (max * 1.25f)) * 120 - 60) * u;
        bar.Put(o, 120 * u, 1.8f * u, 0, theme.AllClear); tickMin.Put(X(min), 1.8f * u, 9 * u, 0, theme.AllClear); tickMax.Put(X(max), 1.8f * u, 13 * u, 0, theme.AllClear); if (ground) now.Put(X(range), 12 * u, 12 * u, 0, col); else now.Off(); if (tgt != null) aim.Put(X((tgt.transform.position - a.transform.position).magnitude), 3.5f * u, 16 * u, 0, theme.Warning); else aim.Off();
        text.enabled = true; text.transform.localPosition = o + Vector3.down * 10 * u; if (cross3 != null) text.transform.localScale = Vector3.one * (u / Unit3); text.color = col; text.text = (ground ? $"{range / 1000:0.00} KM  {t:0.0} S" : "") + (word != "" ? (ground ? "\n" : "") + word : "");
    }
}
