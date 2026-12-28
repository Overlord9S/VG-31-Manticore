// Shows the three Manticore cover pictures on the game's loading screen: every second loading screen is one of them, in turn; the others stay the game's own.
// The pictures are inside this dll.  Only the one on show is kept in memory.
using System; using System.IO; using HarmonyLib; using UnityEngine;
static class Covers
{
    static readonly string[] Names = { "1-sunrise", "2-carrier", "3-desert" };
    static BepInEx.Logging.ManualLogSource log; static AccessTools.FieldRef<LoadingScreen, int> count; static int turn; static Sprite shown;
    internal static void Install(Harmony h, BepInEx.Logging.ManualLogSource l)
    {
        log = l; count = AccessTools.FieldRefAccess<LoadingScreen, int>("activeCount"); turn = 2 * (Environment.TickCount & 0xffff) % 6;
        h.Patch(AccessTools.Method(typeof(LoadingScreen), "ShowLoadingScreen"), new HarmonyMethod(typeof(Covers), nameof(Show)));
    }
    /// the game shows the picture it is given and picks one of its own when it is given none
    static void Show(LoadingScreen __instance, ref Sprite __0)
    {
        try
        {
            if (GameManager.IsHeadless || __0 != null || count(__instance) > 0) return;
            int t = turn; turn = (turn + 1) % 6; var old = shown; shown = null;
            if (t % 2 == 0) __0 = shown = Load(Names[t / 2]);
            if (old != null) { UnityEngine.Object.Destroy(old.texture); UnityEngine.Object.Destroy(old); }
        }
        catch (Exception e) { log.LogWarning("no cover picture: " + e); }
    }
    static Sprite Load(string name)
    {
        using var s = typeof(Covers).Assembly.GetManifestResourceStream(name); var b = new MemoryStream(); s.CopyTo(b);
        var t = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = "VG31 cover " + name, wrapMode = TextureWrapMode.Clamp }; if (!t.LoadImage(b.ToArray(), true)) { UnityEngine.Object.Destroy(t); return null; }
        var p = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect); p.name = t.name; p.hideFlags = t.hideFlags = HideFlags.HideAndDontSave; return p;
    }
}
