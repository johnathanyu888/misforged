using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(90)]
public class Menu : MonoBehaviour
{
    class Row { public System.Func<string> text; public System.Action<int> act; public bool sides; }
    const int Lines = 11; const float Wide = .74f, High = .052f, Top = .30f; Game game; readonly List<Row> rows = new(); readonly Words[] texts = new Words[Lines]; Words title; Transform slate; Material mat; int over = -1, waiting = -1; float palm, cool; readonly bool[] was = new bool[2]; string page = ""; static readonly int Lit = Shader.PropertyToID("_Row");
    public bool Open => slate.gameObject.activeSelf; public string Page => page;

    public static Menu Make(Game g)
    {
        var m = new GameObject("Menu").AddComponent<Menu>(); m.transform.SetParent(g.transform); m.game = g; m.slate = new GameObject("Slate").transform; m.slate.SetParent(m.transform); m.mat = new Material(g.pageMat); var back = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(back.GetComponent<Collider>()); back.transform.SetParent(m.slate, false); back.transform.localScale = new(.84f, .84f, 1); back.transform.localPosition = new(0, 0, .004f); var r = back.GetComponent<MeshRenderer>(); r.sharedMaterial = m.mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        m.title = Words.Make(m.slate, new(0, .370f, 0), .046f, Style.Heat, .8f); for (int i = 0; i < Lines; i++) m.texts[i] = Words.Make(m.slate, new(0, Top - i * High, 0), .031f, Style.Plain, .84f); m.slate.gameObject.SetActive(false); return m;
    }


    void Add(System.Func<string> text, System.Action act) => rows.Add(new Row { text = text, act = _ => act() }); void Add(string text, System.Action act = null) => rows.Add(new Row { text = () => text, act = act == null ? null : _ => act() });
    void Side(System.Func<string> text, System.Action<int> act) => rows.Add(new Row { text = () => "<     " + text() + "     >", act = d => { act(d); game.Apply(); }, sides = true });
    static string Yes(bool b) => b ? "on" : "off"; static float Nudge(float v, int d, float by, float lo, float hi) => Mathf.Clamp(Mathf.Round((v + d * by) / by) * by, lo, hi);
    public void Go(string to)
    {
        if (Open && to != page) Sounds.Now?.Play("page", slate.position, .8f); page = to; rows.Clear(); waiting = -1; over = -1; var s = Save.Now.settings; title.Said = to switch { "" => "Misforged  <size=45%>version " + Game.Version + "</size>", "keys2" => "Keys", _ => char.ToUpper(to[0]) + to[1..] };
        switch (to)
        {
            case "": Add("Continue", Close); Add("Choose a round", () => Go("rounds")); Add("Spellbook", () => Go("spellbook")); Add("Settings", () => Go("settings")); Add("Keys", () => Go("keys")); Add(() => game.tutor.Teaching ? "Skip the tutorial" : "Play the tutorial", () => { if (game.tutor.Teaching) game.tutor.Skip(); else game.tutor.Begin(); Close(); }); Side(() => "Headset: first forge in your real room: " + Yes(s.room), _ => s.room = !s.room); break;
            case "rounds": for (int i = 1; i <= 9; i++) { int n = i; Add(() => (n == game.rounds.round ? "> " : "") + (n switch { 8 => "Round 8: the dragon", 9 => "Endless", _ => "Round " + n }), () => { game.Jump(n); Close(); }); } Add("Back", () => Go("")); break;
            case "spellbook":
                {
                    var known = game.magic.known; string Name(int m) => known.Contains(m) ? Elements.All[m].name + (m is 1 or 2 or 4 or 8 ? "" : " = " + string.Join(" + ", new[] { 1, 2, 4, 8 }.Where(b => (m & b) != 0).Select(b => Elements.All[b].name.ToLower()))) : "?"; var order = Enumerable.Range(1, 15).OrderBy(m => new[] { 1, 2, 4, 8 }.Count(b => (m & b) != 0)).ToArray();
                    Add(string.Join("     ", order.Take(4).Select(Name))); for (int i = 4; i < 10; i++) Add(Name(order[i])); Add(Name(order[10]) + "     " + Name(order[11])); Add(Name(order[12]) + "     " + Name(order[13])); Add(Name(order[14]) + $"          {known.Count(k => k >= 100)} of 45 spells cast"); Add("Back", () => Go("")); break;
                }
            case "settings":
                Side(() => "Sword hand: " + (s.lefty ? "left" : "right"), _ => s.lefty = !s.lefty); Side(() => $"Height: {s.height * 100:+0;-0;0} cm", d => s.height = Nudge(s.height, d, .05f, -.3f, .6f)); Side(() => "Move by: " + (s.leans ? "leaning" : s.jogs ? "jogging on the spot" : "staying put, low energy"), d => { int now = (s.leans ? 0 : s.jogs ? 1 : 2) + (d < 0 ? 2 : 1); s.leans = now % 3 == 0; s.jogs = now % 3 != 2; }); Side(() => $"Jogging starts: {(s.bounce < .9f ? "hard" : s.bounce > 1.1f ? "easily" : "normal")}", d => s.bounce = Nudge(s.bounce, d, .25f, .75f, 1.5f)); Side(() => "Darken edges when running: " + Yes(s.darken), _ => s.darken = !s.darken);
                Side(() => $"Sounds: {s.sound * 100:F0}%", d => s.sound = Nudge(s.sound, d, .1f, 0, 1)); Side(() => $"Music: {s.music * 100:F0}%", d => s.music = Nudge(s.music, d, .1f, 0, 1)); Side(() => "Subtitles: " + Yes(s.subtitles), _ => s.subtitles = !s.subtitles); Side(() => "Rune glow: " + Rune.Glows[s.glow % Rune.Glows.Length].name, d => s.glow = (s.glow + d + Rune.Glows.Length) % Rune.Glows.Length); Side(() => "Flashes: " + Yes(s.flashes), _ => s.flashes = !s.flashes); Add("Back", () => Go("")); break;
            case "keys": case "keys2":
                { int from = to == "keys" ? 0 : 7; for (int i = from; i < (to == "keys" ? 7 : Binds.Names.Length); i++) { int k = i; Add(() => Binds.Names[k] + ":  " + (waiting == k ? "press a key" : Binds.Of((Act)k).ToString().Replace("Digit", "")), () => waiting = k); } Add(to == "keys" ? "More keys" : "First keys", () => Go(to == "keys" ? "keys2" : "keys")); Add("Put them all back", () => { s.keys = (int[])Binds.Default.Clone(); Save.Write(); }); Add("Back", () => Go("")); break; }
        }
        Show();
    }
    void Show() { for (int i = 0; i < Lines; i++) { bool on = i < rows.Count; texts[i].gameObject.SetActive(on); if (!on) continue; texts[i].Said = rows[i].text(); texts[i].Dye = rows[i].act == null ? new Color(.78f, .84f, .92f) : i == over ? Color.white : new Color(.96f, .93f, .86f); } mat.SetFloat(Lit, over < 0 || over >= rows.Count || rows[over].act == null ? -1 : (Top - over * High + .42f) / .84f); }

    public void Begin() { if (Open) return; Sounds.Now?.Play("menu", game.player.Head); Time.timeScale = 0; var cam = Camera.main.transform; var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; if (f == Vector3.zero) f = Vector3.forward; slate.SetPositionAndRotation(cam.position + f * (game.player.Hands ? .52f : .80f) + Vector3.down * .06f, Quaternion.LookRotation(f)); if (game.player.Desk) slate.SetPositionAndRotation(cam.position + cam.forward * .80f, cam.rotation); slate.gameObject.SetActive(true); game.player.paused = true; cool = .25f; Go(""); }
    public void Close() { if (!Open) return; Sounds.Now?.Play("shut", slate.position); slate.gameObject.SetActive(false); Time.timeScale = 1; game.player.paused = false; Save.Write(); }
    void OnDestroy() { if (slate && Open) Time.timeScale = 1; Destroy(mat); }
    public void Press(int i, int side = 1) { if (i < 0 || i >= rows.Count || rows[i].act == null) return; Sounds.Now?.Play("press", slate.position); rows[i].act(side); if (Open) Show(); }

    void Update()
    {
        float dt = Time.unscaledDeltaTime; cool -= dt; var k = Keyboard.current;
        if (waiting >= 0 && k != null) { var hit = k.allKeys.FirstOrDefault(x => x != null && x.wasPressedThisFrame); if (hit != null) { if (hit.keyCode != Key.Escape) Binds.Set((Act)waiting, hit.keyCode); waiting = -1; Save.Write(); Show(); } return; }
        if (Binds.Down(Act.Menu) || Open && k != null && k.escapeKey.wasPressedThisFrame) { if (Open) Close(); else Begin(); return; }
        if (Summoned(dt)) { if (Open) Close(); else Begin(); return; }
        var off = game.player.Off; bool flat = off.tracked && !off.Unseen && !off.held && !off.Tucked && !game.player.Running && off.Curl4 < .16f && off.curl[0] < .4f && Vector3.Dot(off.Facing, (game.player.Head - off.palm).normalized) > .86f && Vector3.Dot(game.player.Aiming, (off.palm - game.player.Head).normalized) > .88f && off.speed.magnitude < .2f; float held = palm; palm = flat && game.magic.Rested > 1.5f ? palm + dt : 0; if (!Open) { if (palm >= 1 && held < 1) Hint.Say("Keep your palm still to open the menu", 1.4f); if (palm > 2.4f) { palm = -2; Begin(); } return; }
        int now = Touch(slate, game.player, Line, Wide, was, 9, out bool press, out int side); if (now != over) { if (now >= 0 && now < rows.Count && rows[now].act != null) Sounds.Now?.Play("hover", slate.position, 1.2f); over = now; Show(); } if (press && now >= 0 && cool < 0) { cool = .18f; Press(now, side); }
    }
    float pinch; bool pressed;
    bool Summoned(float dt)
    {
        bool press = UnityEngine.XR.Hands.MetaAimHand.left is { added: true } aim && ((UnityEngine.XR.Hands.MetaAimFlags)aim.aimFlags.ReadValue() & UnityEngine.XR.Hands.MetaAimFlags.MenuPressed) != 0, now = press && !pressed; pressed = press; var p = game.player; bool any = false; foreach (var h in new[] { p.left, p.right }) any |= h.tracked && !h.Unseen && !h.held && !h.call && h.Pinch && !(h == p.Arm && p.Armed) && Vector3.Dot(h.Facing, (p.Head - h.palm).normalized) > .7f && Vector3.Dot(p.Aiming, (h.palm - p.Head).normalized) > .75f;
        if (any && !game.magic.Busy && !game.magic.other.Busy) { if (pinch >= 0 && (pinch += dt) > .3f) now = true; } else pinch = pinch < 0 && any ? pinch : 0; if (now) { pinch = -1; if (cool > 0) return false; cool = .6f; } return now;
    }
    public static int Touch(Transform slate, Player player, System.Func<float, int> line, float wide, bool[] was, float far, out bool press, out int side)
    {
        int now = -1; side = 1; press = false;
        if (player.Off.tracked || player.Arm.tracked) { for (int i = 0; i < 2; i++) { var h = i == 0 ? player.left : player.right; if (!h.tracked) continue; var p = slate.InverseTransformPoint(h.points[10]); bool through = p.z > -.008f && p.z < .07f; if (Mathf.Abs(p.x) < wide / 2 && p.z > -.12f && p.z < .07f && line(p.y) is var l and >= 0) { now = l; side = p.x < 0 ? -1 : 1; if (through && !was[i]) press = true; } was[i] = through; } }
        else { var plane = new Plane(slate.forward, slate.position); var to = player.Raw; if (plane.Raycast(new Ray(player.From, to), out float d) && d < far) { var p = slate.InverseTransformPoint(player.From + to * d); if (Mathf.Abs(p.x) < wide / 2 && line(p.y) is var l and >= 0) { now = l; side = p.x < 0 ? -1 : 1; } } press = player.Clicks; } return now;
    }
    static int Line(float y) { int i = Mathf.RoundToInt((Top - y) / High); return i is >= 0 and < Lines && Mathf.Abs(Top - i * High - y) < High * .5f ? i : -1; }
}
