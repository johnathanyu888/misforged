using System.Collections.Generic;
using UnityEngine;

public class Plight : MonoBehaviour
{
    static readonly (string bone, float size, float up)[] Places = { ("Head", .34f, .06f), ("Chest", .46f, .05f), ("Chest", .42f, -.12f), ("Hips", .42f, .02f), ("LeftUpperArm", .28f, 0), ("RightUpperArm", .28f, 0), ("LeftLowerArm", .25f, 0), ("RightLowerArm", .25f, 0), ("LeftHand", .20f, 0), ("RightHand", .20f, 0), ("LeftUpperLeg", .32f, -.08f), ("RightUpperLeg", .32f, -.08f), ("LeftLowerLeg", .28f, -.06f), ("RightLowerLeg", .28f, -.06f) };
    class Spot { public Transform bone; public Vector3 at, lag; public float size, up, seed; public GameObject chunk; public int made; }
    Enemy e; readonly List<Spot> spots = new(); Sheet quads, coil; int mix; float on, dead, arc, shed; Transform low, high;

    public static void On(Enemy e)
    {
        if (e.GetComponent<Plight>() || !e.coat || !e.coat.skin) return; var p = e.gameObject.AddComponent<Plight>(); p.e = e; p.quads = new Sheet("Plight", Game.Now.transform, Game.Now.surgeMat); p.coil = new Sheet("Coil", Game.Now.transform); int n = 0;
        foreach (var (name, size, up) in Places) foreach (var b in e.coat.skin.bones) if (b && b.name.EndsWith(name)) { p.spots.Add(new() { bone = b, at = b.position, size = size, up = up, seed = n++ * .73f }); if (name == "Hips") p.low = b; if (name == "Head") p.high = b; break; }
    }
    void OnDestroy() { quads?.Free(); coil?.Free(); foreach (var s in spots) if (s.chunk) Destroy(s.chunk); }

    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0 || !e) return; int now = e.Shown; if (!e.Alive) { dead += dt; if (dead > 2.4f) now = 0; else if (mix != 0) now = mix; } if (now != 0 && now != mix) { mix = now; on = Mathf.Min(on, .25f); foreach (var s in spots) if (s.chunk) { Destroy(s.chunk); s.chunk = null; } }
        on = Mathf.MoveTowards(on, now != 0 ? 1 : 0, dt * 2.6f); quads.Clear(); coil.Clear(); if (on <= 0 || mix == 0) { quads.Draw(1, default); coil.Draw(1, default); foreach (var s in spots) if (s.chunk) { Destroy(s.chunk); s.chunk = null; } mix = 0; return; }
        spots.RemoveAll(s => !s.bone); var eye = Camera.main.transform.position; foreach (var s in spots) { var to = s.bone.position; var v = Vector3.ClampMagnitude((to - s.at) / dt, 5); s.at = to; s.lag = Vector3.Lerp(s.lag, v, 1 - Mathf.Exp(-dt * 9)); }
        bool fire = mix is 1 or 9 or 11 or 15, cloud = mix is 5 or 10 or 7, chunky = mix is 6 or 14 or 8 or 13; if (fire || cloud) Burn(eye, fire); if (chunky) Stick(); if (mix is 2 or 4 or 12 or 10) Coil(eye); if (Elements.All[mix].jumps > 0 && (arc -= dt) < 0 && spots.Count > 3) { arc = Random.Range(.05f, .16f); var a = spots[Random.Range(0, spots.Count)]; var b = spots[Random.Range(0, spots.Count)]; if (a != b) { var out_ = (eye - a.at).normalized * .12f; Effects.Now?.Bolt(a.at + out_ + Random.insideUnitSphere * .06f, b.at + out_ + Random.insideUnitSphere * .06f, Elements.All[mix].edge, false); } }
        for (shed += dt * (fire ? 26 : 16) * on; shed > 1 && spots.Count > 0; shed--) { var s = spots[Random.Range(0, spots.Count)]; Effects.Now?.Wisp(mix, s.at + Random.insideUnitSphere * s.size * .35f, mix is 4 or 6 or 8 or 13 or 14 ? Vector3.down * .3f : Vector3.up * Random.Range(.4f, 1.2f), .14f); }
        quads.Draw(mix, default, Spell.Hard(mix)); coil.Draw(mix, new(2.2f, 1.2f, 0, mix == 12 ? 1 : -1), mix != 12);
    }

    void Burn(Vector3 eye, bool fire)
    {
        var order = new List<Spot>(spots); order.Sort((a, b) => (b.at - eye).sqrMagnitude.CompareTo((a.at - eye).sqrMagnitude)); for (int layer = 0; layer < 2; layer++) foreach (var s in order)
        {
            if (!fire && layer == 1 && s.size < .3f) continue; var look = (eye - s.at).normalized; float beat = .86f + .20f * Mathf.Sin(Time.time * (7 + s.seed) + s.seed * 9 + layer * 2), size = s.size * beat * on * (fire ? layer == 0 ? 1.55f : 1.05f : 1.9f); var heart = s.at + Vector3.up * (s.up + size * (fire ? .16f : .05f)) + look * (layer == 0 ? -.10f : .13f); var rise = (Vector3.up * 2.2f - s.lag * .8f).normalized; rise = Vector3.ProjectOnPlane(rise, look).normalized; var right = Vector3.Cross(rise, look).normalized * (size * -(fire ? .34f : .52f)); int at = quads.Count; var tone = new Color(0, fire ? 1 : .60f, 0, Mathf.Clamp01(1 - on) * .7f);
            void Corner(float u, float v) { var p = heart + right * u + rise * (size * (v - .42f)); quads.Add(p, new(u, v, s.seed + layer * .47f, Vector3.Dot(p, right.normalized)), tone); } Corner(-1, 0); Corner(-1, 1); Corner(1, 0); Corner(1, 1); quads.Weave(at, 2, 2);
        }
    }

    void Stick()
    {
        for (int i = 0; i < spots.Count; i++) { var s = spots[i]; if (!s.chunk) { s.chunk = new GameObject("Stuck"); s.chunk.AddComponent<MeshFilter>().sharedMesh = Spell.Rocky(mix) ? Spell.Rocks() : Spell.Crystals(); var r = s.chunk.AddComponent<MeshRenderer>(); r.sharedMaterial = Game.Now.spellMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; s.chunk.transform.SetParent(s.bone, true); s.chunk.transform.SetPositionAndRotation(s.at + new Vector3(Mathf.Sin(i * 2.4f), .3f * Mathf.Sin(i * 1.7f), Mathf.Cos(i * 2.4f)) * s.size * .16f, Quaternion.Euler(i * 47, i * 83, i * 29)); } var up = s.bone.lossyScale; float wide = s.size * (Spell.Rocky(mix) ? 1.15f : 1.05f) * Mathf.SmoothStep(0, 1, on); s.chunk.transform.localScale = new(wide / Mathf.Max(.01f, up.x), wide / Mathf.Max(.01f, up.y), wide / Mathf.Max(.01f, up.z)); Spell.Cover(s.chunk.GetComponent<MeshRenderer>(), mix, 0, .3f, Vector3.up, -1); }
    }

    void Coil(Vector3 eye)
    {
        if (!low || !high) return; float t = Time.time, head = high.position.y + (mix == 12 ? -.25f : .15f), foot = mix == 10 ? low.position.y + .25f : Mathf.Max(.05f, low.position.y - .80f); int strands = mix == 12 ? 4 : 3; const int Long = 30; for (int k = 0; k < strands; k++)
        {
            Vector3 At(int i) { float u = i / (Long - 1f), y = Mathf.Lerp(foot, Mathf.Lerp(foot, head, on), u), turn = u * (mix == 12 ? 9 : 7) + k * Mathf.PI * 2 / strands + (mix == 12 ? 0 : t * (mix == 2 ? 6 : 3.2f)), r = (mix == 12 ? .19f : .30f + .05f * Mathf.Sin(u * 7 + t * 4 + k)) * (.85f + .25f * Mathf.Sin(u * Mathf.PI)); var c = Vector3.Lerp(low.position, high.position, Mathf.InverseLerp(low.position.y, high.position.y, y)); return new Vector3(c.x + Mathf.Cos(turn) * r, y, c.z + Mathf.Sin(turn) * r * .85f); }
            for (int half = -1; half <= 1; half += 2) { int from = coil.Count; float run = 0; var last = At(0); for (int i = 0; i < Long; i++) { var p = At(i); run += (p - last).magnitude; last = p; float u = i / (Long - 1f), ends = Mathf.SmoothStep(0, 1, u * 5) * Mathf.SmoothStep(0, 1, (1 - u) * 5); var along = (At(Mathf.Min(i + 1, Long - 1)) - At(Mathf.Max(i - 1, 0))).normalized; var over = Vector3.Cross(along, (eye - p).normalized).normalized; float thick = (mix == 12 ? .024f : mix == 4 ? .034f : .040f) * (.35f + .65f * ends); for (int j = 0; j < 4; j++) { float v = j / 3f; coil.Add(p + over * (half * thick * v), new(run * 5, v, 1.8f, 2.2f + k), new(.25f * (1 - v), ends * on * (mix == 12 ? 1 : .80f), .72f, 1)); } } coil.Weave(from, Long, 4); }
        }
    }
}
