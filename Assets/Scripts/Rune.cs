using System.Collections.Generic;
using UnityEngine;

public class Rune : MonoBehaviour
{
    public const int Most = 240; const float Step = .006f; static readonly Vector2 Lift = new(9, 9);
    public static readonly (string name, Color c)[] Glows = { ("gold", new(1, .42f, .12f)), ("violet", new(.62f, .30f, 1)), ("ice", new(.35f, .85f, 1)), ("green", new(.35f, 1, .45f)), ("red", new(1, .18f, .12f)), ("white", new(1, .95f, .85f)) };
    Sword sword; Player player; SwordData shown; int drawn = -1; readonly List<LineRenderer> lines = new(); Material mat; float idle = 9; Vector2 at; public bool On { get; private set; } public Vector2 At => at;

    public static Rune Make(Player p) { var r = new GameObject("Rune").AddComponent<Rune>(); r.player = p; r.sword = p.sword; r.transform.SetParent(p.sword.transform, false); r.mat = Game.Now.hot; return r; }
    public bool Able => sword.Held && sword.Data != null && Game.Now.smithy.Inside && !Game.Now.rounds.Fighting;
    public void Toggle() { if (On) { Finish(); return; } if (!Able) { Hint.Say(sword.Data == null ? "Forge your own sword first." : "Draw your rune in the smithy, sword in hand."); return; } On = true; at = new(0, .3f); Hint.Say($"Hold the left button and draw on the blade. {Binds.Name(Act.Rune)} when done, {Binds.Name(Act.Cancel)} to wipe it.", 6); }
    void Finish() { if (!On && idle > 1) return; On = false; End(); Save.Write(); }
    public void Wipe() { if (sword.Data == null) return; sword.Data.rune = null; Save.Write(); }
    void End() { var d = sword.Data; if (d?.rune is { Length: > 0 } r && r[^1] != Lift) Put(d, Lift); }
    static void Put(SwordData d, Vector2 p) { var n = d.rune == null ? new Vector2[1] : new Vector2[d.rune.Length + 1]; d.rune?.CopyTo(n, 0); n[^1] = p; d.rune = n; }
    public void Add(Vector2 p)
    {
        var d = sword.Data; if (d == null) return; var r = d.rune; bool first = r == null || r.Length == 0 || r[^1] == Lift; if (r != null && r.Length >= Most || !first && (r[^1] - p).magnitude < Step) return; if (!first && (r[^1] - p).magnitude > .12f) Put(d, Lift); d.glow = Glows[Save.Now.settings.glow % Glows.Length].c; Put(d, p); idle = 0; Effects.Now?.Spark(World(p), Random.insideUnitSphere * .25f, d.glow * 3, .3f, .003f);
    }
    public Vector3 World(Vector2 p) => sword.transform.TransformPoint(p.x, p.y, 0);
    public bool Reach(Vector3 w, float near, out Vector2 p) { var q = sword.transform.InverseTransformPoint(w); p = new(q.x, q.y); return Mathf.Abs(q.z) < near && q.y > sword.hilt.y + .02f && q.y < sword.tip.y && Mathf.Abs(q.x) < sword.Wide + .01f; }
    public void Aim(Ray ray, bool down) { var n = sword.transform.forward; if (new Plane(n, sword.transform.position).Raycast(ray, out float d)) { var q = sword.transform.InverseTransformPoint(ray.GetPoint(d)); Move(new(q.x, q.y), down); } }
    public void Move(Vector2 p, bool down) { at = new(Mathf.Clamp(p.x, -sword.Wide, sword.Wide), Mathf.Clamp(p.y, sword.hilt.y + .02f, sword.tip.y)); if (down) Add(at); else End(); }

    void Update()
    {
        idle += Time.deltaTime; if (On && !Able) Finish(); var h = player.Off; if (h.tracked && Able && !h.held) { bool points = h.curl[1] < .35f && h.curl[2] > .5f && h.curl[3] > .5f; if (points && Reach(h.Finger, .035f, out var p)) Add(p); else if (idle is > .15f and < 1) { End(); Save.Write(); idle = 9; } }
        var d = sword.Data; int n = d?.rune?.Length ?? 0; if (d != shown || n != drawn) { shown = d; drawn = n; Draw(d); } if (d == null || n == 0) return; float beat = .8f + .2f * Mathf.Sin(Time.time * 2.2f) + 1.2f * Mathf.Clamp01(1 - idle * 2); var c = d.glow * beat; foreach (var l in lines) l.startColor = l.endColor = c;
    }
    void Draw(SwordData d)
    {
        foreach (var l in lines) Destroy(l.gameObject); lines.Clear(); if (d?.rune == null) return; var part = new List<Vector2>(); foreach (var p in d.rune) if (p == Lift) Line(); else part.Add(p); Line();
        void Line()
        {
            if (part.Count == 0) return; if (part.Count == 1) part.Add(part[0] + Vector2.up * .004f); foreach (int s in new[] { -1, 1 }) { var l = new GameObject("Line").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.useWorldSpace = false; l.sharedMaterial = mat; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.alignment = LineAlignment.TransformZ; l.widthMultiplier = .0068f; l.numCornerVertices = l.numCapVertices = 2; l.positionCount = part.Count; for (int i = 0; i < part.Count; i++) l.SetPosition(i, new(part[i].x, part[i].y, s * (sword.Half + .002f))); lines.Add(l); } part.Clear();
        }
    }
}
