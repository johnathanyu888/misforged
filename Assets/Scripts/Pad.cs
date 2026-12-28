using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public static class Pad
{
    static int frame = -1; static bool left, was, down; static Quaternion? aim; static bool? emulator; public static bool Over;
    public static bool Emulator => emulator ??= Application.platform == RuntimePlatform.Android && (SystemInfo.processorType.ToLower().Contains("x86") || SystemInfo.processorType.ToLower().Contains("intel") || SystemInfo.processorType.ToLower().Contains("amd") || (SystemInfo.deviceModel + SystemInfo.deviceName).ToLower().Contains("emulator"));
    public static bool Left { get { Read(); return left && !Over; } } public static bool Raw { get { Read(); return left; } } public static bool Click { get { Read(); return left && !was; } }
    public static Quaternion? Turn { get { Read(); return aim is { } a ? Camera.main.transform.localRotation * a : null; } }
    static void Read()
    {
        if (frame == Time.frameCount) return; frame = Time.frameCount; was = left; bool now = Mouse.current != null && Mouse.current.leftButton.isPressed; var head = Camera.main.transform;
        foreach (var d in InputSystem.devices) if (d.name.StartsWith("PicoHandInteraction") && d.TryGetChildControl("pinchValue") is AxisControl p && p.ReadValue() > .6f) { now = true; if (d.TryGetChildControl("pinchPose/position") is Vector3Control at && at.ReadValue() is var pinch && pinch != Vector3.zero && pinch - head.localPosition + head.localRotation * Vector3.right * .032f is { sqrMagnitude: > .01f } to) aim = Quaternion.Inverse(head.localRotation) * Quaternion.LookRotation(to); }
        left = now && down; down = now;
    }
}

public class Mana : MonoBehaviour
{
    const float Long = .10f, High = .010f; Game game; Transform fill, all; Material back, front; float shown = 1; public bool Shown => all.gameObject.activeSelf; public float Level => shown;
    public static Mana Make(Game g)
    {
        var m = new GameObject("Mana").AddComponent<Mana>(); m.transform.SetParent(g.transform); m.game = g; m.all = new GameObject("Bar").transform; m.all.SetParent(m.transform, false); Material Mat(int queue) { var x = new Material(g.edgeMat) { renderQueue = queue }; x.SetFloat("_Hole", -20); return x; } m.back = Mat(3016); m.front = Mat(3017); m.back.SetColor("_Tint", new(.01f, .02f, .05f, .80f));
        Transform Quad(string name, Material mat) { var o = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(o.GetComponent<Collider>()); o.name = name; o.transform.SetParent(m.all, false); var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return o.transform; }
        Quad("Back", m.back).localScale = new(Long + .005f, High + .005f, 1); m.fill = Quad("Fill", m.front); Words.Make(m.all, new(0, .017f, 0), .013f, Style.Plain, .2f).Said = "Mana"; m.all.gameObject.SetActive(false); return m;
    }
    void LateUpdate()
    {
        var magic = game.magic; var h = magic.By; var p = game.player; bool on = !p.paused && (game.rounds.Fighting || magic.Busy) && !h.held && h.glove && (!p.Hands || h.tracked); if (Shown != on) all.gameObject.SetActive(on); if (!on) return;
        var wrist = h.glove.transform.position; var to = (wrist - p.Head).normalized; var side = Vector3.Cross(Vector3.up, to).normalized * (h.left ? -1 : 1); var at = wrist + side * .10f - to * .05f + Vector3.down * .02f; all.SetPositionAndRotation(at, Quaternion.LookRotation(p.Aiming));
        shown = Mathf.MoveTowards(shown, magic.charge, Time.deltaTime * 1.5f); fill.localScale = new(Mathf.Max(.0001f, Long * shown), High, 1); fill.localPosition = new((shown - 1) * Long * .5f, 0, -.0005f); float beat = .5f + .5f * Mathf.Sin(Time.time * 7); front.SetColor("_Tint", magic.Low ? new(1.2f, .15f, .08f, .5f + .5f * beat) : new(.16f, .48f, 1.5f, .95f));
    }
    void OnDestroy() { Destroy(back); Destroy(front); }
}

public class Bar : MonoBehaviour
{
    static readonly (string name, Act act)[] Keys = { ("Grab", Act.Grab), ("Stab", Act.Stab), ("Sheathe", Act.Sheathe), ("Hurl", Act.Hurl), ("Fire", Act.Fire), ("Wind", Act.Wind), ("Water", Act.Water), ("Stone", Act.Stone), ("Merge", Act.Combine), ("Throw", Act.Throw), ("Wave", Act.Wave), ("Imbue", Act.Smear), ("Rune", Act.Rune), ("Menu", Act.Menu), ("Turn left", Act.Menu), ("Look up", Act.Menu), ("Walk", Act.Forward), ("Look down", Act.Menu), ("Turn right", Act.Menu) };
    const float Wide = .118f, High = .062f; readonly List<Words> texts = new(); Player player; Transform slate, dot; MeshRenderer dotLook; Material aim, held; int over = -1, beats; float timed; readonly List<MeshRenderer> tiles = new(); Material plain, lit;
    public static Bar Make(Game g)
    {
        var b = new GameObject("Buttons").AddComponent<Bar>(); b.transform.SetParent(g.transform); b.player = g.player; bar = b; b.slate = new GameObject("Slate").transform; b.slate.SetParent(b.transform); b.plain = new Material(g.edgeMat); b.plain.SetFloat("_Hole", -20); b.plain.SetColor("_Tint", new(.03f, .035f, .06f, .86f)); b.plain.renderQueue = 3015; b.lit = new Material(b.plain); b.lit.SetColor("_Tint", new(.55f, .28f, .06f, .9f));
        for (int i = 0; i < Keys.Length; i++) { var at = Spot(i); var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(b.slate, false); q.transform.localPosition = at + Vector3.forward * .004f; q.transform.localScale = new(Wide * .94f, High * .90f, 1); var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = b.plain; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.tiles.Add(r); var w = Words.Make(b.slate, at, .021f, Style.Plain, Wide); w.Said = i < 14 ? $"{Keys[i].name} <size=70%>{Binds.Name(Keys[i].act)}</size>" : Keys[i].name; b.texts.Add(w); }
        var o = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(o.GetComponent<Collider>()); b.dot = o.transform; b.dot.SetParent(b.transform); b.dotLook = o.GetComponent<MeshRenderer>(); b.dotLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.aim = new Material(b.plain); b.aim.SetFloat("_Ring", 1); b.aim.SetColor("_Tint", new(1, .85f, .5f, .95f)); b.aim.renderQueue = 3900; b.held = new Material(b.aim); b.held.SetFloat("_Ring", 0); b.held.SetColor("_Tint", new(1, .55f, .15f, .95f)); b.dotLook.sharedMaterial = b.aim; o.SetActive(false);
        b.slate.localScale = Vector3.one * .253f; b.slate.gameObject.SetActive(false); return b;
    }
    static Bar bar; public static bool Over(Player p) => Pad.Over = bar && bar.slate.gameObject.activeSelf && bar.Find() >= 0;
    int Find() { if (new Plane(slate.forward, slate.position).Raycast(new Ray(player.From, player.Raw), out float d)) { var p = slate.InverseTransformPoint(player.From + player.Raw * d); for (int i = 0; i < Keys.Length; i++) { var s = Spot(i); if (Mathf.Abs(p.x - s.x) < Wide * .5f && Mathf.Abs(p.y - s.y) < High * .5f) return i; } } return -1; }
    static Vector3 Spot(int i) { int row = i / 7, n = row == 2 ? Keys.Length - 14 : 7, k = i % 7; return new((k - (n - 1) * .5f) * Wide, -row * High, 0); }
    void Update()
    {
        bool on = player.Desk && !player.paused; Aim(); if (slate.gameObject.activeSelf != on) { slate.gameObject.SetActive(on); } if (!on) { Pad.Over = false; return; } beats++; if ((timed += Time.unscaledDeltaTime) > 5) { Debug.Log($"MISFORGED fps {beats / timed:F0}, round {Game.Now.rounds.round}, enemies {Game.Now.rounds.Alive.Count}"); beats = 0; timed = 0; } var cam = Camera.main.transform; slate.SetPositionAndRotation(cam.position + cam.rotation * new Vector3(0, -.102f, .198f), cam.rotation * Quaternion.Euler(33, 0, 0));
        int now = Find();
        if (now != over) { if (over >= 0) tiles[over].sharedMaterial = plain; if (now >= 0) tiles[now].sharedMaterial = lit; over = now; } if (now is >= 0 and < 14 && Pad.Click) Binds.Press(Keys[now].act); if (now == 16 && Pad.Raw) Binds.Press(Act.Forward, .1f); var k = UnityEngine.InputSystem.Keyboard.current; float dt = Time.deltaTime; bool On(int tile, Key key) => now == tile && Pad.Raw || k != null && k[key].isPressed; player.Turn(((On(18, Key.RightArrow) ? 1 : 0) - (On(14, Key.LeftArrow) ? 1 : 0)) * 75 * dt, ((On(15, Key.UpArrow) ? 1 : 0) - (On(17, Key.DownArrow) ? 1 : 0)) * 55 * dt);
    }
    void Aim()
    {
        if (dot.gameObject.activeSelf != player.Desk) dot.gameObject.SetActive(player.Desk); if (!player.Desk) return; var cam = Camera.main.transform; var to = player.Raw; float far = 3; if (player.paused) far = .8f; else if (Physics.Raycast(player.From, to, out var hit, 3, 1 << Sword.Stops)) far = hit.distance - .03f; if (!player.paused && new Plane(slate.forward, slate.position).Raycast(new Ray(player.From, to), out float d) && d < .8f && over >= 0) far = d - .005f;
        dot.SetPositionAndRotation(player.From + to * far, Quaternion.LookRotation(to)); dot.localScale = Vector3.one * (far * (Pad.Left ? .016f : .026f)); dotLook.sharedMaterial = Pad.Left ? held : aim;
    }
    void OnDestroy() { Destroy(aim); Destroy(held); Destroy(plain); Destroy(lit); }
}
