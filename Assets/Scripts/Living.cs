using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(110)]
public class Living : MonoBehaviour
{
    public int mix; public float gone; public bool held, trails;
    struct Past { public Vector3 at; public float when, hot; }
    readonly List<Past> past = new(); Sheet sheet; Renderer show, mantle; Vector3 was, stood, off, slip, pull, mid; float R, seed; bool begun; static MaterialPropertyBlock block; static readonly int Lag = Shader.PropertyToID("_Lag"), Pull = Shader.PropertyToID("_Pull"); const float Life = .50f;

    void Awake() { show = GetComponent<Renderer>(); seed = Mathf.Abs(GetInstanceID() % 97) * 1.37f; }
    void OnDisable() { begun = false; past.Clear(); off = slip = pull = Vector3.zero; if (sheet == null) return; sheet.Clear(); sheet.Draw(1, default); }
    void OnDestroy() => sheet?.Free();
    static float Hash(float n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 11.7f) * 43758.547f, 1);
    static float Smooth(float k) => Mathf.SmoothStep(0, 1, k);

    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0 || mix <= 0 || !Game.Now || !Camera.main) return; if (sheet == null) sheet = new Sheet("Living", Game.Now.transform); if (!mantle && transform.childCount > 0) mantle = transform.GetChild(0).GetComponent<Renderer>();
        var at = transform.position; var stand = Game.Now.player ? Game.Now.player.transform.position : Vector3.zero; if (!begun) { was = at; stood = stand; begun = true; } var carry = stand - stood; var move = at - was - carry; stood = stand; was = at; if (move.magnitude > .30f || carry.magnitude > .5f) { past.Clear(); off = slip = Vector3.zero; move = Vector3.zero; }
        for (int i = 0; i < past.Count; i++) { var p = past[i]; p.at += carry; past[i] = p; }
        off -= held ? move : Vector3.zero; for (int i = 0; i < 2; i++) { slip += (off * -240 - slip * 15) * (Mathf.Min(dt, .03f) / 2); off += slip * (Mathf.Min(dt, .03f) / 2); } if (!held) { off *= Mathf.Exp(-dt * 14); slip *= Mathf.Exp(-dt * 14); } if (off.magnitude > .055f) { off = off.normalized * .055f; slip = Vector3.ProjectOnPlane(slip, off); }
        var speed = move / dt + (held ? slip : Vector3.zero); pull = Vector3.Lerp(pull, Vector3.ClampMagnitude(speed, 3), 1 - Mathf.Exp(-dt * 14)); mid = at + off; R = transform.lossyScale.x * .5f;
        block ??= new(); show.GetPropertyBlock(block); block.SetVector(Lag, off); block.SetVector(Pull, pull); show.SetPropertyBlock(block); if (mantle) mantle.transform.position = mid;
        past.RemoveAll(p => Time.time - p.when > Life); if (held || trails) past.Add(new() { at = mid, when = Time.time, hot = Mathf.InverseLerp(.22f, 1.1f, move.magnitude / dt) });
        sheet.Clear(); if (R > .004f && gone < .95f) { Trail(); Parts(Camera.main.transform.position); } sheet.Draw(mix, new(2.6f, 1.0f, 0, mix == 12 ? 1 : -1), true);
    }

    Vector3 Warp(Vector3 v) { float s = pull.magnitude; if (s < .02f) return mid + v; var d = pull / s; float k = Mathf.Clamp01(s / 2.4f); return mid + v * (1 - .18f * k) + d * (Vector3.Dot(v, d) * .75f * k) - d * (v.magnitude * .55f * k); }

    static readonly Vector3[] line = new Vector3[24], bent = new Vector3[24];
    void Band(int many, float wide, float power, float front, float heat, float behind = .5f, bool tapers = true)
    {
        var eye = Camera.main.transform.position; var face = (eye - mid).normalized; float fade = power * (1 - gone); if (fade < .02f) return; for (int k = 0; k < many; k++) bent[k] = Warp(line[k]);
        for (int side = -1; side <= 1; side += 2)
        {
            int from = sheet.Count; float far = seed, k0 = seed + from * .37f; var last = bent[0]; for (int k = 0; k < many; k++)
            {
                float u = k / (many - 1f); var raw = line[k]; var p = bent[k]; far += (p - last).magnitude / Mathf.Max(R, .01f) * .7f; last = p; var way = bent[Mathf.Min(k + 1, many - 1)] - bent[Mathf.Max(k - 1, 0)]; var over = Vector3.Cross(way, eye - p).normalized; float thick = wide * (tapers ? Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * .96f + .02f))), .65f) : 1 - .75f * u), depth = Mathf.Lerp(behind, 1, Mathf.InverseLerp(-.6f, .4f, Vector3.Dot(raw, face) / R)), ends = tapers ? Smooth(u * 5) * Smooth((1 - u) * 5) : Smooth(u * 6) * Smooth((1 - u) * 4);
                for (int j = 0; j < 3; j++) { float v = j / 2f; sheet.Add(p + over * (side * thick * v), new(far, v, 1.5f, k0), new(front, fade * depth * ends, heat, 1)); }
            }
            sheet.Weave(from, many, 3);
        }
    }

    void Trail()
    {
        int n = past.Count; if (n < 4) return; var eye = Camera.main.transform.position; float now = Time.time, far = 0; bool spark = Elements.All[mix].kind.w > .4f; float lifts = mix is 4 ? -.07f : Elements.All[mix].kind.x > .1f ? .12f : .02f; Vector3 At(int i) { var p = past[i]; float old = (now - p.when) / Life; var q = p.at + Vector3.up * (lifts * old * old); if (spark && old > .03f) q += new Vector3(Hash(i % 7 + Mathf.Floor(now * 20)) - .5f, Hash(i % 5 + 3 + Mathf.Floor(now * 20)) - .5f, Hash(i % 9 + 6) - .5f) * (R * 1.1f * Mathf.Min(old * 4, 1)); return q; }
        int strands = mix == 12 ? 4 : 1; for (int k = 0; k < strands; k++) for (int side = -1; side <= 1; side += 2)
        {
            int from = sheet.Count; var last = At(n - 1); far = 0; for (int i = n - 1; i >= 0; i--) { var p = past[i]; float old = Mathf.Clamp01((now - p.when) / Life); var q = At(i); far += (q - last).magnitude; last = q; var way = At(Mathf.Min(i + 2, n - 1)) - At(Mathf.Max(i - 2, 0)); if (way.sqrMagnitude < 1e-8f) way = Vector3.up * 1e-3f; var over = Vector3.Cross(way, eye - q).normalized; float wide = R * (spark ? .22f : strands > 1 ? .10f : .80f) * Mathf.Pow(1 - old, .8f); if (strands > 1) { float w = far * 38 + k * 1.6f; q += (over * Mathf.Sin(w) + (eye - q).normalized * Mathf.Cos(w)) * (R * .55f * (1 - .6f * old)); } for (int j = 0; j < 4; j++) { float v = j / 3f; sheet.Add(q + over * (side * wide * v), new(far * 13, v, 1.6f, seed), new(spark ? .9f * (1 - old) : .45f * Mathf.Pow(1 - old, 4), p.hot * (1 - old) * (1 - gone), .95f - .30f * old, 1)); } } sheet.Weave(from, n, 4);
        }
    }

    void Parts(Vector3 eye)
    {
        float t = Time.time + seed; var kind = Elements.All[mix].kind; bool rocky = Spell.Rocky(mix);
        if (kind.x > .1f)
        {
            int many = rocky ? 5 : 7; for (int i = 0; i < many; i++) { float h = Hash(i + 1.3f), c = Mathf.Repeat(t * (.85f + .35f * h) + i * .381f, 1), a = i * 2.4f + t * 1.5f + Mathf.Floor(t * (.85f + .35f * h) + i * .381f) * 1.9f, tall = 1.15f + .6f * h; { Vector3 Path(float u) { float r = (rocky ? .78f : .70f) * Mathf.Sin(Mathf.PI * (.30f + .62f * u)) * (1 - .35f * c), b = a + u * 1.7f; return new Vector3(Mathf.Cos(b) * r, -.62f + c * .75f + u * tall, Mathf.Sin(b) * r) * R; } for (int q_ = 0; q_ < 12; q_++) line[q_] = Path(q_ / (12 - 1f)); Band(12, R * (.26f + .12f * h) * (1 - .4f * c), Mathf.Sin(Mathf.PI * Mathf.Pow(c, .7f)) * .95f, .10f, .82f - .15f * c, .55f, false); } }
        }
        if (mix is 2 or 10 or 7 or 5)
        {
            int many = mix == 5 ? 4 : 6; for (int i = 0; i < many; i++) { float h = Hash(i + 4.1f), spin = (2.6f + 2.2f * h) * (i % 3 == 2 ? -1 : 1), r = .52f + .56f * Hash(i + 9.7f), puls = 1 + .10f * Mathf.Sin(t * 2.3f + i * 2); var tilt = Quaternion.Euler(28 * Mathf.Sin(t * .7f + i * 1.7f) + i * 47, i * 71 + t * 21, 0); { Vector3 Path(float u) { float b = t * spin + i * 1.9f + u * 3.7f * Mathf.Sign(spin) * -1; return tilt * new Vector3(Mathf.Cos(b), .22f * Mathf.Sin(b * 2 + i), Mathf.Sin(b)) * (R * r * puls * (1 - .22f * u)); } for (int q_ = 0; q_ < 20; q_++) line[q_] = Path(q_ / (20 - 1f)); Band(20, R * (.23f + .17f * h), .95f, .06f, .8f, .35f); } if (i < 4) { float thin = r + .16f; { Vector3 Path(float u) { float b = t * spin * 1.25f + i * 2.6f + u * 2.3f * -Mathf.Sign(spin); return tilt * new Vector3(Mathf.Cos(b), .3f * Mathf.Sin(b + i), Mathf.Sin(b)) * (R * thin); } for (int q_ = 0; q_ < 16; q_++) line[q_] = Path(q_ / (16 - 1f)); Band(16, R * .028f, .8f, .55f, .8f, .25f); } } }
        }
        if (mix == 4)
        {
            for (int i = 0; i < 3; i++) { float h = Hash(i + 2.2f), r = 1.18f + .20f * i; var tilt = Quaternion.Euler(24 + i * 58 + 14 * Mathf.Sin(t * .8f + i), i * 77 + t * 16, 0); float grow = .55f + .45f * Mathf.Sin(t * 1.3f + i * 2.1f); { Vector3 Path(float u) { float b = t * (2.1f + h) + i * 2.1f - u * (2.4f + 1.6f * grow); return tilt * new Vector3(Mathf.Cos(b), .10f * Mathf.Sin(b * 3 + t * 2), Mathf.Sin(b)) * (R * r * (1 + .05f * Mathf.Sin(b * 4 - t * 3))); } for (int q_ = 0; q_ < 20; q_++) line[q_] = Path(q_ / (20 - 1f)); Band(20, R * (.13f - .025f * i), 1, .05f, .8f, .22f); } }
        }
        if (kind.w > .4f)
        {
            int many = mix == 3 ? 7 : 4; for (int i = 0; i < many; i++) { float pace = 5.5f + 3 * Hash(i + .7f), k = t * pace + i * .43f, tick = Mathf.Floor(k), age = k - tick, s = tick * 7.3f + i * 31.7f; Vector3 Dir(float n) { float y = Hash(n) * 2 - 1, b = Hash(n + 5.1f) * 6.283f, q = Mathf.Sqrt(1 - y * y); return new(Mathf.Cos(b) * q, y, Mathf.Sin(b) * q); } bool skin = i % 3 == 2; Vector3 a = Dir(s) * (skin ? .95f : .14f), z = skin ? (Dir(s) + Dir(s + 2) * 1.1f).normalized * 1.05f : Dir(s + 1) * (1.05f + .45f * Hash(s + 3)); Vector3 Bend(float u) { float g = Mathf.Clamp01(u) * 7, f = Mathf.Floor(g); Vector3 J(float n) => n <= 0 || n >= 7 ? Vector3.zero : (Dir(s + 11 + n) + Dir(s + 40 + n + Mathf.Floor(t * 30)) * .35f) * .15f; var p = Vector3.Lerp(a, z, u) + Vector3.Lerp(J(f), J(f + 1), g - f); return (skin ? p.normalized * (1 + .14f * Mathf.Sin(Mathf.PI * u)) : p) * R; } {  for (int q_ = 0; q_ < 15; q_++) line[q_] = Bend(q_ / (15 - 1f)); Band(15, R * .10f * (1 - .45f * age), (1 - age * age) * (age < .12f ? 1 : .85f), 1, .9f, .55f, skin); } }
        }
        if (mix is 6 or 14 or 8 or 13)
        {
            int many = mix == 14 ? 5 : 3; for (int i = 0; i < many; i++) { float h = Hash(i + 6.4f), r = .92f + .30f * h; var tilt = Quaternion.Euler(16 + i * 63, i * 97 + t * 12, 0); { Vector3 Path(float u) { float b = t * (1.2f + h) + i * 2.4f - u * 3.4f; return tilt * new Vector3(Mathf.Cos(b), .16f * Mathf.Sin(b * 2 + t), Mathf.Sin(b)) * (R * r); } for (int q_ = 0; q_ < 18; q_++) line[q_] = Path(q_ / (18 - 1f)); Band(18, R * (mix == 13 ? .07f : .24f), mix == 13 ? .9f : .62f, mix == 13 ? .5f : .03f, .7f, .25f); } }
        }
        if (mix == 12)
        {
            for (int i = 0; i < 7; i++) { float h = Hash(i + 3.3f), grow = .62f + .38f * Mathf.Sin(t * (1.1f + .5f * h) + i * 1.8f), way = i % 2 == 0 ? 1 : -1; var tilt = Quaternion.Euler(i * 51, i * 83 + t * 24, 0); { Vector3 Path(float u) { float q = u * grow, b = way * q * 5.2f + i + .25f * Mathf.Sin(t * 2.4f + u * 4 + i), y = -1 + 2 * q, s = Mathf.Sqrt(Mathf.Max(0, 1 - y * y * .92f)), r = (.52f + .30f * h) * (1 + .75f * Mathf.Max(0, u - .7f)); return tilt * new Vector3(Mathf.Cos(b) * s, y, Mathf.Sin(b) * s) * (R * r); } for (int q_ = 0; q_ < 20; q_++) line[q_] = Path(q_ / (20 - 1f)); Band(20, R * (.085f + .05f * h), 1, .05f, .8f, .8f, false); } for (int k = 0; k < 3; k++) { float q = (.3f + .3f * k) * grow, b = way * q * 5.2f + i + .25f * Mathf.Sin(t * 2.4f + (.3f + .3f * k) * 4 + i), y = -1 + 2 * q, s = Mathf.Sqrt(Mathf.Max(0, 1 - y * y * .92f)); var root = tilt * new Vector3(Mathf.Cos(b) * s, y, Mathf.Sin(b) * s) * (R * (.52f + .30f * h)); var grows = (root.normalized + tilt * new Vector3(-Mathf.Sin(b), .4f * way, Mathf.Cos(b)) * .8f).normalized * (R * (.34f + .10f * Mathf.Sin(t * 3 + i + k)) * Mathf.Clamp01(grow * 1.6f - .5f)); { Vector3 Path(float u) => root + grows * u; for (int q_ = 0; q_ < 6; q_++) line[q_] = Path(q_ / (6 - 1f)); Band(6, R * .10f, 1, .16f, .8f, .8f); } } }
        }
    }
}
