using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(115)]
public class Vitals : MonoBehaviour
{
    class Row { public Transform all; public Material glass; public float level = 1, ghost = 1, fade, stir, was = 1, wide; public Words label; public string called; }
    static readonly Vector3 Seat = new(-.24f, -.30f, .72f); const float Size = 1.2f; public const int Teaches = 2; Game game; Row life, mana, medal; Words number; Vector3 way; float beat; bool warned; static readonly int Full = Shader.PropertyToID("_Level"), Low = Shader.PropertyToID("_Low"), Ghost = Shader.PropertyToID("_Ghost"), Fade = Shader.PropertyToID("_Fade"), Stirred = Shader.PropertyToID("_Stir"); float jar; public bool Named => life.label != null && !life.label.Leaving;
    public bool Shown => mana.fade > 0; public float Level => mana.level; public bool LifeShown => life.fade > 0; public float Life => life.level; public Vector3 At => life.all.position; public bool Danger => game.rounds.Fighting && game.rounds.health < Rounds.Full * .35f;

    public static Vitals Make(Game g)
    {
        var v = new GameObject("Vitals").AddComponent<Vitals>(); v.transform.SetParent(g.transform); v.game = g; v.life = v.Bar("Health", 1, .35f, 5, .026f); v.mana = v.Bar("Mana", 0, .28f, 5, -.036f); v.medal = v.Bar("Round", 2, .098f, 1, 0); v.transform.localScale = Vector3.one * Size; g.rounds.Wounded += _ => v.jar = 1; v.medal.glass.renderQueue = 3925; v.number = Words.Make(v.medal.all, new(0, 0, -.002f), .036f, Style.Heat, .12f); var ink = v.number.GetComponent<TMPro.TextMeshPro>().fontMaterial; ink.renderQueue = 3930; ink.SetFloat("_Test", 8); return v;
    }
    Row Bar(string name, float kind, float wide, float shape, float y)
    {
        var r = new Row { all = new GameObject(name).transform, glass = new Material(game.vialMat) }; r.all.SetParent(transform, false); r.all.localPosition = new(0, y, 0); r.glass.SetFloat("_Life", kind); r.glass.renderQueue = 3920;
        var o = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(o.GetComponent<Collider>()); o.name = "Vial"; o.transform.SetParent(r.all, false); o.transform.localScale = new(wide, wide / shape, 1); if (shape > 1) o.transform.localPosition = new(wide * .5f + .044f, 0, .002f); var m = o.GetComponent<MeshRenderer>(); m.sharedMaterial = r.glass; m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.wide = wide; r.called = kind > 1 ? null : name; r.all.gameObject.SetActive(false); return r;
    }
    void LateUpdate()
    {
        float dt = Words.Tick; var p = game.player; var rounds = game.rounds; bool calm = !p.paused; float health = Mathf.Clamp01(rounds.health / Rounds.Full); var aim = p.Aiming; var side = Vector3.Cross(Vector3.up, aim); if (side.sqrMagnitude > .01f) { way = way == Vector3.zero || Vector3.Angle(way, aim) > 60 ? aim : Vector3.Slerp(way, aim, 1 - Mathf.Exp(-dt * 7)).normalized; }
        var turn = Quaternion.LookRotation(way == Vector3.zero ? Vector3.forward : way); jar = Mathf.MoveTowards(jar, 0, dt * 3); transform.SetPositionAndRotation(p.Head + turn * (Seat + new Vector3(Mathf.Sin(Time.unscaledTime * 70), Mathf.Sin(Time.unscaledTime * 53), 0) * (.004f * jar * jar)), turn); bool names = rounds.Fighting && rounds.round <= Teaches; Label(life, names, .034f); Label(mana, names, -.034f); var magic = game.magic;
        Step(life, calm && (rounds.Fighting || health < .995f), health, Danger, dt); Step(mana, calm && (rounds.Fighting || magic.Busy || magic.other.Busy), magic.charge, magic.Low, dt); Step(medal, life.fade > 0 && calm && rounds.Fighting, rounds.Unbeaten, false, dt); string n = rounds.round.ToString(); if (medal.fade > 0 && number.Said != n) number.Said = n; Warn(dt);
    }
    void Step(Row r, bool on, float level, bool low, float dt)
    {
        r.stir = Mathf.MoveTowards(r.stir, low ? .35f + .35f * Mathf.Sin(Time.unscaledTime * 6.6f) : 0, dt * (low ? 6 : .9f)); if (on && Mathf.Abs(level - r.was) > .02f) r.stir = Mathf.Max(r.stir, level < r.was ? 1 : .6f); if (Mathf.Abs(level - r.was) > .02f) r.was = level;
        r.fade = Mathf.MoveTowards(r.fade, on ? 1 : 0, dt * (on ? 4 : 2)); if (r.all.gameObject.activeSelf != r.fade > 0) r.all.gameObject.SetActive(r.fade > 0); if (r.fade <= 0) { r.level = r.ghost = level; return; }
        r.level = level < r.level ? Mathf.MoveTowards(r.level, level, dt * 4) : Mathf.MoveTowards(r.level, level, dt * 1.5f); r.ghost = r.ghost < r.level ? r.level : Mathf.MoveTowards(r.ghost, r.level, dt * .35f); float k = Mathf.SmoothStep(0, 1, r.fade); float swell = 1 + .15f * Mathf.SmoothStep(0, 1, r.stir); r.all.localScale = new Vector3(Mathf.Lerp(.6f, 1, k), k, 1) * swell; r.glass.SetFloat(Stirred, r.stir); r.glass.SetFloat(Full, r.level); r.glass.SetFloat(Ghost, r.ghost); r.glass.SetFloat(Low, low ? 1 : 0); r.glass.SetFloat(Fade, k * Mathf.Lerp(.92f, 1, r.stir * 2));
    }
    void Label(Row r, bool on, float y)
    {
        if (r.label && r.label.Done) { Destroy(r.label.gameObject); r.label = null; } if (!on) { if (r.label) r.label.Leave(); return; } if (r.label || !r.all.gameObject.activeSelf) return;
        r.label = Words.Make(r.all, new(r.wide * .56f + .044f, y, 0), .030f, Style.Prompt, .3f); r.label.Said = r.called; var ink = r.label.GetComponent<TMPro.TextMeshPro>().fontMaterial; ink.renderQueue = 3930; ink.SetFloat("_Test", 8);
    }
    void Warn(float dt)
    {
        if (!Danger) { warned &= game.rounds.Fighting && game.rounds.health < Rounds.Full * .5f; beat = 0; return; }
        if (!warned) { warned = true; Hint.Say("Low health! Back off and block", 2.4f, Style.Crit); }
        float was = beat; beat += dt / .95f; if (was == 0 || (int)beat != (int)was) Sounds.Now?.Play("thump", game.player.Head, .8f, .62f); else if (beat % 1 >= .24f && was % 1 < .24f) Sounds.Now?.Play("thump", game.player.Head, .5f, .55f);
    }
    void OnDestroy() { Destroy(life.glass); Destroy(mana.glass); }
}

[DefaultExecutionOrder(114)]
public class Gauges : MonoBehaviour
{
    class Mark { public Object who; public Vector3 at; public float wide, level = 1, ghost = 1, fade; public Color dye; public bool alive; }
    Vector3 face = Vector3.forward; const float Sees = 14; static readonly Color Red = new(.80f, .07f, .02f); Game game; Mesh mesh; MeshRenderer show; readonly List<Mark> marks = new(); readonly List<Vector3> P = new(); readonly List<Vector2> U = new(); readonly List<Vector4> K = new(); readonly List<Color> C = new(); readonly List<int> T = new(); public int Shown => P.Count / 4;
    public static Gauges Make(Game g)
    {
        var o = new GameObject("Enemy health"); o.transform.SetParent(g.transform, false); var v = o.AddComponent<Gauges>(); v.game = g; v.mesh = new Mesh { name = "Enemy health" }; v.mesh.MarkDynamic(); o.AddComponent<MeshFilter>().sharedMesh = v.mesh; v.show = o.AddComponent<MeshRenderer>(); v.show.sharedMaterial = g.gaugeMat; v.show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; v.show.enabled = false; return v;
    }
    void See(Object who, Vector3 at, float wide, float level, Color dye, float dt)
    {
        Mark m = null; foreach (var o in marks) if (ReferenceEquals(o.who, who)) { m = o; break; } if (m == null) marks.Add(m = new Mark { who = who, level = level, ghost = level }); m.alive = true; m.at = at; m.wide = wide; m.dye = dye; m.level = Mathf.MoveTowards(m.level, level, dt * 5); m.ghost = Mathf.Max(m.level, Mathf.MoveTowards(m.ghost, m.level, dt * .6f));
    }
    void LateUpdate()
    {
        float dt = Time.deltaTime; foreach (var m in marks) m.alive = false; var eye = game.player.Head; var flat = Vector3.ProjectOnPlane(game.player.Aiming, Vector3.up); if (flat.sqrMagnitude > .01f) face = flat.normalized;
        foreach (var e in game.rounds.Alive) if (e && e.Alive && (e.Chest - eye).sqrMagnitude < Sees * Sees) { float big = e.rig.size * e.transform.lossyScale.y; See(e, e.rig.head.position + Vector3.up * (.34f * big), e.Crest > 0 ? .30f : .22f, e.Life, e.Crest > 0 ? Color.Lerp(Elements.All[e.Crest].edge, Elements.All[e.Crest].core, .4f) * 1.1f : Red, dt); }
        if (game.Boss is { Alive: true } d) See(d, d.Heart + Vector3.up * 1.9f, 1.1f, d.health / Dragon.Full, Red, dt);
        P.Clear(); U.Clear(); K.Clear(); C.Clear(); T.Clear(); for (int i = marks.Count - 1; i >= 0; i--)
        {
            var m = marks[i]; if (!m.alive) m.level = Mathf.MoveTowards(m.level, 0, dt * 6); m.fade = Mathf.MoveTowards(m.fade, m.alive ? 1 : 0, dt * (m.alive ? 4 : 2.5f)); if (m.fade <= 0) { marks.RemoveAt(i); continue; }
            var x = Vector3.Cross(Vector3.up, face); float far = Mathf.Max(.35f, (m.at - eye).magnitude / 3.2f), k = Mathf.SmoothStep(0, 1, m.fade); var y = Vector3.up * (m.wide * far / 6 * k); x *= m.wide * far * Mathf.Lerp(.6f, 1, k); int n = P.Count; P.Add(m.at - x - y); P.Add(m.at + x - y); P.Add(m.at + x + y); P.Add(m.at - x + y); U.Add(new(-1, -1)); U.Add(new(1, -1)); U.Add(new(1, 1)); U.Add(new(-1, 1)); for (int j = 0; j < 4; j++) { K.Add(new(m.level, m.ghost, k, 0)); C.Add(m.dye); } T.Add(n); T.Add(n + 2); T.Add(n + 1); T.Add(n); T.Add(n + 3); T.Add(n + 2);
        }
        show.enabled = P.Count > 0; if (P.Count == 0) return; mesh.Clear(); mesh.SetVertices(P); mesh.SetUVs(0, U); mesh.SetUVs(1, K); mesh.SetColors(C); mesh.SetTriangles(T, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
    }
    void OnDestroy() => Destroy(mesh);
}
