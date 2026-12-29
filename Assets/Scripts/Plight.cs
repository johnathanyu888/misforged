using System.Collections.Generic;
using UnityEngine;

public class Plight : MonoBehaviour
{
    static readonly (string bone, float size, float up)[] Places = { ("Head", .34f, .06f), ("Chest", .46f, .05f), ("Chest", .42f, -.12f), ("Hips", .42f, .02f), ("LeftUpperArm", .28f, 0), ("RightUpperArm", .28f, 0), ("LeftLowerArm", .25f, 0), ("RightLowerArm", .25f, 0), ("LeftHand", .20f, 0), ("RightHand", .20f, 0), ("LeftUpperLeg", .32f, -.08f), ("RightUpperLeg", .32f, -.08f), ("LeftLowerLeg", .28f, -.06f), ("RightLowerLeg", .28f, -.06f) };
    public const float Leave = .95f; const float Enter = .38f; static readonly Dictionary<Enemy, Plight> all = new();
    class Spot { public Transform bone; public Vector3 at, lag; public float size, up, seed, tall; }
    class Chunk { public GameObject body; public MeshRenderer look; public Vector3 off, at, v; public Quaternion turn; public Vector3 spin; }
    class Wrap { public int mix; public float on, off, arc, shed; public bool leaving, ringed; public Sheet quads, coil; public Chunk[] chunks; public float Seen => Mathf.SmoothStep(0, 1, on) * (1 - off); }
    Enemy e; readonly List<Spot> spots = new(); readonly List<Wrap> wraps = new(); Transform low, high; Vector3 lowAt, highAt, foot;
    public float Seen { get { float most = 0; foreach (var w in wraps) most = Mathf.Max(most, w.Seen); return most; } } public int Mix => wraps.Count > 0 ? wraps[^1].mix : 0;
    public static Plight Of(Enemy e) => e is not null && all.TryGetValue(e, out var p) && p ? p : null;

    public static void On(Enemy e)
    {
        if (Of(e) || !e.coat || !e.coat.skin) return; var p = new GameObject("Plight").AddComponent<Plight>(); p.transform.SetParent(Game.Now.transform); p.e = e; all[e] = p; int n = 0; p.foot = e.Spot;
        foreach (var (name, size, up) in Places) foreach (var b in e.coat.skin.bones) if (b && b.name.EndsWith(name)) { p.spots.Add(new() { bone = b, at = b.position, size = size, up = up, seed = n++ * .73f }); if (name == "Hips") p.low = b; if (name == "Head") p.high = b; break; }
    }
    void OnDestroy() { if (e is not null) all.Remove(e); foreach (var w in wraps) Free(w); }
    static void Free(Wrap w) { w.quads.Free(); w.coil.Free(); if (w.chunks != null) foreach (var c in w.chunks) if (c.body) Destroy(c.body); }

    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; bool here = e; int now = here ? e.Shown : 0; if (here) foot = e.Spot; if (low) lowAt = low.position; if (high) highAt = high.position;
        foreach (var s in spots) { if (s.bone) { var to = s.bone.position; var v = Vector3.ClampMagnitude((to - s.at) / dt, 5); s.at = to; s.lag = Vector3.Lerp(s.lag, v, 1 - Mathf.Exp(-dt * 9)); } else s.lag *= Mathf.Exp(-dt * 6); s.tall = Mathf.Clamp01((s.at.y - foot.y) / 1.7f); }
        var one = wraps.Find(w => !w.leaving); if (one != null && one.mix != now) { Part(one); one = null; } if (now != 0 && one == null) { one = new Wrap { mix = now, quads = new Sheet("Plight", Game.Now.transform, Game.Now.surgeMat), coil = new Sheet("Coil", Game.Now.transform) }; wraps.Add(one); if (wraps.Count > 3 && wraps[0].leaving) wraps[0].off = 1; }
        var eye = Camera.main.transform.position; for (int i = wraps.Count - 1; i >= 0; i--) { var w = wraps[i]; if (w.leaving) w.off += dt / Leave; else w.on = Mathf.MoveTowards(w.on, 1, dt / Enter); if (w.off >= 1) { Free(w); wraps.RemoveAt(i); continue; } w.ringed |= here && e.Ailing == w.mix; Dress(w, eye, dt); }
        if (!here && wraps.Count == 0) Destroy(gameObject);
    }
    void Part(Wrap w)
    {
        w.leaving = true; Effects.Now?.Break(w.mix, Vector3.Lerp(lowAt, highAt, .5f), Vector3.up * .5f, 12, 1.0f, .20f); if (w.chunks == null) return; var mid = Vector3.Lerp(lowAt, highAt, .4f);
        foreach (var c in w.chunks) { c.v = Vector3.ProjectOnPlane(c.at - mid, Vector3.up).normalized * Random.Range(.4f, 1.0f) + Vector3.up * Random.Range(.2f, .9f); c.spin = Random.insideUnitSphere * 260; }
    }

    void Dress(Wrap w, Vector3 eye, float dt)
    {
        int mix = w.mix; bool fire = mix is 1 or 9 or 11 or 15, cloud = mix is 5 or 10 or 7, chunky = mix is 6 or 14 or 8 or 13; float seen = w.Seen; w.quads.Clear(); w.coil.Clear(); if (fire || cloud) Burn(w, eye, fire); if (chunky) Stick(w, dt); if (mix is 2 or 4 or 12 or 10) Coil(w, eye);
        if (w.ringed) Effects.Now?.Glyph(mix, foot + Vector3.up * .03f, Vector3.up, seen, .55f);
        if (!w.leaving && Elements.All[mix].jumps > 0 && (w.arc -= dt) < 0 && spots.Count > 3) { w.arc = Random.Range(.05f, .16f); var a = spots[Random.Range(0, spots.Count)]; var b = spots[Random.Range(0, spots.Count)]; if (a != b) { var out_ = (eye - a.at).normalized * .12f; Effects.Now?.Bolt(a.at + out_ + Random.insideUnitSphere * .06f, b.at + out_ + Random.insideUnitSphere * .06f, Elements.All[mix].edge, false); } }
        for (w.shed += dt * (fire ? 26 : 16) * (w.leaving ? 1.8f * (1 - w.off) : w.on); w.shed > 1 && spots.Count > 0; w.shed--) { var s = spots[Random.Range(0, spots.Count)]; Effects.Now?.Wisp(mix, s.at + Random.insideUnitSphere * s.size * .35f, mix is 4 or 6 or 8 or 13 or 14 ? Vector3.down * .3f : Vector3.up * Random.Range(.4f, 1.2f), .14f); }
        w.quads.Draw(mix, default, Spell.Hard(mix)); w.coil.Draw(mix, new(2.2f, 1.2f, 0, mix == 12 ? 1 : -1), mix != 12);
    }
    static float Ease(float k) => Mathf.SmoothStep(0, 1, k);

    void Burn(Wrap w, Vector3 eye, bool fire)
    {
        var order = new List<Spot>(spots); order.Sort((a, b) => (b.at - eye).sqrMagnitude.CompareTo((a.at - eye).sqrMagnitude)); for (int layer = 0; layer < 2; layer++) foreach (var s in order)
        {
            if (!fire && layer == 1 && s.size < .3f) continue; float go = w.leaving ? Ease(w.off * 1.7f - s.tall * .7f) : 0; if (go >= 1) continue; var look = (eye - s.at).normalized; float beat = .86f + .20f * Mathf.Sin(Time.time * (7 + s.seed) + s.seed * 9 + layer * 2), size = s.size * beat * w.on * (fire ? layer == 0 ? 1.55f : 1.05f : 1.9f) * (fire ? 1 - .75f * go : 1 + .55f * go); var heart = s.at + Vector3.up * (s.up + size * (fire ? .16f : .05f) + go * (fire ? .16f : .40f)) + look * (layer == 0 ? -.10f : .13f); var rise = (Vector3.up * 2.2f - s.lag * .8f).normalized; rise = Vector3.ProjectOnPlane(rise, look).normalized; var right = Vector3.Cross(rise, look).normalized * (size * -(fire ? .34f : .52f)); int at = w.quads.Count; var tone = new Color(0, (fire ? 1 : .60f) * (1 - go), 0, Mathf.Max(Mathf.Clamp01(1 - w.on) * .7f, go * .8f));
            void Corner(float u, float v) { var p = heart + right * u + rise * (size * (v - .42f)); w.quads.Add(p, new(u, v, s.seed + layer * .47f, Vector3.Dot(p, right.normalized)), tone); } Corner(-1, 0); Corner(-1, 1); Corner(1, 0); Corner(1, 1); w.quads.Weave(at, 2, 2);
        }
    }

    void Stick(Wrap w, float dt)
    {
        if (w.chunks == null) { w.chunks = new Chunk[spots.Count]; for (int i = 0; i < spots.Count; i++) { var g = new GameObject("Stuck"); g.transform.SetParent(transform); g.AddComponent<MeshFilter>().sharedMesh = Spell.Rocky(w.mix) ? Spell.Rocks() : Spell.Crystals(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Game.Now.spellMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var s = spots[i]; var base_ = s.bone ? Quaternion.Inverse(s.bone.rotation) : Quaternion.identity; w.chunks[i] = new() { body = g, look = r, off = base_ * (new Vector3(Mathf.Sin(i * 2.4f), .3f * Mathf.Sin(i * 1.7f), Mathf.Cos(i * 2.4f)) * s.size * .16f), turn = base_ * Quaternion.Euler(i * 47, i * 83, i * 29) }; } }
        for (int i = 0; i < w.chunks.Length; i++)
        {
            var c = w.chunks[i]; var s = spots[i]; float go = 0; if (!w.leaving) { if (s.bone) { c.at = s.bone.position + s.bone.rotation * c.off; c.body.transform.rotation = s.bone.rotation * c.turn; } }
            else { go = Mathf.Clamp01(w.off * 1.25f - .25f * Mathf.Repeat(s.seed * 1.9f, 1)); c.v += Vector3.down * (5.5f * dt); c.at += c.v * dt; float floor = foot.y + s.size * .16f; if (c.at.y < floor) { c.at.y = floor; c.v = new(c.v.x * .5f, Mathf.Abs(c.v.y) * .25f, c.v.z * .5f); c.spin *= .5f; } c.body.transform.rotation = Quaternion.Euler(c.spin * dt) * c.body.transform.rotation; }
            c.body.transform.position = c.at; c.body.transform.localScale = Vector3.one * Mathf.Max(.0001f, s.size * (Spell.Rocky(w.mix) ? 1.15f : 1.05f) * Ease(w.on) * (1 - Ease(go))); Spell.Cover(c.look, w.mix, go * .6f, .3f, Vector3.up, -1);
        }
    }

    void Coil(Wrap w, Vector3 eye)
    {
        if (spots.Count == 0) return; int mix = w.mix; float t = Time.time, go = w.leaving ? Ease(w.off) : 0, head = highAt.y + (mix == 12 ? -.25f : .15f) + (mix == 12 ? 0 : .35f * go), foot0 = mix == 10 ? lowAt.y + .25f : Mathf.Max(foot.y + .05f, lowAt.y - .80f), from0 = mix == 12 ? foot0 : Mathf.Lerp(foot0, head - .1f, go), to0 = mix == 12 ? Mathf.Lerp(head, foot0 + .05f, go) : head; int strands = mix == 12 ? 4 : 3; const int Long = 30; for (int k = 0; k < strands; k++)
        {
            Vector3 At(int i) { float u = i / (Long - 1f), y = Mathf.Lerp(from0, Mathf.Lerp(from0, to0, w.on), u), turn = u * (mix == 12 ? 9 : 7) + k * Mathf.PI * 2 / strands + (mix == 12 ? 0 : t * (mix == 2 ? 6 : 3.2f)), r = (mix == 12 ? .19f : .30f + .05f * Mathf.Sin(u * 7 + t * 4 + k)) * (.85f + .25f * Mathf.Sin(u * Mathf.PI)) * (1 + (mix == 12 ? .4f : .9f) * go); var c = Vector3.Lerp(lowAt, highAt, Mathf.InverseLerp(lowAt.y, highAt.y, y)); return new Vector3(c.x + Mathf.Cos(turn) * r, y, c.z + Mathf.Sin(turn) * r * .85f); }
            for (int half = -1; half <= 1; half += 2) { int from = w.coil.Count; float run = 0; var last = At(0); for (int i = 0; i < Long; i++) { var p = At(i); run += (p - last).magnitude; last = p; float u = i / (Long - 1f), ends = Ease(u * 5) * Ease((1 - u) * 5); var along = (At(Mathf.Min(i + 1, Long - 1)) - At(Mathf.Max(i - 1, 0))).normalized; var over = Vector3.Cross(along, (eye - p).normalized).normalized; float thick = (mix == 12 ? .024f : mix == 4 ? .034f : .040f) * (.35f + .65f * ends) * (1 - .5f * go); for (int j = 0; j < 4; j++) { float v = j / 3f; w.coil.Add(p + over * (half * thick * v), new(run * 5, v, 1.8f, 2.2f + k), new(.25f * (1 - v), ends * w.on * (1 - go) * (mix == 12 ? 1 : .80f), .72f, 1)); } } w.coil.Weave(from, Long, 4); }
        }
    }
}
