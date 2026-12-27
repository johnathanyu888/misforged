using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public partial class Effects : MonoBehaviour
{
    [Tooltip("The bright flash on a cut. Turn off for people sensitive to flashing.")] public bool flashes = true;
    public Sword sword; public Player player;

    struct Bit { public Vector3 p, v; public Color c; public float age, life, size, seed, turn, wide; public int kind, hits; public bool falls, hot, real, jet; }
    const int Glow = 1, Smoke = 2, Streak = 3, Flame = 4, Drop = 5, Shard = 6, Arc = 7, Flash = 8, Slash = 9;
    const int Most = 640; const float Fall = 9.81f, Worth = .5f; static readonly Vector3 Moon = new(-.1045f, .515f, .851f);
    static readonly float[][] Made = { new[] { 0f, 0, 0, 0, 1, 0 }, new[] { .58f, .27f, 0, 0, .15f, 0 }, new[] { 0, .12f, 0, 0, .88f, 0 }, new[] { 0, .62f, 0, 0, .13f, .25f }, new[] { 0, 0, .80f, 0, .20f, 0 }, new[] { 0, 0, .06f, 0, .94f, 0 }, new[] { 0, .08f, 0, .60f, .32f, 0 }, new[] { 0, .15f, .36f, 0, .34f, .15f }, new[] { 0, 0, 0, .55f, .45f, 0 }, new[] { .30f, .48f, 0, .08f, .14f, 0 }, new[] { 0, .60f, 0, 0, .40f, 0 }, new[] { .44f, .24f, 0, .17f, .15f, 0 }, new[] { 0, .06f, 0, .80f, .14f, 0 }, new[] { 0, .16f, 0, .76f, .08f, 0 }, new[] { 0, 0, 0, .32f, .68f, 0 }, new[] { .40f, .46f, 0, 0, 0, .14f } };
    readonly List<Bit> bits = new(); readonly List<Vector3> P = new(); readonly List<Vector4> Q = new(); readonly List<Color> Dyes = new(); readonly List<int> T = new();
    Mesh mesh; Transform slab; Matrix4x4 toSlab; Vector3 lastPos, drip; Quaternion lastRot; bool started; int over, last; float puffs, thin = 1; float heat, dripFor; bool wet; bool loud; Vector3 fore, openAt, openWay; int opening;

    public static Effects Now { get; private set; }
    public static Texture Noise { get; private set; }
    public static Effects Make(Transform root, Material mat, Sword sword, Player player)
    {
        var g = new GameObject("Effects"); g.transform.SetParent(root, false); var e = g.AddComponent<Effects>(); Now = e; e.sword = sword; e.player = player; e.mesh = new Mesh { name = "Effects" }; e.mesh.MarkDynamic();
        g.AddComponent<MeshFilter>().sharedMesh = e.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; var world = GameObject.Find("Sparks"); var noise = world && world.TryGetComponent<MeshRenderer>(out var w) && w.sharedMaterial ? w.sharedMaterial.GetTexture("_Noise") : null; if (noise) { var b = new MaterialPropertyBlock(); b.SetTexture("_Noise", noise); r.SetPropertyBlock(b); } Noise = noise; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; sword.Struck += e.Swung; e.Ready(mat, noise); return e;
    }

    static bool Hot(Color c) => c.r > 1.3f && c.r > c.b * 2.5f;
    void Add(Vector3 p, Vector3 v, Color c, float life, float size, int kind, bool falls = false)
    {
        c.a = Mathf.Min(1, c.a); var b = new Bit { p = p, v = v, c = c, life = life, size = size, kind = kind, falls = falls, wide = .5f, hot = kind is Glow or Streak && Hot(c), real = kind is Flash or Slash, seed = Random.value };
        if (bits.Count < Most) { last = bits.Count; bits.Add(b); } else bits[last = over = (over + 1) % Most] = b;
    }
    bool Busy => bits.Count > Most * 2 / 3;

    public void Land(Hit hit, Vector3 at, Vector3 way)
    {
        bool cut = hit == Hit.Cut; var go = way.normalized; float force = Mathf.Clamp01(way.magnitude / 9);
        if (cut) { openAt = at; openWay = way; } wet = false; foreach (var h in Hittable.All) if (h is Enemy e && h.Where == at) wet = e.Bleeds; if (hit is not (Hit.Bash or Hit.Clang)) { heat = 1; drip = at; dripFor = cut ? 1.1f : .6f; if (wet) dripFor = Tuning.BleedFor; } Show(hit, at, way, force);
    }

    public void Burst(Vector3 at, Color c, int many, float speed, float size = .008f, float glow = .35f) => Burst(at, c, many, speed, Vector3.up * .5f, size, glow);
    public void Burst(Vector3 at, Color c, int many, float speed, Vector3 way, float size = .008f, float glow = .35f)
    {
        for (int i = 0; i < many; i++) Add(at + Random.insideUnitSphere * .06f, (Random.insideUnitSphere + way * Random.Range(.6f, 1.4f)) * speed, c * Random.Range(.7f, 1.3f), Random.Range(.4f, 1.1f), size * Random.Range(.4f, 1), Glow, true);
        if (flashes && glow > 0) { c *= 1.4f / Mathf.Max(c.maxColorComponent, .01f); c.a = 1; Add(at, (way + Random.insideUnitSphere).normalized * glow * .45f, c, .12f, glow * .3f, Flash); }
    }
    public void Spark(Vector3 at, Vector3 v, Color c, float life, float size, bool falls = false) => Add(at, v, c, life, size, !falls && size > .1f && Hot(c * 2) ? Flame : Glow, falls);
    public void Dust(Vector3 at, Vector3 v, Color c, float life, float size) => Add(at, v, c, life, size, Smoke);

    public void Shed(int mix, Vector3 at, Vector3 v, float size)
    {
        var row = Elements.All[mix]; var made = Made[mix]; float pick = Random.value; int k = 0; while (k < 5 && (pick -= made[k]) > 0) k++;
        switch (k)
        {
            case 0: Add(at, v, Color.Lerp(row.edge, row.core, Random.Range(.35f, .7f)) * 1.8f, Random.Range(.28f, .55f), Mathf.Clamp(size * Random.Range(.35f, .75f), .015f, .32f), Flame); break;
            case 1: Add(at, v * 1.2f, (Color)(row.core * 2.6f), Random.Range(.35f, .95f), Mathf.Clamp(size * .025f, .0018f, .006f), Glow, true); break;
            case 2: Add(at, v, Color.Lerp(row.edge, row.core, Random.Range(.35f, .9f)), Random.Range(.5f, .9f), Mathf.Clamp(size * .05f, .003f, .014f) * Random.Range(.5f, 1), Drop, true); break;
            case 3: { var c = Color.Lerp(row.edge, row.core, mix is 8 or 13 ? Random.value * .15f : Random.Range(.2f, .8f)); Add(at, v, c, Random.Range(.7f, 1.5f), Mathf.Clamp(size * Random.Range(.05f, .16f), .004f, .045f), Shard, true); break; }
            case 4 when Random.value > thin * thin: break;
            case 4: { bool ash = mix is 1 or 9 or 11; var c = ash ? new Color(.045f, .038f, .035f) : Color.Lerp(row.edge, row.core, mix is 7 or 8 ? .15f : .55f) * .6f; c.a = ash ? .40f : mix is 2 or 4 ? .13f : .26f; Add(at, v * .5f, c, Random.Range(.6f, 1.3f), Mathf.Clamp(size * Random.Range(.4f, .9f), .02f, .4f), Smoke); break; }
            default: Bolt(at, at + Random.onUnitSphere * Mathf.Clamp(size * 1.6f, .05f, .8f), row.edge, false); break;
        }
    }
    public void Wisp(int mix, Vector3 at, Vector3 v, float size) { if (!Busy) Shed(mix, at, v, size); }
    public void Break(int mix, Vector3 at, Vector3 way, int many, float speed, float size)
    {
        for (int i = 0; i < many; i++) { var d = Random.onUnitSphere; Shed(mix, at + d * size * .25f, (d * Random.Range(.35f, 1) + way) * speed, size); }
        if (flashes) { var c = Color.Lerp(Elements.All[mix].core, Elements.All[mix].edge, .3f) * 1.5f; c.a = 1; Add(at, (way + Random.insideUnitSphere * .5f).normalized * size * .6f, c, .12f, size * .4f, Flash); }
    }
    public void Bolt(Vector3 a, Vector3 b, Color c, bool forks = true)
    {
        c = new(c.r * 2.4f, c.g * 2.4f, c.b * 2.4f, 1); var along = b - a; float far = along.magnitude; if (far < .01f) return; int n = Mathf.Clamp(Mathf.CeilToInt(far * 5), 3, 10); var p = a;
        for (int i = 1; i <= n; i++)
        {
            var q = i == n ? b : Vector3.Lerp(a, b, (float)i / n) + Vector3.ProjectOnPlane(Random.insideUnitSphere, along / far) * Mathf.Min(.45f * far / n + .02f, .2f); Limb(p, q, c, forks ? .016f : .006f, .24f);
            if (forks && i < n && Random.value < .45f) { var f = q; var way = (along / far + Random.onUnitSphere * .9f).normalized * far / n; for (int k = 0; k < 3; k++) { var to = f + way * (.75f - .18f * k) + Random.insideUnitSphere * .05f; Limb(f, to, c, .010f - .0028f * k, .16f); f = to; } }
            p = q;
        }
    }
    void Limb(Vector3 a, Vector3 b, Color c, float size, float life) => Add((a + b) / 2, (b - a) * .52f, c, life, size, Arc);
    void OnDestroy() { if (sword) sword.Struck -= Swung; Unready(); Destroy(mesh); }

    void LateUpdate()
    {
        float real = Mathf.Min(Time.unscaledDeltaTime, .05f), dt = Time.deltaTime; 
        if (opening > 0 && wet) { Bleed(openAt, openWay, 1.6f); opening = openDrops = 0; } if (opening > 0) { var way = openWay.normalized; for (int i = 0; i < opening; i++) Add(openAt + way * Random.Range(-.05f, .15f) + Random.insideUnitSphere * .03f, way * Random.Range(2f, 9) + Random.insideUnitSphere * 1.1f + Vector3.up * Random.Range(.1f, 1.5f), Color.Lerp(new(3.4f, .8f, .1f, 1), new(3.4f, 2.1f, .8f, 1), Random.value), Random.Range(.35f, 1.1f), Random.Range(.002f, .005f), Glow, true); for (int i = 0; i < openDrops; i++) Drip(openAt + Random.insideUnitSphere * .03f, way * Random.Range(.6f, 3.2f) + Random.insideUnitSphere * .8f); opening = openDrops = 0; }
        var cam = Camera.main.transform; float alive = Time.timeScale > 0 ? real : 0; Swing(dt); Play(dt, alive); Fly(dt, alive); 
        var eye = cam.position; fore = cam.forward; for (int pass = 0; pass < 2; pass++) { puffs = 0; P.Clear(); Q.Clear(); Dyes.Clear(); T.Clear(); for (int i = 0; i < bits.Count; i++) DrawBit(bits[i], eye); float fit = Mathf.Min(1, Mathf.Sqrt(Worth / Mathf.Max(puffs, .01f))); if (fit > thin * .85f) { thin = Mathf.Lerp(thin, fit, .5f); break; } thin = fit; }
        mesh.Clear(); mesh.SetVertices(P); mesh.SetUVs(0, Q); mesh.SetColors(Dyes); mesh.SetTriangles(T, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
    }

    float Under(Vector3 from, Vector3 to)
    {
        if (slab && from.y >= slab.position.y - .002f) { var q = toSlab.MultiplyPoint3x4(to); if (Mathf.Abs(q.x) < .6f && Mathf.Abs(q.z) < .35f) return slab.position.y + .003f; }
        return .01f;
    }

    void Fly(float dt, float real)
    {
        if (!slab && Game.Now && Game.Now.forge) slab = Game.Now.forge.top; if (slab) toSlab = slab.worldToLocalMatrix;
        if (dripFor > 0 && dt > 0) { dripFor -= dt; if (wet) { for (float n = dt * 34 * dripFor + Random.value; n > 1; n--) Add(drip + Random.insideUnitSphere * .03f, Random.insideUnitSphere * .5f + Vector3.up * .5f, Blood, 1.4f, Random.Range(.003f, .007f), Drop, true); } else if (Random.value < dt * 28) Add(drip + Random.insideUnitSphere * .05f, Random.insideUnitSphere * .4f + Vector3.up * .3f, new(3, .8f, .12f, 1), .6f, .004f, Glow, true); }
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i]; b.age += b.real ? real : dt; if (b.age >= b.life) { bits[i] = bits[^1]; bits.RemoveAt(bits.Count - 1); continue; }
            if (b.kind == Soul) { var goal = sword.Drawn.Item1 + sword.Drawn.Item2 * Vector3.Lerp(sword.hilt, sword.tip, .35f); var to = goal - b.p; if (b.age > .35f && to.magnitude < .16f) { heat = Mathf.Max(heat, .6f); bits[i] = bits[^1]; bits.RemoveAt(bits.Count - 1); continue; } b.v = b.age < .35f ? b.v * Mathf.Exp(-3.5f * dt) + Vector3.up * dt : Vector3.MoveTowards(b.v, to.normalized * Mathf.Min(3 + b.age * 6, to.magnitude / .08f), dt * 34); b.p += b.v * dt; b.c = Color.Lerp(b.c, Gold, dt * 1.6f); bits[i] = b; continue; }
            if (b.kind is Arc or Flash or Slash) { bits[i] = b; continue; }
            if (b.falls)
            {
                if (b.hits > 1) { bits[i] = b; continue; }
                b.v.y -= Fall * dt; b.v /= 1 + (b.kind == Drop ? .05f : b.kind == Shard ? .03f : .16f) * b.v.magnitude * dt; var to = b.p + b.v * dt; b.turn += b.v.magnitude * dt * 260;
                if (b.v.y < 0 && Under(b.p, to) is var ground && to.y < ground)
                {
                    to.y = ground; b.hits++; if (b.kind == Drop && b.c.r == Blood.r && Random.value < .22f) Floor(Scorch, to, Random.Range(.03f, .10f), Color.clear, BloodDry, 1, Tuning.StainLife); if (b.kind is Drop or Molten || b.hits > 1) { b.hits = 2; b.v = Vector3.zero; if (b.kind != Molten) b.life = Mathf.Min(b.life, b.age + (b.kind == Shard ? .8f : b.kind == Drop ? .14f : .25f)); }
                    else { b.v = new(b.v.x * .6f, -b.v.y * (b.kind == Shard ? .28f : .42f), b.v.z * .6f); if (b.hot) b.age += (b.life - b.age) * .15f; }
                }
                b.p = to;
            }
            else
            {
                var (drag, lift) = b.kind switch { Smoke => (2.6f, .55f), Flame => b.jet ? (.9f, 2.4f) : (.35f, 1.6f), _ => (.9f, b.hot ? .8f : 0) }; b.v.y += lift * dt; b.v *= Mathf.Exp(-drag * dt); if (b.jet && b.p.y < .12f && b.v.y < 0) b.v = new(b.v.x * .6f, .3f, b.v.z * .6f); b.p += b.v * dt;
            }
            bits[i] = b;
        }
    }

    static Color Cool(Color c, float k)
    {
        float h = 1 - k, most = c.maxColorComponent, white = Mathf.Clamp01(1 - k * 5) * most * .5f; return new(c.r * (.22f + .78f * h) + white, c.g * h * h + white, c.b * h * h * h + white * .8f, c.a);
    }

    void DrawBit(Bit b, Vector3 eye)
    {
        float k = b.age / b.life, size = b.size, speed = b.v.magnitude, far = (eye - b.p).magnitude; if (far < .05f) return; var look = (eye - b.p) / far; var c = b.hot ? Cool(b.c, k) : b.c; Vector3 up, side; int draw = b.kind;
        switch (b.kind)
        {
            case Smoke: { float near = Mathf.Clamp01(far * 1.6f - .3f); c.a *= (1 - k) * (1 - k) * Mathf.Min(1, k * 8) * near; size *= (.6f + 1.7f * Mathf.Sqrt(k)) * thin * (.4f + .6f * near); break; }
            case Flash: c.a *= (1 - k * k) * Mathf.Clamp01(far * 1.1f - .35f); break;
            case Flame: { float near = Mathf.Clamp01(b.jet ? far * .7f - .52f : far * .8f - .6f); c.a *= Mathf.Min(1, k * 30) * Mathf.Clamp01((1 - k) * 3) * near; c.g *= .45f + .55f * near; size *= (b.jet ? .30f + 1.5f * k : .65f + .9f * Mathf.Sqrt(k)) * thin * (.4f + .6f * near); break; }
            case Molten: break;
            case Shard: size *= Mathf.Clamp01((1 - k) * 5); break;
            default: c.a *= 1 - k * k; break;
        }
        if (c.a < .004f) return; if (b.kind is Smoke or Flame && Vector3.Dot(look, fore) < -.7f) puffs += size * size / (far * far * thin * thin) * (b.kind == Smoke ? 2.4f : b.jet ? 1.2f : 1);
        if (b.kind == Shard)
        {
            var q = Quaternion.Euler(b.seed * 360 + b.turn, b.seed * 3911, b.turn * .6f); up = q * Vector3.up * size; side = q * Vector3.right * size * b.wide; float shine = Mathf.Abs(Vector3.Dot(q * Vector3.forward, Moon)), a = c.a; c *= .4f + .7f * shine + .9f * Mathf.Pow(shine, 14); c.a = a; if (b.hot && k < .3f) { float h = 1 - k / .3f; c += new Color(2.6f * h, .8f * h * h, .12f * h * h * h, 0); }
        }
        else if (b.kind == Molten && b.hits > 0) { side = new Vector3(Mathf.Cos(b.seed * 6.28f), 0, Mathf.Sin(b.seed * 6.28f)) * size * 1.7f; up = Vector3.Cross(side, Vector3.up) * (.6f + .4f * b.seed); }
        else if (b.kind is Arc or Flash || speed > .25f && b.kind is Glow or Streak or Drop or Slash or Soul || b.jet)
        {
            float half = b.kind switch { Arc or Flash => speed, Slash => Mathf.Min(speed * .036f, Tuning.SlashLong + 1.6f * k), Flame => size * (1.2f + .10f * speed), Soul => Mathf.Clamp(speed * .035f, size * 2, .22f), _ => Mathf.Clamp(speed * .012f, size * 1.6f, .20f) }; size = b.kind == Slash ? size * (1 - k) : b.kind is Arc or Flash or Soul or Flame ? size : Mathf.Min(size, far * .0055f); if (b.kind is Arc) size *= 1 - .5f * k;
            up = speed > 0 ? b.v / speed : Vector3.up; side = Vector3.Cross(up, look); if (side.sqrMagnitude < 1e-6f) return; side = side.normalized * size; up *= half; draw = b.kind switch { Glow or Soul => Streak, Slash => Glow, _ => b.kind };
        }
        else
        {
            if (b.kind is Glow or Streak or Drop or Soul) { draw = Glow; size = Mathf.Min(size * 1.6f, size > .03f ? size : far * .006f); if (b.kind == Drop) c *= .5f; } side = Vector3.Cross(Vector3.up, look); if (side.sqrMagnitude < 1e-6f) return; side = side.normalized; up = Vector3.Cross(look, side);
            if (b.kind is Smoke) { float a = b.seed * 6.283f + k * .5f, x = Mathf.Cos(a), y = Mathf.Sin(a); (side, up) = (side * x + up * y, up * x - side * y); } side *= size; up *= size;
        }
        int n = P.Count; float kind = draw + .01f + .98f * k; P.Add(b.p - side - up); P.Add(b.p + side - up); P.Add(b.p + side + up); P.Add(b.p - side + up); Q.Add(new(-1, -1, kind, b.seed)); Q.Add(new(1, -1, kind, b.seed)); Q.Add(new(1, 1, kind, b.seed)); Q.Add(new(-1, 1, kind, b.seed)); for (int i = 0; i < 4; i++) Dyes.Add(c);
        T.Add(n); T.Add(n + 1); T.Add(n + 2); T.Add(n); T.Add(n + 2); T.Add(n + 3);
    }
}
