// The radar picture on the cockpit scope.  The screen comes from a helicopter without a radar, so it has no radar cone, and the game then always draws the turning camera sweep.
// This adds the cone: with the radar on the game shows it and sweeps ahead only; with the radar off it hides both.
using System; using HarmonyLib; using UnityEngine; using UnityEngine.UI;
public static class Scope
{
    static BepInEx.Logging.ManualLogSource log; static Sprite disc;
    public static void Install(Harmony h, BepInEx.Logging.ManualLogSource l) { log = l; h.Patch(AccessTools.Method(typeof(TacScreen), "Initialize"), null, new HarmonyMethod(typeof(Scope), nameof(Add))); }
    static void Add(TacScreen __instance, Aircraft aircraft, ref Image ___radarCone, Image ___scanLine, Transform ___iconLayer)
    {
        try
        {
            if (aircraft == null || aircraft.definition == null || aircraft.definition.jsonKey != "VG31_Manticore" || ___radarCone != null || ___scanLine == null || ___iconLayer == null) return;
            if (aircraft.radar == null) { log.LogWarning("scope: no radar yet"); return; }
            if (disc == null) disc = Disc();
            var layer = (RectTransform)___iconLayer; var g = new GameObject("radarCone", typeof(RectTransform)); g.layer = layer.gameObject.layer; var r = (RectTransform)g.transform; r.SetParent(layer.parent, false); r.SetSiblingIndex(layer.GetSiblingIndex());
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.sizeDelta = Vector2.one * layer.rect.height; r.position = layer.position; r.localScale = layer.localScale;
            float half = Mathf.Clamp((float)AccessTools.Field(typeof(Radar), "radarCone").GetValue(aircraft.radar), 5, 180); r.localEulerAngles = new Vector3(0, 0, half);      // the wedge starts at the top and runs clockwise
            var i = g.AddComponent<Image>(); i.sprite = disc; i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Radial360; i.fillOrigin = (int)Image.Origin360.Top; i.fillClockwise = true; i.fillAmount = half / 180; i.raycastTarget = false; i.color = new Color(.25f, 1, .35f, .035f); i.enabled = false;
            ___radarCone = i; log.LogInfo($"scope: radar cone {half * 2:0} degrees");
        }
        catch (Exception e) { log.LogWarning("scope: " + e); }
    }
    static Sprite Disc()
    {
        const int n = 256; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - n / 2f + .5f, y - n / 2f + .5f).magnitude; c[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(n / 2f - 1 - d))); }
        t.SetPixels32(c); t.Apply(false, true); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
    }
}
