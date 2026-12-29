using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(90)]
public class Board : MonoBehaviour
{
    const float Wide = .86f, High = .066f, Top = .212f; const int Lines = 9, Info = 2; static readonly Vector3 Spot = new(6.74f, 1.32f, .46f); static readonly int Lit = Shader.PropertyToID("_Row");
    Game game; Player player; Transform slate; Material mat; Words title; readonly Words[] texts = new Words[Lines]; readonly List<(string text, Color dye, System.Action act)> rows = new(); readonly Dictionary<string, int> bag = new(); readonly bool[] was = new bool[2]; int over = -1, won; float cool, tick; string shown = ""; SwordData mine; (float keen, float kg, float tough, float span) old;
    public bool Seen => slate.gameObject.activeSelf; public IReadOnlyList<string> Text => rows.Select(r => r.text).ToList(); public Vector3 At => slate.position;
    static readonly Color Plain = new(.80f, .76f, .68f), Choice = new(1, .84f, .50f), Good = new(.55f, .95f, .50f), Bad = new(1, .52f, .38f);

    public static Board Make(Game g)
    {
        var b = new GameObject("Board").AddComponent<Board>(); b.transform.SetParent(g.transform); b.game = g; b.player = g.player; b.mat = new Material(g.pageMat); b.slate = new GameObject("Sign").transform; b.slate.SetParent(b.transform); b.slate.SetPositionAndRotation(Spot, Quaternion.LookRotation(Vector3.ProjectOnPlane(Spot - (Smithy.Stand + new Vector3(.2f, 0, 0)), Vector3.up)));
        var back = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(back.GetComponent<Collider>()); back.transform.SetParent(b.slate, false); back.transform.localScale = new(1, .74f, 1); back.transform.localPosition = new(0, 0, .006f); var r = back.GetComponent<MeshRenderer>(); r.sharedMaterial = b.mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        void Beam(string name, Vector3 at, Vector3 size, float turn, Color dye)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(p.GetComponent<Collider>()); p.name = name; p.transform.SetParent(b.slate, false); p.transform.localPosition = at; p.transform.localRotation = Quaternion.Euler(0, 0, turn); var m = p.GetComponent<MeshFilter>().mesh; m.vertices = System.Array.ConvertAll(m.vertices, v => size.x > size.y ? new Vector3(v.y * size.y, v.x * size.x, v.z * size.z) : Vector3.Scale(v, size)); if (size.x > size.y) { p.transform.localRotation *= Quaternion.Euler(0, 0, -90); m.triangles = m.triangles.Reverse().ToArray(); m.normals = System.Array.ConvertAll(m.normals, n => new Vector3(n.y, n.x, n.z)); } m.colors = Enumerable.Repeat(dye, m.vertexCount).ToArray(); m.RecalculateBounds(); var q = p.GetComponent<MeshRenderer>(); q.sharedMaterial = g.timberMat; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        Color oak = new(.42f, .27f, .16f, .85f), dark = new(.30f, .19f, .12f, .55f); foreach (int s in new[] { -1, 1 }) { Beam("Post", new(s * .545f, -.40f, .03f), new(.075f, 1.80f, .075f), 0, oak); Beam("Brace", new(s * .455f, -.455f, .03f), new(.035f, .25f, .035f), s * 45, dark); Beam("Roof", new(s * .335f, .605f, .02f), new(.76f, .030f, .22f), s * -22, dark); } Beam("Top", new(0, .405f, .03f), new(1.02f, .060f, .055f), 0, oak); Beam("Sill", new(0, -.405f, .03f), new(1.02f, .060f, .055f), 0, oak); Beam("King", new(0, .56f, .03f), new(.05f, .25f, .05f), 0, oak);
        b.title = Words.Make(b.slate, new(0, .295f, 0), .050f, Style.Heat, .9f); for (int i = 0; i < Lines; i++) b.texts[i] = Words.Make(b.slate, new(0, Top - i * High, 0), .041f, Style.Plain, Wide); b.slate.gameObject.SetActive(false);
        g.rounds.Began += _ => b.bag.Clear(); g.rounds.Dropped += (what, _) => b.bag[what] = b.bag.GetValueOrDefault(what) + 1; g.rounds.Won += n => b.won = n; return b;
    }
    static string Named(string kind, int n) => $"{n} {kind.ToLower()}{(System.Array.IndexOf(Stuff.CrystalNames, kind) >= 0 ? n > 1 ? " crystals" : " crystal" : System.Array.IndexOf(Stuff.WoodNames, kind) >= 0 ? " wood" : " ore")}";
    static string Say(float now, float was, float least, string more, string less, string same, string shows) => $"{(now - was > least ? more : was - now > least ? less : same)}   <size=80%>{shows}</size>";
    static IEnumerable<(string, Color)> Compare((float keen, float kg, float tough, float span) n, (float keen, float kg, float tough, float span) o)
    {
        Color Mood(float d, float least) => d > least ? Good : d < -least ? Bad : Plain;
        yield return (Say(n.keen, o.keen, .06f, "Sharper", "Blunter", "As sharp", $"{n.keen * 100:F0}, was {o.keen * 100:F0}"), Mood(n.keen - o.keen, .06f)); yield return (Say(n.tough, o.tough, 4, "Tougher", "Weaker", "As tough", $"{n.tough:F0}, was {o.tough:F0}"), Mood(n.tough - o.tough, 4));
        yield return (Say(n.kg, o.kg, .06f, "Heavier", "Lighter", "Same weight", $"{n.kg:F1} kg, was {o.kg:F1}"), Plain); yield return (Say(n.span, o.span, .03f, "Longer", "Shorter", "Same length", $"{n.span * 100:F0} cm, was {o.span * 100:F0}"), Plain);
    }
    public static string Verdict(SwordData was, SwordData now)
    {
        if (now == null) return ""; if (was == null) return $"Your {now.name.ToLower()} is ready."; if (was == now) return $"Your {now.name.ToLower()} is stronger now."; var (a, b) = (was.Worth, now.Worth); var good = new List<string>(); if (b.keen - a.keen > .06f) good.Add("sharper"); if (b.tough - a.tough > 4) good.Add("tougher"); if (b.kg - a.kg > .06f) good.Add("heavier"); else if (a.kg - b.kg > .06f) good.Add("lighter"); if (b.span - a.span > .03f) good.Add("longer"); return good.Count == 0 ? $"Your {now.name.ToLower()} is ready." : $"Your {now.name.ToLower()} is {(good.Count > 1 ? string.Join(", ", good.Take(good.Count - 1)) + " and " + good[^1] : good[0])} than your {was.name.ToLower()}.";
    }

    void Write()
    {
        rows.Clear(); var f = game.forge; bool learns = game.tutor.Holding; var work = f.metal.Any ? f.metal.data : f.made; string next = game.rounds.round > Rounds.Last ? "the endless waves" : game.rounds.round == Rounds.Last ? "the dragon" : "round " + game.rounds.round;
        rows.Add((bag.Count == 0 ? "Forge a better sword, or go and fight" : "You brought back " + string.Join(", ", bag.Select(k => Named(k.Key, k.Value))), Plain, null)); var s = player.sword.Data; if (s != null && s != mine && s.blade != null && work != s) { mine = s; } if (mine != null && work != mine) old = mine.Worth; rows.Add((s == null ? "You hold an old sword" : $"{s.name}: toughness {s.Tough:F0}, {s.Left * 100:F0}% left" + (s.stone ? "" : $", tempered {s.Tempered} of {SwordData.Tempers}"), Plain, null)); var hot = work ?? s; if (hot is { brittle: > .02f }) rows.Add(($"Brittle {hot.brittle * 100:F0}%: heat it and cool it to mend that", Bad, null));
        if (work != null) { rows.Add(("On the forge now", Choice, null)); if (mine != null) foreach (var (text, dye) in Compare(work.Worth, old)) rows.Add((text, dye, null)); else { var w = work.Worth; rows.Add(($"Sharpness {w.keen * 100:F0}", Plain, null)); rows.Add(($"Weight {w.kg:F1} kg", Plain, null)); rows.Add(($"Length {w.span * 100:F0} cm", Plain, null)); } if (!learns) rows.Add(("Stop helping me", Choice, game.tutor.Stop)); if (learns || game.tutor.Aim == Goal.None) { if (!learns) rows[^1] = ("Help me finish it", Choice, () => Pick(f.metal.Any && f.metal.data.rings is { Length: > 0 } || f.made?.rings is { Length: > 0 } ? Goal.Improve : Goal.New)); } return; }
        if (game.tutor.Aim != Goal.None && !learns) { rows.Add(("The glowing marker shows what to do next", Plain, null)); rows.Add(("Stop helping me", Choice, game.tutor.Stop)); return; }
        if (learns) { rows.Add(("The glowing marker shows what to do next", Plain, null)); return; }
        rows.Add(("Forge a new sword", Choice, () => Pick(Goal.New))); if (game.guide.CanImprove) rows.Add(("Make this sword tougher: fire, then water", Choice, () => Pick(Goal.Improve))); if (game.guide.Crystals && s is not { crystal: >= 0 }) rows.Add(("Set a crystal in the blade", Choice, () => Pick(Goal.Crystal))); rows.Add(("Fight " + next, Choice, () => game.smithy.Go()));
    }
    void Pick(Goal g) => game.tutor.Help(g);
    public bool Press(string what) { int i = rows.FindIndex(r => r.text.StartsWith(what)); if (i < 0 || rows[i].act == null) return false; Sounds.Now?.Play("press", slate.position); var act = rows[i].act; act(); Show(); return true; }
    void Show()
    {
        Write(); title.Said = game.tutor.Holding ? "Your forge" : won > 0 ? "After round " + Words.Count(won) : "The forge"; for (int i = 0; i < Lines; i++) { bool on = i < rows.Count; if (texts[i].gameObject.activeSelf != on) texts[i].gameObject.SetActive(on); if (!on) continue; texts[i].Said = rows[i].text; texts[i].Dye = i == over && rows[i].act != null ? Color.white : rows[i].dye; } mat.SetFloat(Lit, over < 0 || over >= rows.Count || rows[over].act == null ? -1 : (Top - over * High + .37f) / .74f);
    }
    static int Line(float y) { int i = Mathf.RoundToInt((Top - y) / High); return i is >= 0 and < Lines && Mathf.Abs(Top - i * High - y) < High * .5f ? i : -1; }

    void Update()
    {
        bool on = game.smithy.Inside && !game.rounds.Fighting && game.rounds.health > 0 && !game.tutor.InTheDark && !player.paused && (!game.tutor.Holding || game.tutor.Aim == Goal.New); if (slate.gameObject.activeSelf != on) { slate.gameObject.SetActive(on); cool = .6f; over = -1; tick = 0; } if (!on) return; cool -= Time.deltaTime;
        int now = Menu.Touch(slate, player, Line, Wide, was, 1.6f, out bool press, out _); if (now != over) { if (now >= 0 && now < rows.Count && rows[now].act != null) Sounds.Now?.Play("hover", slate.position, 1.2f); over = now; Show(); } if (press && now >= 0 && now < rows.Count && rows[now].act != null && cool < 0) { cool = .5f; Press(rows[now].text); } if ((tick -= Time.deltaTime) < 0) { tick = .5f; Show(); }
    }
    void OnDestroy() => Destroy(mat);
}
