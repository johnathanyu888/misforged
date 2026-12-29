using System.Collections.Generic;
using UnityEngine;

public partial class Effects
{
    class Layer
    {
        public Mesh mesh; public Material mat; public readonly List<Vector3> P = new(); public readonly List<Vector4> Q = new(), K = new(); public readonly List<Color> C = new(); public readonly List<int> T = new();
        public Layer(Transform on, Material from, string word, int queue, Texture noise)
        {
            mat = new Material(from) { renderQueue = queue }; mat.EnableKeyword(word); if (noise) mat.SetTexture("_Noise", noise); mesh = new Mesh { name = "Effects " + word }; mesh.MarkDynamic(); var g = new GameObject(mesh.name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
        public void Clear() { P.Clear(); Q.Clear(); K.Clear(); C.Clear(); T.Clear(); }
        public void Flush() { mesh.Clear(); if (P.Count == 0) return; mesh.SetVertices(P); mesh.SetUVs(0, Q); mesh.SetUVs(1, K); mesh.SetColors(C); mesh.SetTriangles(T, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200); }
        public void Quad(Vector3 p, Vector3 x, Vector3 y, float kind, float age, float seed, Color c, Color k, float param)
        {
            int n = P.Count; float z = kind + .01f + .98f * Mathf.Clamp01(age); P.Add(p - x - y); P.Add(p + x - y); P.Add(p + x + y); P.Add(p - x + y); Q.Add(new(-1, -1, z, seed)); Q.Add(new(1, -1, z, seed)); Q.Add(new(1, 1, z, seed)); Q.Add(new(-1, 1, z, seed)); for (int i = 0; i < 4; i++) { C.Add(c); K.Add(new(k.r, k.g, k.b, param)); }
            T.Add(n); T.Add(n + 1); T.Add(n + 2); T.Add(n); T.Add(n + 2); T.Add(n + 3);
        }
        public void Free() { Destroy(mesh); Destroy(mat); }
    }
    public class Ribbon { internal struct Bar { public Vector3 a, b; public float at, hot, run; } internal readonly Bar[] bars = new Bar[Long]; internal int head, count; internal float run, seen; internal bool used, both, deep; internal Color body, edge; internal float rough, cover, life = .17f; }
    struct Mark { public Vector3 p, x, y; public Color c, k; public float param, age, life, seed, grow, smoke; public int kind; public bool real, sign; }
    class Tone { public Color body, edge, light; public float rough, cover, heavy; public Tone(Color body, Color edge, Color light, float rough, float cover, float heavy) { this.body = body; this.edge = edge; this.light = light; this.rough = rough; this.cover = cover; this.heavy = heavy; } }
    class Feel { public Color chip, other, puff; public int chips, sparks, drops; public float size, wide, hot; public Feel(Color chip, Color other, Color puff, int chips, float size, float wide, float hot, int sparks, int drops) { this.chip = chip; this.other = other; this.puff = puff; this.chips = chips; this.size = size; this.wide = wide; this.hot = hot; this.sparks = sparks; this.drops = drops; } }
    class Scar { public int kind, many; public Color glow, dark; public float wide, life, cover, smoke; public Scar(int kind, Color glow, Color dark, float wide, float life, float cover, int many = 7, float smoke = 0) { this.kind = kind; this.glow = glow; this.dark = dark; this.wide = wide; this.life = life; this.cover = cover; this.many = many; this.smoke = smoke; } }
    class Watch { public Enemy e; public Enemy.State was; public float since, side, glint; public Vector3 hand, tip; public bool fresh; public Ribbon trail, arc; }
    class Drake { public Dragon d; public Dragon.State was; public Transform jaw, neck; public Transform[] limbs; public Vector3[] at, v; public float[] rest; public readonly Ribbon[] rakes = new Ribbon[6]; public float beat, fast; public bool snapped, fresh; public Ribbon arc; }

    const int Long = 40, Ribbons = 34, Marks = 64, Molten = 10, Soul = 15, Ring = 0, Crack = 1, Scorch = 2, Tell = 3, Rune = 0, Seam = 1, Sigil = 2, Ripple = 3; const float Lift = .02f;
    static Color C(float r, float g, float b, float a = 1) => new(r, g, b, a);
    static readonly Color Gold = C(2.7f, 1.45f, .38f), Ember = C(2.6f, .62f, .10f), Violet = C(1.05f, .55f, 2.5f), White = C(2.6f, 2.4f, 2.0f), Dull = C(.5f, .09f, .01f), Soot = C(.018f, .015f, .014f), Dirt = C(.36f, .33f, .31f, .30f), Blood = C(.17f, .005f, .004f), BloodDry = C(.085f, .004f, .004f);
    static readonly Dictionary<string, Tone> Tones = new()
    {
        ["Skeleton"] = new(C(.30f, 1.45f, 1.25f), C(.02f, .24f, .34f), C(.55f, 2.1f, 1.9f), .85f, .06f, .35f), ["Goblin"] = new(C(.52f, .62f, .20f), C(.17f, .16f, .07f), C(.95f, 1.35f, .35f), .90f, .50f, .25f), ["Bandit"] = new(C(.85f, .98f, 1.25f), C(.20f, .26f, .38f), C(1.5f, 1.7f, 2.0f), .30f, .10f, .5f),
        ["HauntedArmor"] = new(C(2.7f, .78f, .13f), C(.34f, .04f, .01f), C(2.9f, 1.0f, .18f), .70f, .35f, 1), ["Knight"] = new(C(2.3f, 1.85f, 1.05f), C(.75f, .44f, .12f), C(2.8f, 2.3f, 1.3f), .12f, .06f, .9f), ["Wizard"] = new(C(.95f, .50f, 2.3f), C(.20f, .06f, .75f), C(1.2f, .7f, 2.7f), .45f, .08f, .6f)
    };
    static readonly Tone Claws = new(C(.80f, .88f, 1.2f), C(.20f, .16f, .42f), White, .75f, .22f, 1);
    static readonly Feel Cloth = new(C(.24f, .16f, .10f), C(.12f, .20f, .13f), C(.30f, .24f, .18f, .20f), 8, .014f, .8f, .2f, 14, 5), Bone = new(C(.80f, .72f, .54f), C(.48f, .27f, .15f), C(.60f, .56f, .47f, .30f), 26, .018f, .45f, .25f, 12, 4), Oak = new(C(.58f, .40f, .21f), C(.32f, .38f, .15f), C(.30f, .30f, .16f, .26f), 16, .020f, .20f, .3f, 10, 3), Plate = new(C(.75f, .78f, .85f), C(.95f, .70f, .35f), Color.clear, 14, .013f, .22f, .9f, 34, 9), Ice = new(C(.62f, .90f, 1.2f), C(.95f, 1.1f, 1.25f), C(.58f, .72f, .88f, .26f), 24, .016f, .5f, 0, 6, 2), Scale = new(C(.30f, .28f, .44f), C(.55f, .52f, .75f), Color.clear, 15, .024f, .7f, .6f, 28, 8), Straw = new(C(.88f, .68f, .28f), C(.55f, .40f, .16f), C(.48f, .40f, .24f, .28f), 24, .024f, .10f, .15f, 10, 2), Rock = new(C(.42f, .43f, .47f), C(.28f, .28f, .32f), C(.40f, .39f, .40f, .32f), 14, .014f, .7f, 0, 24, 0), Shield = new(C(.95f, .72f, .35f), C(.70f, .72f, .80f), Color.clear, 5, .010f, .25f, .9f, 30, 0), Bronze = new(Color.clear, Color.clear, Color.clear, 0, 0, 0, 0, 16, 0), Meat = new(C(.30f, .02f, .015f), C(.16f, .01f, .01f), C(.24f, .010f, .008f, .34f), 7, .008f, .6f, 0, 3, 0), Air = new(Color.clear, Color.clear, Color.clear, 0, 0, 0, 0, 8, 0);
    static readonly Scar[] Scars = { null, new(Scorch, C(2.9f, .75f, .09f), Soot, .85f, 5, .95f, 7, 9), null, new(Crack, C(.8f, 1.5f, 3.2f), C(.02f, .02f, .03f), .95f, 1.8f, 1, 9), new(Scorch, Color.clear, C(.03f, .045f, .07f), .80f, 4.5f, .75f), new(Scorch, Color.clear, C(.10f, .11f, .13f), .70f, 3, .5f, 7, 16), new(Scorch, Color.clear, C(.50f, .72f, .95f), .85f, 5, .85f), new(Crack, C(.6f, 1.0f, 2.8f), C(.02f, .02f, .04f), 1.1f, 2.4f, 1, 11), new(Crack, Color.clear, C(.03f, .028f, .026f), .85f, 5, 1, 7), new(Crack, C(3.1f, .85f, .08f), Soot, 1.0f, 5.5f, 1, 7, 8), new(Scorch, Color.clear, C(.46f, .34f, .17f), .95f, 4.5f, .8f), new(Crack, C(3.2f, 1.0f, .12f), Soot, 1.7f, 6.5f, 1, 9, 14), new(Crack, C(.22f, .85f, .10f), C(.05f, .15f, .03f), 1.0f, 5, 1, 13), new(Crack, C(1.5f, .40f, 2.0f), C(.03f, .02f, .05f), .9f, 3.5f, 1, 8), new(Scorch, Color.clear, C(.66f, .78f, .95f), 1.7f, 6, .9f), new(Crack, C(3.2f, 2.3f, .9f), Soot, 1.7f, 5, 1, 12, 8) };
    static readonly Color[] MetalGlow = { C(1.75f, 1.05f, .48f), C(.78f, .92f, 1.18f), C(.95f, 1.18f, 1.6f), C(.48f, 1.15f, 2.0f) }, MetalDeep = { C(.42f, .16f, .05f), C(.16f, .20f, .30f), C(.14f, .22f, .42f), C(.05f, .22f, .55f) };

    Layer sheet, marks, signs; readonly List<Mark> list = new(); readonly Ribbon[] pool = new Ribbon[Ribbons]; readonly List<Watch> foes = new(); Drake boss; Rounds rounds; Ribbon mine; float hurtAt = -9, blinked = -9, slamAt = -9, charred, forced, crossed = -9, blowing, blownAt = -9; public Dragon.State? Due; int openDrops; bool fromSword;

    void Ready(Material mat, Texture noise) { marks = new(transform, mat, "_MARK", 3001, noise); sheet = new(transform, mat, "_SHEET", 3009, noise); signs = new(transform, mat, "_SIGN", 3011, noise); for (int i = 0; i < Ribbons; i++) pool[i] = new(); mine = Take(Color.white, Color.white, 0, 0, .17f); mine.deep = true; }
    void Unready() { marks?.Free(); sheet?.Free(); signs?.Free(); if (rounds) { rounds.Wounded -= Hurt; rounds.Cast -= Loosed; } }
    void Hurt(float much) => hurtAt = Time.time;
    bool Blink(float size) { if (!flashes) return false; if (size < .35f) return true; if (Time.unscaledTime < blinked + .34f) return false; blinked = Time.unscaledTime; return true; }
    static Color Dim(Color c, float k) { c.r *= k; c.g *= k; c.b *= k; return c; }
    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

    void Put(bool sign, int kind, Vector3 p, Vector3 x, Vector3 y, Color c, Color k, float param, float life, float grow = 1, bool real = false, float smoke = 0)
    {
        if (sign && !flashes) { c = Dim(c, .4f); life *= 1.6f; } var m = new Mark { sign = sign, kind = kind, p = p, x = x, y = y, c = c, k = k, param = param, life = life, grow = grow, real = real, smoke = smoke, seed = Random.value }; if (list.Count < Marks) { list.Add(m); return; } int old = 0; float most = -1; for (int i = 0; i < list.Count; i++) if (list[i].age / list[i].life > most) { most = list[i].age / list[i].life; old = i; } list[old] = m;
    }
    void Stamp(bool sign, int kind, Vector3 p, Vector3 x, Vector3 y, float age, float seed, Color c, Color k, float param) { if (sign && kind != Ripple) signs.Quad(p, x, y, kind, age, seed, c, k, param); else if (sign || kind is Crack or Scorch) marks.Quad(p, x, y, kind, age, seed, c, k, param); else sheet.Quad(p, x, y, kind, age, seed + 10, c, k, param); }
    void Floor(int kind, Vector3 at, float wide, Color c, Color k, float param, float life, float grow = 1, float smoke = 0) { var x = Quaternion.AngleAxis(Random.value * 360, Vector3.up) * Vector3.right * wide; Put(false, kind, new(at.x, at.y + Lift, at.z), x, Vector3.Cross(x, Vector3.up), c, k, param, life, grow, false, smoke); }
    void Face(int kind, Vector3 at, Vector3 along, float wide, float tall, Color c, Color k, float param, float life, float grow = 1, bool real = false)
    {
        var look = Camera.main.transform.position - at; float far = look.magnitude; if (far < .35f) return; look /= far; var x = Vector3.ProjectOnPlane(along, look); x = x.sqrMagnitude > .0004f ? x.normalized : Vector3.Cross(Vector3.up, look).normalized; Put(true, kind, at + look * Mathf.Min(.06f, far * .1f), x * wide, Vector3.Cross(look, x) * tall, c, k, param, life, grow, real);
    }
    void Hoop(Vector3 at, Vector3 n, float wide, Color c, float life, float grow, bool real = false) { n = n.sqrMagnitude > .001f ? n.normalized : Vector3.up; var x = Vector3.Cross(n, Mathf.Abs(n.y) > .9f ? Vector3.right : Vector3.up).normalized * wide; Put(false, Ring, at, x, Vector3.Cross(n, x), flashes ? c : Dim(c, .4f), Dim(c, .25f), .1f, life, grow, real); }

    Ribbon Take(Color body, Color edge, float rough, float cover, float life, bool both = false)
    {
        for (int i = 0; i < pool.Length; i++) if (!pool[i].used) { var r = pool[i] = new(); r.used = true; r.run = Random.value * 7; r.body = body; r.edge = edge; r.rough = rough; r.cover = cover; r.life = life; r.both = both; r.deep = false; r.seen = Time.time; return r; } return null;
    }
    static void Lay(Ribbon r, Vector3 a, Vector3 b, float at, float hot)
    {
        if (r == null) return; if (r.count > 0) { var last = r.bars[r.head]; r.run += ((r.both ? a : b) - (r.both ? last.a : last.b)).magnitude; } r.head = (r.head + 1) % Long; r.bars[r.head] = new() { a = a, b = b, at = at, hot = hot, run = r.run }; r.count = Mathf.Min(r.count + 1, Long); r.seen = Time.time;
    }
    public Ribbon Tail(int mix, float life) { var e = Elements.All[mix]; return Take(Dim(Color.Lerp(e.core, e.edge, .55f), 1.4f), Dim(e.edge, .8f), mix is 3 or 15 or 7 ? .35f : .8f, mix is 8 or 10 or 14 or 5 or 2 ? .35f : .08f, life, true); }
    public void Follow(Ribbon r, Vector3 p, float wide, float hot = 1) => Lay(r, p, new(wide, 0, 0), Time.time, hot);

    void Draw(Ribbon r, Vector3 eye)
    {
        float now = Time.time; while (r.count > 0 && now - r.bars[(r.head - r.count + 1 + Long) % Long].at > r.life) r.count--; if (r.count == 0) { if (r != mine && now > r.seen + .3f) r.used = false; return; } if (r.count < 2) return;
        for (int pass = 0; pass < (r.deep ? 2 : 1); pass++) for (int i = 0; i < r.count; i++)
        {
            var b = r.bars[(r.head - i + Long) % Long]; var o = r.bars[(r.head - Mathf.Min(i + 1, r.count - 1) + Long) % Long]; var q = r.bars[(r.head - Mathf.Max(i - 1, 0) + Long) % Long]; float old = (now - b.at) / r.life; Vector3 a = b.a, t = b.b; var c = r.body; c.a = b.hot * (pass == 0 ? 1 : .45f);
            if (r.both) { var way = q.a - o.a; var side = Vector3.Cross(way, eye - b.a); side = side.sqrMagnitude > 1e-8f ? side.normalized : Vector3.right; float w = b.b.x * Mathf.Sqrt(Mathf.Clamp01(old * 7)) * (1 - .8f * old); t = a + side * w; a -= side * w; }
            else if (pass == 1) { var n = Vector3.Cross(t - a, q.b - o.b); if (n.sqrMagnitude > 1e-10f) { n = n.normalized * (.010f + .030f * old); t += n; } a = Vector3.Lerp(b.a, b.b, .5f); }
            var L = sheet; int k = L.P.Count; float cover = r.both ? -r.cover - .001f : r.cover; L.P.Add(a); L.P.Add(t); L.Q.Add(new(old, 0, b.run, cover)); L.Q.Add(new(old, 1, b.run, cover)); L.C.Add(c); L.C.Add(c); var e = new Vector4(r.edge.r, r.edge.g, r.edge.b, r.rough); L.K.Add(e); L.K.Add(e); if (i > 0) { L.T.Add(k - 2); L.T.Add(k - 1); L.T.Add(k); L.T.Add(k - 1); L.T.Add(k + 1); L.T.Add(k); }
        }
    }

    void Play(float dt, float real)
    {
        if (!rounds && Game.Now && Game.Now.rounds) { rounds = Game.Now.rounds; rounds.Wounded += Hurt; rounds.Cast += Loosed; } sheet.Clear(); marks.Clear(); signs.Clear(); Glyphs(); if (dt > 0) { See(dt); Boss(dt); } else foreach (var w in foes) Warn(w);
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var m = list[i]; m.age += m.real ? real : dt; if (m.age >= m.life) { list[i] = list[^1]; list.RemoveAt(list.Count - 1); continue; } list[i] = m; float k = m.age / m.life, big = Mathf.Lerp(1, m.grow, 1 - (1 - k) * (1 - k) * (1 - k)); if (m.sign || m.kind == Ring) big = Mathf.Min(big * (m.sign ? .60f : .80f), (m.sign ? .20f : .40f) * (Camera.main.transform.position - m.p).magnitude / Mathf.Max(.01f, m.x.magnitude)); Stamp(m.sign, m.kind, m.p, m.x * big, m.y * big, k, m.seed, m.c, m.k, m.param);
            if (m.smoke > 0 && Random.value < dt * m.smoke * (1 - k)) { var q = Random.insideUnitCircle * .6f; var p = m.p + m.x * q.x + m.y * q.y; if (Random.value < .35f && Hot(m.c)) Add(p, Vector3.up * Random.Range(.3f, .9f) + Random.insideUnitSphere * .15f, m.c, Random.Range(.6f, 1.2f), .003f, Glow); else Add(p, Vector3.up * Random.Range(.15f, .4f), Hot(m.c) ? C(.05f, .045f, .045f, .22f) : C(.55f, .60f, .66f, .10f), Random.Range(1, 1.8f), Random.Range(.08f, .18f), Smoke); }
        }
        var eye = Camera.main.transform.position; foreach (var r in pool) if (r.used) Draw(r, eye); marks.Flush(); sheet.Flush(); signs.Flush();
    }

    void Swing(float dt)
    {
        var (pos, rot) = sword.Drawn; heat = Mathf.Max(0, heat - dt * 1.6f); if (dt <= 0) return;
        if (started && (sword.live || sword.Flying))
        {
            Vector3 now = pos + rot * sword.tip, past = lastPos + lastRot * sword.tip; float speed = (now - past).magnitude / dt, bright = sword.ghost ? 0 : Mathf.InverseLerp(3, 8, speed), force = Mathf.InverseLerp(5, 15, (speed + Mathf.Clamp01(Game.Now.player.Pace) * 2.2f) * Mathf.Sqrt(sword.Heft)); if (speed > 7 && !loud) { loud = true; Sounds.Now?.Play("inkslash", pos, .35f + .65f * Mathf.InverseLerp(4, 14, speed)); } else if (speed < 3.5f) loud = false;
            Dye(force); for (int i = 1; i <= 5; i++) { float k = i / 5f; var p = Vector3.Lerp(lastPos, pos, k); var q = Quaternion.Slerp(lastRot, rot, k); Lay(mine, p + q * Vector3.Lerp(sword.hilt, sword.tip, Mathf.Lerp(.42f, .12f, Mathf.Lerp(forced, force, k))), p + q * sword.tip, Time.time - dt * (1 - k), bright * (Game.Now && Game.Now.magic && Game.Now.magic.OnBlade > 0 ? .30f : 1) * Mathf.Lerp(.5f, 1.05f, Mathf.Lerp(forced, force, k))); } forced = force;
            for (float n = dt * bright * (force * 60 + heat * 90) + Random.value; n > 1; n--) Add(Vector3.Lerp(pos + rot * sword.hilt, now, Random.Range(.45f, 1)) + Random.insideUnitSphere * .01f, (now - past) / dt * Random.Range(.12f, .40f) + Random.insideUnitSphere * .6f, heat > .25f ? C(3.1f, 1.1f, .2f) : Dim(mine.body, 1.4f), Random.Range(.25f, .6f), Random.Range(.002f, .004f), Glow, true);
        }
        else forced = mine.count = 0; lastPos = pos; lastRot = rot; started = true;
    }
    public bool Bare; public Color BladeGlow => mine.body; public Color BladeDeep => mine.edge; public bool Flashes => flashes;
    void Dye(float force)
    {
        Color a = MetalGlow[2], b = MetalDeep[2]; if (sword.Data is { mix: not null } d) { float all = 0; Color p = Color.clear, q = Color.clear; for (int i = 0; i < 4; i++) { all += d.mix[i]; p += MetalGlow[i] * d.mix[i]; q += MetalDeep[i] * d.mix[i]; } if (all > 0) { a = p / all; b = q / all; } }
        float rough = .18f; int mix = Game.Now && Game.Now.magic ? Game.Now.magic.OnBlade : 0; if (mix > 0) { var e = Elements.All[mix]; a = Dim(Color.Lerp(e.core, e.edge, .62f), 1.9f); b = Dim(e.edge, .6f); rough = .6f; } float hot = Mathf.Clamp01(heat * 1.1f); mine.body = Color.Lerp(a, Gold, hot * .85f); mine.edge = Color.Lerp(b, Dull, hot); mine.rough = rough; mine.cover = .10f + .10f * force; mine.life = Mathf.Lerp(.13f, .24f, force);
    }

    Feel Touched(Vector3 at, out Hittable what)
    {
        what = null; foreach (var h in Hittable.All) if (h && h.Where == at) { what = h; break; } if (what is Enemy e) return e.frozen > 0 ? Ice : e.Bleeds ? Meat : e.kind.name switch { "Skeleton" => Bone, "Goblin" => Oak, "Bandit" => Cloth, "Wizard" => Ice, _ => Plate }; return what switch { Dragon => Scale, Cuttable => Straw, Spell => Air, _ => Rock };
    }
    void Swung(Hit hit, Vector3 at, Vector3 way) { fromSword = true; Land(hit, at, way); fromSword = false; }
    bool Perfect(Vector3 way) { if (!fromSword || way.magnitude < 7.5f || !sword.Body) return false; var q = sword.Body.rotation; float off = Vector3.Angle(Vector3.ProjectOnPlane(way, q * Vector3.up), q * Vector3.right); return Mathf.Min(off, 180 - off) < 14; }

    void Show(Hit hit, Vector3 at, Vector3 way, float force)
    {
        var f = Touched(at, out var what); var go = way.sqrMagnitude > .01f ? way.normalized : Vector3.down; bool cut = hit == Hit.Cut, stab = hit == Hit.Stab, gash = hit == Hit.Gash || stab, clang = hit == Hit.Clang, perfect = cut && Perfect(way); float weigh = force * Mathf.Sqrt(sword.Heft); var eye = Camera.main.transform.position;
        if (clang && !fromSword && !what) { if (Mathf.Abs(way.magnitude - 5) < .05f) { Cross(at, way); return; } f = Shield; } if (clang && what is Enemy foe) { if (Time.time < crossed + .12f) return; f = Shield; var hand = foe.rig.handR.position; if (foe.Now is Enemy.State.Winding or Enemy.State.Striking or Enemy.State.Reeling && PlayerBody.Closest(at, at, hand, hand + foe.rig.Weapon * foe.Blades, out _) < .07f) { Cross(at, foe.rig.Weapon); return; } var n = foe.transform.forward; if (foe.rig.shield && (foe.rig.shield.position - at).magnitude < .5f) Put(true, Ripple, at + n * .05f, Vector3.Cross(Vector3.up, n).normalized * .42f, Vector3.up * .42f, Gold, C(.9f, .30f, .04f), 0, .42f, 1.25f, true); }
        if (!Bare && Blink(.2f)) { Add(at, go * (cut ? .20f : gash ? .13f : .11f) * (.8f + .5f * force), cut || gash ? C(2.8f, 1.9f, 1.0f, .95f) : clang ? C(2.6f, 2.0f, 1.2f, .9f) : C(1.0f, 1.0f, 1.1f, .6f), .075f, perfect ? .10f : .065f, Flash); if (gash && !stab) Add(at, go * 60, C(3.0f, 2.6f, 2.0f), Tuning.SlashLife * .8f, .006f, Slash); if (cut) { Add(at, go * 60, C(1.0f, 1.2f, 1.7f), Tuning.SlashLife, .014f, Slash); Add(at, go * 60, C(3.2f, 3.0f, 2.6f), Tuning.SlashLife * .7f, .006f, Slash); } }
        if (stab) { Hoop(at, eye - at, .035f, wet ? C(2.2f, .25f, .16f) : C(3, 1.7f, .6f), .26f, 4.2f, true); for (int i = 0; i < 22; i++) Add(at, -go * Random.Range(1.2f, 4.5f) + Random.insideUnitSphere * .9f + Vector3.up * .5f, wet ? Blood : Color.Lerp(Ember, Gold, Random.value), Random.Range(.4f, .9f), Random.Range(.004f, .009f), wet ? Drop : Glow, true); } else if ((cut || gash) && !Bare) Face(Seam, at, go, (cut ? .44f : .26f) * (.75f + .5f * force), cut ? .050f : .034f, wet ? C(2.4f, .22f, .16f) : Color.Lerp(Ember, Gold, .4f), wet ? C(1.1f, .04f, .03f) : Ember, 0, cut ? .40f : .30f, 1.12f, true); if (perfect) { Face(Rune, at - go * .02f, Vector3.right, .30f, .30f, Gold, Ember, 0, .46f, 1.2f, true); heat = 1.4f; }
        if (wet && (cut || gash)) Bleed(at, way, cut ? 1 : .7f); if (clang && what is Enemy plate) { var n = plate.Facet; var along = Vector3.ProjectOnPlane(way, n); along = along.sqrMagnitude > .01f ? along.normalized : Vector3.up; for (int i = 0; i < 26; i++) Add(at + along * Random.Range(-.03f, .05f), along * Random.Range(3f, 9) + n * Random.Range(.3f, 2.2f) + Random.insideUnitSphere * .8f, Color.Lerp(C(3.4f, 1.3f, .2f), C(3.6f, 2.9f, 1.8f), Random.value), Random.Range(.2f, .6f), Random.Range(.003f, .006f), Glow, true); }
        if ((cut || gash) && !Bare) Rend(at, go, force, perfect, what is Enemy m_ ? m_ : null); if (clang) { Hoop(at, eye - at, .05f, C(2.6f, 1.7f, .7f), .13f, 3.0f, true); for (int i = 0; i < 5; i++) Add(at, Random.onUnitSphere * .3f - go * .4f, C(.42f, .36f, .30f, .22f), Random.Range(.25f, .5f), Random.Range(.05f, .10f), Smoke); } else if (hit == Hit.Bash) Hoop(at, go, .07f, C(.62f, .66f, .75f), .20f, 3.4f, true);
        int sparks = hit == Hit.Bash ? f.sparks / 3 : cut ? f.sparks : f.sparks * 3 / 4; for (int i = 0; i < sparks; i++) Add(at + Random.insideUnitSphere * .02f, go * (cut || gash ? 1 : -.45f) * Random.Range(1.5f, 4 + 5 * force) + Random.insideUnitSphere * (cut ? 1.3f : 2.6f) + Vector3.up * Random.Range(.2f, 1.6f), Color.Lerp(C(3.2f, 1.0f, .16f), C(3.4f, 2.2f, .9f), Random.value), Random.Range(.3f, .9f), Random.Range(.0025f, .006f), Glow, true);
        Chips(f, at, go * (cut || gash ? .7f : -.35f), cut ? 1 : gash ? .5f : hit == Hit.Bash ? .8f : .6f, force); if (gash) for (int i = 0; i < f.drops / 2; i++) Drip(at, go * Random.Range(.5f, 2) + Random.insideUnitSphere * .6f);
        if (cut) { openDrops = perfect ? f.drops * 2 : f.drops; opening = perfect ? 46 : 30; } if (weigh > .8f && what is not Spell && at.y < 2) Ground(at, .28f + .3f * weigh, f.puff.a > 0 ? f.puff : Dirt, 7);
    }
    void Rend(Vector3 at, Vector3 go, float force, bool perfect, Enemy foe)
    {
        var eye = (Camera.main.transform.position - at).normalized; var blade = Vector3.ProjectOnPlane(sword.Drawn.Item2 * Vector3.up, go).normalized; var magic = Game.Now ? Game.Now.magic : null; int mix = magic ? magic.OnBlade : 0; var hot = mix > 0 ? Elements.All[mix].core * 3 : wet ? C(2.6f, .30f, .20f) : C(3.4f, 1.5f, .35f); hot.a = 1; float big = .7f + .6f * force + (perfect ? .3f : 0);
        if (Blink(.14f)) for (int i = -1; i < 2; i++) { var d = (go + blade * (i * .16f)).normalized; Add(at + blade * (i * .035f) - go * .05f, d * (.34f - .10f * Mathf.Abs(i)) * big, i == 0 ? C(3.4f, 3.1f, 2.7f, .95f) : hot, .085f + .02f * i, i == 0 ? .050f : .030f, Flash); }
        int fan = (int)(30 * big); for (int i = 0; i < fan; i++) { float u = Random.value, spread = Random.Range(-1f, 1); var d = (go * Mathf.Lerp(1, .55f, Mathf.Abs(spread)) + blade * (spread * .55f) + eye * Random.Range(-.05f, .32f)).normalized; Add(at + blade * (spread * .10f), d * Mathf.Lerp(2.2f, 8.5f + 5 * force, u * u) + Vector3.up * Random.Range(0, .8f), wet && Random.value < .55f ? Blood : Color.Lerp(hot, C(3.6f, 2.9f, 1.8f), Random.value * .6f), Random.Range(.22f, .75f), Mathf.Lerp(.007f, .003f, u), wet && Random.value < .55f ? Drop : Glow, true); }
        for (int i = 0; i < 7 * big; i++) { float t = Random.value; Add(at + go * (t * .16f) + blade * Random.Range(-.08f, .08f), go * Mathf.Lerp(.5f, 2.4f, t) + Random.insideUnitSphere * .25f, wet ? C(.26f, .012f, .010f, .30f) : C(.50f, .42f, .36f, .20f), Random.Range(.30f, .60f), Random.Range(.05f, .13f) * big, Smoke); }
        if (mix > 0) { Break(mix, at, go * 1.1f, 22, 3.4f, .20f); } if (mix > 0 && foe && magic) magic.Strike(mix, at, .35f + .2f * force);
    }
    public void Punch(Vector3 at, Vector3 v, float hard, bool blocked)
    {
        var go = v.normalized; var eye = (Camera.main.transform.position - at).normalized; float big = .6f + .7f * hard; if (Blink(.14f)) Add(at - go * .04f, go * .16f * big, C(2.6f, 2.3f, 1.9f, .9f), .08f, .07f * big, Flash); Hoop(at, -go + eye * .4f, .06f * big, blocked ? C(2.4f, 1.6f, .7f) : C(1.0f, .92f, .82f), .20f, 3.6f, true);
        for (int i = 0; i < 16 * big; i++) { var d = (Random.onUnitSphere + go * .5f - go * Mathf.Min(0, Vector3.Dot(Random.onUnitSphere, go))).normalized; Add(at, d * Random.Range(1.2f, 4.5f) * big, blocked ? C(3.2f, 1.6f, .4f) : C(1.5f, 1.3f, 1.1f), Random.Range(.18f, .45f), Random.Range(.003f, .006f), Glow, true); if (i % 3 == 0) Add(at, d * Random.Range(.3f, 1.3f), C(.52f, .46f, .40f, .24f), Random.Range(.3f, .6f), Random.Range(.05f, .11f) * big, Smoke); }
    }
    void Chips(Feel f, Vector3 at, Vector3 go, float much, float force)
    {
        for (int i = 0; i < f.chips * much; i++) { bool one = Random.value < .6f; Add(at + Random.insideUnitSphere * .03f, go * Random.Range(.8f, 3 + 3 * force) + Random.insideUnitSphere * 1.6f + Vector3.up * Random.Range(.3f, 1.8f), one ? f.chip : f.other, Random.Range(.7f, 1.5f), f.size * Random.Range(.5f, 1.3f), Shard, true); var b = bits[last]; b.wide = f.wide; b.hot = Random.value < f.hot; bits[last] = b; }
        if (f.puff.a > 0) for (int i = 0; i < 5 * much; i++) Add(at + Random.insideUnitSphere * .05f, go * Random.Range(.2f, 1.2f) + Random.insideUnitSphere * .5f, f.puff, Random.Range(.45f, .9f), Random.Range(.05f, .12f), Smoke);
    }
    public void Bleed(Vector3 at, Vector3 way, float much)
    {
        var go = way.sqrMagnitude > .01f ? way.normalized : Vector3.down; float fast = Mathf.Clamp(way.magnitude, 1.5f, 11); for (int i = 0; i < 34 * much; i++) { float one = Random.value; Add(at + Random.insideUnitSphere * .025f, go * (fast * Mathf.Lerp(.12f, .62f, one * one)) + Random.insideUnitSphere * (.5f + .06f * fast) + Vector3.up * Random.Range(.1f, 1.3f), Blood, Random.Range(.9f, 1.7f), Mathf.Lerp(.010f, .003f, one), Drop, true); }
        if (much > .5f) for (int i = 0; i < 4 * much; i++) Add(at, go * Random.Range(.4f, 1.8f) + Random.insideUnitSphere * .4f, C(.22f, .008f, .006f, .34f), Random.Range(.25f, .5f), Random.Range(.04f, .09f), Smoke);
    }
    public void Trickle(Vector3 at) => Add(at, Vector3.down * .2f + Random.insideUnitSphere * .25f, Blood, Random.Range(.7f, 1.2f), Random.Range(.004f, .009f), Drop, true);
    void Drip(Vector3 at, Vector3 v) => Add(at, v + Vector3.up * .6f, C(3.2f, 1.1f, .14f), Random.Range(1.6f, 3), Random.Range(.006f, .013f), Molten, true);
    void Ground(Vector3 at, float wide, Color dust, int puffs)
    {
        var p = new Vector3(at.x, Mathf.Min(at.y, 0), at.z); dust.a = 1; Floor(Ring, p, wide, Dim(dust, .7f), Dim(dust, .35f), 1, .50f, 2.6f); dust.a = .19f; for (int i = 0; i < puffs; i++) { float a = (i + Random.value) * 6.283f / puffs; var d = new Vector3(Mathf.Cos(a), .12f, Mathf.Sin(a)); Add(p + d * wide * .7f + Vector3.up * .05f, d * Random.Range(1.1f, 2.4f), dust, Random.Range(.5f, 1), Random.Range(.12f, .26f), Smoke); }
    }

    void Cross(Vector3 at, Vector3 way)
    {
        var n = (Camera.main.transform.position - at).normalized; var own = sword.Drawn.Item2 * Vector3.up; var other = way.sqrMagnitude > .01f ? way.normalized : Vector3.right; heat = 1.2f; crossed = Time.time;
        if (Blink(.3f)) { Add(at, own * .24f, C(3, 2.7f, 2.0f, .95f), .09f, .10f, Flash); Add(at, other * .24f, C(3, 2.4f, 1.4f, .95f), .09f, .08f, Flash); } Hoop(at, n, .09f, C(3.0f, 2.2f, 1.1f), .20f, 4.2f, true); Hoop(at, n, .06f, C(1.9f, .8f, .2f), .34f, 7, true);
        for (int i = -6; i <= 7; i++) { int k = i > 0 ? i - 4 : i + 3; Add(at + (i > 0 ? own : other) * (k * .055f), Vector3.zero, Color.Lerp(White, Gold, Mathf.Abs(k) / 3f), .10f + .05f * (3 - Mathf.Abs(k)), .012f, Glow); }
        var up = Vector3.Cross(own, other); up = up.sqrMagnitude > .01f ? up.normalized : n; var mid = (Vector3.up * .7f + n * .5f).normalized; for (int i = 0; i < 44; i++) { var d = Quaternion.AngleAxis(Random.Range(-80f, 80f), up) * mid; Add(at + Random.insideUnitSphere * .015f, d * Random.Range(2.5f, 8.5f) + Random.insideUnitSphere * .5f, Color.Lerp(C(3.3f, 1.2f, .2f), C(3.6f, 2.9f, 1.7f), Random.value), Random.Range(.25f, .8f), Random.Range(.003f, .006f), Glow, true); }
        for (int i = 0; i < 4; i++) Drip(at, Random.insideUnitSphere * 1.5f); Words.Pop("Parry", at, Style.Crit); Sounds.Now?.Play("parry", at);
    }

    public void Slam(Vector3 at, float force, bool hot)
    {
        if (Time.time < slamAt + .12f) return; slamAt = Time.time; at.y = Mathf.Min(at.y, 0); Floor(Crack, at, .55f * force, hot ? C(3.0f, .85f, .10f) : C(.55f, .50f, .46f), Soot, 7 + (int)(2 * force), hot ? 3.6f : 2.6f, 1, hot ? 5 : 0); Ground(at, .40f * force, Dirt, (int)(10 + 5 * force)); if (hot) Floor(Ring, at, .30f * force, flashes ? Gold : Dim(Gold, .4f), Ember, .2f, .28f, 3.4f);
        for (int i = 0; i < 12 * force; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) * 1.6f + .4f; Add(at + Flat(d) * .2f * force + Vector3.up * .05f, d * Random.Range(1.2f, 3.4f), i % 3 == 0 ? Rock.other : Rock.chip, Random.Range(.7f, 1.4f), Random.Range(.010f, .026f) * Mathf.Sqrt(force), Shard, true); if (i % 2 == 0) Add(at + Vector3.up * .03f, d * Random.Range(2f, 5), hot ? C(3.2f, 1.3f, .25f) : C(2.2f, 1.7f, 1.0f), Random.Range(.3f, .7f), .004f, Glow, true); }
        if (hot) for (int i = 0; i < 5 * force; i++) Drip(at + Vector3.up * .05f, Random.insideUnitSphere * 2 + Vector3.up * 1.4f); Sounds.Now?.Play("slam", at, Mathf.Clamp01(.4f * force));
    }
    public void Stomp(Vector3 at, float force) { at.y = 0; Ground(at, .32f + .5f * force, Dirt, 6 + (int)(10 * force)); for (int i = 0; i < 14 * force; i++) { var q = Random.insideUnitCircle * 1.6f; Add(at + new Vector3(q.x, .02f, q.y), new Vector3(q.x * .3f, Random.Range(.8f, 2.4f) * Mathf.Sqrt(force), q.y * .3f), Rock.chip, Random.Range(.5f, .9f), Random.Range(.006f, .016f), Shard, true); } }
    public void Gust(Vector3 at, Vector3 way, float force)
    {
        at.y = Mathf.Min(at.y, 0); Floor(Ring, at, .5f * force, C(.30f, .30f, .33f), C(.16f, .16f, .18f), 1, .6f, 2.8f); way = Flat(way); for (int i = 0; i < 12 * force; i++) { var q = Random.insideUnitCircle.normalized; var d = new Vector3(q.x, .08f, q.y); Add(at + d * Random.Range(.3f, .8f) * force + Vector3.up * .08f, d * Random.Range(1.6f, 3.6f) + way * .5f, C(.34f, .33f, .34f, .17f), Random.Range(.6f, 1.1f), Random.Range(.10f, .22f), Smoke); if (i % 3 == 0) Add(at + d * .5f + Vector3.up * .05f, d * Random.Range(2f, 4) + Vector3.up * Random.Range(.5f, 1.6f), C(.75f, .45f, .52f), Random.Range(.8f, 1.6f), .012f, Shard, true); }
    }
    public void Snap(Vector3 at, Vector3 way)
    {
        way = way.sqrMagnitude > .01f ? way.normalized : Vector3.forward; if (Blink(.3f)) Add(at, Vector3.up * .26f, C(2.8f, 2.4f, 1.8f, .9f), .09f, .11f, Flash); Hoop(at, way, .16f, C(1.9f, 1.5f, 1.0f), .22f, 3.6f); for (int i = 0; i < 22; i++) Add(at + Random.insideUnitSphere * .15f, way * Random.Range(1f, 4) + Random.insideUnitSphere * 3, C(3.1f, 1.3f, .25f), Random.Range(.25f, .6f), .004f, Glow, true); Sounds.Now?.Play("snap", at);
    }

    void See(float dt)
    {
        for (int i = foes.Count - 1; i >= 0; i--) if (!foes[i].e || !foes[i].e.Alive) foes.RemoveAt(i); if (!rounds) return;
        foreach (var e in rounds.Alive) if (e && e.Alive && Tones.TryGetValue(e.kind.name, out var tone))
        {
            Watch w = null; foreach (var f in foes) if (f.e == e) w = f; if (w == null) { foes.Add(w = new() { e = e, fresh = true, was = e.Now }); e.Fell += Finish; }
            float scale = e.transform.lossyScale.y; Vector3 hand = e.rig.handR.position, tip = hand + e.rig.Weapon * e.Blades, v = w.fresh ? Vector3.zero : (tip - w.tip) / dt; if (w.fresh) { w.hand = hand; w.tip = tip; w.fresh = false; } if (e.Now != w.was) { Turn(w, tone, tip, v); w.was = e.Now; w.since = 0; } w.since += dt; bool casts = e.kind.name == "Wizard" && e.Brew > 0;
            if (e.Now == Enemy.State.Winding) { var l = e.transform.InverseTransformPoint(tip) * scale; w.side = Mathf.Lerp(w.side, Mathf.Clamp01((Mathf.Abs(l.x) - .30f) / .35f), 1 - Mathf.Exp(-dt * 12)); if (casts) Conjure(w, dt); else { Warn(w); Brew(w, tone, hand, tip, dt); } }
            if (w.trail is { used: false }) w.trail = null;
            if (e.Now == Enemy.State.Striking && !casts)
            {
                if (v.magnitude is > 3 and < 60) { w.trail ??= Take(tone.body, tone.edge, tone.rough, tone.cover, .16f + .10f * tone.heavy); float hot = Mathf.InverseLerp(3, 9, v.magnitude) * (.7f + .4f * tone.heavy); for (int k = 1; k <= 4; k++) { float t = k / 4f; Vector3 h = Vector3.Lerp(w.hand, hand, t), d = Vector3.Slerp(w.tip - w.hand, tip - hand, t); Lay(w.trail, h + d * .35f, h + d, Time.time - dt * (1 - t), hot); } }
                if (Random.value < dt * 45) { var p = Vector3.Lerp(hand, tip, Random.Range(.5f, 1)); switch (e.kind.name) { case "Skeleton": Add(p, v * .10f, C(.12f, .52f, .48f, .20f), .55f, .07f, Smoke); break; case "Goblin": Add(p, v * .12f, C(.30f, .30f, .14f, .32f), .6f, .08f, Smoke); break; case "HauntedArmor": Add(p, v * .10f, C(.045f, .038f, .036f, .40f), .8f, .10f, Smoke); Add(p, v * .25f + Random.insideUnitSphere, C(3.1f, .9f, .12f), .5f, .004f, Glow, true); break; } }
            }
            if (e.Now == Enemy.State.Reeling && Random.value < dt * 16) { var q = Random.insideUnitCircle.normalized * .34f * scale; Add(e.transform.position + new Vector3(q.x, .05f, q.y), Vector3.up * Random.Range(.8f, 1.7f), Gold, .7f, .0035f, Glow); }
            w.hand = hand; w.tip = tip;
        }
    }
    void Turn(Watch w, Tone tone, Vector3 tip, Vector3 v)
    {
        var e = w.e; float scale = e.transform.lossyScale.y; if (e.Now == Enemy.State.Winding) { w.side = .5f; w.glint = 0; }
        if (w.was != Enemy.State.Striking || e.Now != Enemy.State.Recovering || Time.time < hurtAt + .3f) return; float low = tip.y - e.transform.position.y; var at = new Vector3(tip.x, e.transform.position.y, tip.z) + Vector3.ClampMagnitude(Flat(v) * .02f, .25f);
        if (w.side < .5f && low < 1.0f) { if (tone.heavy > .8f) Slam(at, .75f + .35f * tone.heavy * scale, e.kind.name == "HauntedArmor"); else Ground(at, .22f, Dirt, 6); } else if (tone.heavy > .8f) Ground(e.transform.position + e.transform.forward * .9f, .45f, Dirt, 9);
    }
    static float Ripe(Watch w) => w.e.Nearing;
    void Loosed(Enemy e, int side) => Launched(e.Brew > 0 ? e.Brew : Elements.Fire, e.CastHand, player.Head - e.CastHand, 1, true);
    void Warn(Watch w)
    {
        var e = w.e; if (!e || e.Now != Enemy.State.Winding || e.kind.name == "Wizard" && e.Brew > 0) return; var tone = Tones[e.kind.name]; float k = Ripe(w); Vector3 hand = e.rig.handR.position, tip = hand + e.rig.Weapon * e.Blades; Incoming(ref w.arc, tip, e.Chest, player.Head + Vector3.down * .30f + Flat(e.Chest - player.Head).normalized * .42f, tone.light, k, .030f + .022f * tone.heavy); Cue(tip, k, .20f + .08f * tone.heavy);
    }
    void Incoming(ref Ribbon arc, Vector3 from, Vector3 pivot, Vector3 to, Color c, float k, float wide)
    {
        if (arc is { used: false }) arc = null; if (k < Tuning.ArcFrom) return; arc ??= Take(c, Dim(c, .4f), .35f, 0, .5f, true); if (arc == null) return; var out0 = from - pivot; out0.y = Mathf.Max(out0.y, .25f); var bend = (from + to) / 2 + out0.normalized * (.42f * (to - from).magnitude); float reach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Tuning.ArcFrom, .9f, k)), hot = .35f + .65f * k * k; arc.count = 0; arc.run = 0; arc.body = Color.Lerp(Dim(c, .6f), Color.Lerp(c, White, .15f), k * k);
        for (int i = 0; i <= 15; i++) { float s = i / 15f, t = s * reach; Lay(arc, Vector3.Lerp(Vector3.Lerp(from, bend, t), Vector3.Lerp(bend, to, t), t), new(wide * (1 - .75f * t), 0, 0), Time.time - arc.life * (1 - s) * .92f, hot); }
    }
    void Cue(Vector3 at, float k, float wide)
    {
        if (k < Tuning.ParryFrom) return; float left = Mathf.InverseLerp(1, Tuning.ParryFrom, k); var look = (Camera.main.transform.position - at).normalized; var x = Vector3.Cross(Vector3.up, look).normalized * Mathf.Lerp(.035f, wide, left); Stamp(false, Ring, at + look * .05f, x, Vector3.Cross(look, x), .25f, 0, flashes ? Color.Lerp(White, Gold, left) : Dim(Gold, .5f), Ember, .1f);
    }
    void Brew(Watch w, Tone tone, Vector3 hand, Vector3 tip, float dt)
    {
        float k = Ripe(w); if (Random.value < dt * (14 + 46 * tone.heavy) * (k < .85f ? 1 : 0)) { var d = Random.onUnitSphere * Random.Range(.22f, .42f); Add(Vector3.Lerp(hand, tip, Random.Range(.55f, 1)) + d, d * -3.2f, tone.light, .30f, .004f, Glow); }
        float to = Mathf.InverseLerp(.30f, .62f, k); if (to <= 0 || w.glint >= 1) return; for (float g = w.glint; g < to; g += .12f) Add(Vector3.Lerp(hand, tip, Mathf.Lerp(.25f, 1, g)), (tip - hand).normalized * .03f, tone.light, .12f, .010f, Glow); w.glint = to; if (to < 1) return;
        if (Blink(.3f)) Add(tip, Vector3.up * (.10f + .10f * tone.heavy), Color.Lerp(tone.light, White, .4f), .16f, .05f + .05f * tone.heavy, Flash); else Add(tip, Vector3.up * .02f, tone.light, .3f, .02f, Glow); Sounds.Now?.Play("tell", tip, .4f + .4f * tone.heavy);
    }
    void Conjure(Watch w, float dt)
    {
        var e = w.e; float k = Ripe(w); var at = e.CastHand; var n = (player.Head - at).normalized; var x = Vector3.Cross(Vector3.up, n).normalized * Mathf.Lerp(.10f, .34f, Mathf.Sqrt(k)); var c = Dim(Violet, .5f + .7f * k); signs.Quad(at + n * .12f, x, Vector3.Cross(n, x), Sigil, Mathf.Lerp(.05f, .78f, k), 0, c, e.Brew > 0 ? Dim(Color.Lerp(Elements.All[e.Brew].core, Elements.All[e.Brew].edge, .35f), 2.4f) : C(2.2f, 1.7f, 2.9f), e.castSide == 0 ? 3 : 4); if (Random.value < dt * 60) { var d = Random.onUnitSphere * Random.Range(.25f, .5f); Add(at + d, d * -2.8f + Vector3.Cross(d, n) * 3, Dim(Violet, 1.2f), .32f, .004f, Glow); }
    }

    void Finish(Enemy e)
    {
        if (!Tones.TryGetValue(e.kind.name, out var tone)) return; var at = e.Chest; var floor = e.transform.position; if (Blink(.4f)) Add(at, Vector3.up * .34f, Color.Lerp(tone.light, White, .35f), .12f, .20f, Flash); for (int i = 0; i < 9; i++) Add(at + Random.insideUnitSphere * .22f, Random.insideUnitSphere * .5f + Vector3.up * Random.Range(.3f, .9f), new Color(tone.light.r * .16f, tone.light.g * .16f, tone.light.b * .16f, .22f), Random.Range(.5f, 1.1f), Random.Range(.12f, .26f), Smoke);
        for (int i = 0; i < 12; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Add(at + d * .15f, d * Random.Range(1.2f, 2.6f), Color.Lerp(tone.light, Gold, .25f), Random.Range(1.5f, 2.1f), .008f, Soul); }
        switch (e.kind.name)
        {
            case "Skeleton": Chips(Bone, at, Vector3.up * .4f, 1.2f, .3f); for (int i = 0; i < 12; i++) Add(at + Random.insideUnitSphere * .3f, Vector3.up * Random.Range(.4f, 1.6f) + Random.insideUnitSphere * .4f, C(.10f, .46f, .42f, .26f), Random.Range(.6f, 1.2f), Random.Range(.10f, .2f), Smoke); break;
            case "Goblin": Chips(Oak, at, Vector3.up * .5f, 1.5f, .3f); Ground(floor, .30f, C(.26f, .28f, .13f, .3f), 9); break;
            case "Bandit": Chips(Cloth, at, Vector3.up * .3f, 2, .2f); Ground(floor, .30f, Dirt, 8); break;
            case "HauntedArmor": for (int i = 0; i < 16; i++) Add(at + Random.insideUnitSphere * .28f, Vector3.up * Random.Range(1f, 3.2f) + Random.insideUnitSphere * .7f, C(1.6f, .75f, .2f), Random.Range(.5f, .9f), Random.Range(.12f, .26f), Flame); for (int i = 0; i < 8; i++) Add(at + Random.insideUnitSphere * .2f, Vector3.up * Random.Range(.8f, 1.8f), C(.03f, .026f, .025f, .45f), 1.5f, .24f, Smoke); Chips(Plate, at, Vector3.up * .4f, 1.4f, .5f); Floor(Scorch, floor, .55f, Ember, Soot, .9f, 4, 1, 6); break;
            case "Knight": Face(Rune, at, Vector3.right, .42f, .42f, Gold, Ember, 0, .8f, 1.3f); Floor(Ring, floor, .35f, Gold, Ember, .2f, .5f, 3.2f); Chips(Plate, at, Vector3.up * .5f, 1.6f, .5f); break;
            case "Wizard": Face(Sigil, at, Vector3.right, .50f, .50f, Violet, C(1.6f, 2.0f, 3.0f), 5, .6f, .35f); Chips(Ice, at, Vector3.up * .3f, 1.6f, .6f); for (int i = 0; i < 24; i++) { var d = Random.onUnitSphere; Add(at + d * .7f, d * -2.4f, Violet, .30f, .006f, Glow); } break;
        }
    }

    void Boss(float dt)
    {
        var d = Game.Now ? Game.Now.Boss : null; if (!d || !d.Alive) { boss = null; return; } if (boss == null || boss.d != d) Meet(d); var b = boss; var root = d.transform; bool falling = d.Now == Dragon.State.Landing;
        for (int i = 0; i < b.limbs.Length; i++) if (b.limbs[i])
        {
            var p = b.limbs[i].position; var v = b.fresh ? Vector3.zero : (p - b.at[i]) / dt; var was = b.v[i]; b.at[i] = p; b.v[i] = v; b.rest[i] -= dt; float fast = v.magnitude; if (falling && i < 6 || fast > 60) continue;
            if (i < 2) { if (d.Now != Dragon.State.Clawing && (int)d.Now != 9) continue; if (fast > 4.5f && p.y < 4) Rake(b, i, p, v, dt); if (was.y < -2.5f && v.y > -1 && p.y < .8f && b.rest[i] < 0) { b.rest[i] = .5f; Slam(p + root.forward * .3f, 1.6f, true); } }
            else if (i < 6) { if (fast > 4 && p.y < 1.7f) for (float n = dt * Mathf.Min(fast, 12) * 7 + Random.value; n > 1; n--) { var q = new Vector3(p.x, .08f, p.z) + Random.insideUnitSphere * .35f; q.y = Mathf.Abs(q.y); Add(q, Flat(v) * Random.Range(.15f, .45f) + Vector3.up * Random.Range(.4f, 2), C(.36f, .33f, .31f, .26f), Random.Range(.6f, 1.2f), Random.Range(.14f, .34f), Smoke); if (Random.value < .5f) Add(q, Flat(v) * Random.Range(.3f, .7f) + Vector3.up * Random.Range(1f, 3), Rock.chip, 1, Random.Range(.010f, .024f), Shard, true); } }
            else if (i < 8 && d.Now <= Dragon.State.Dead && v.y < -4.5f && b.rest[i] < 0 && root.position.y < 7) { b.rest[i] = .45f; Gust(new(p.x, 0, p.z), v, 1.5f); }
        }
        var mouth = b.jaw && b.neck ? b.jaw.position + (b.jaw.position - b.neck.position).normalized * (.45f * Tuning.DragonSize) : d.HeadAt; float bite = Flat(b.v[8]).magnitude; if (d.Now != b.was) { b.was = d.Now; b.beat = b.fast = 0; b.snapped = false; if (d.Now == Dragon.State.Stunned) { Floor(Ring, root.position + root.forward * (2.5f * Tuning.DragonSize), 1, Gold, Ember, .3f, .7f, 4.5f); Ground(root.position + root.forward * (2.8f * Tuning.DragonSize), 1.5f, Dirt, 20); } } b.beat += dt; b.fast = Mathf.Max(b.fast, bite); b.fresh = false;
        if (d.Now == Dragon.State.Biting && !b.snapped && b.fast > 3 && bite < b.fast * .35f) { b.snapped = true; Snap(mouth, root.forward); }
        if (d.Now == Dragon.State.Rearing) { float k = Mathf.Clamp01(b.beat / 1.05f); var from = Due switch { Dragon.State.Clawing => b.at[b.at[0].y > b.at[1].y ? 0 : 1], Dragon.State.Slamming => (b.at[0] + b.at[1]) / 2, Dragon.State.Sweeping => b.at[5], Dragon.State.Buffeting or Dragon.State.Hopping => b.at[b.at[6].y > b.at[7].y ? 6 : 7], _ => mouth }; if (Due is Dragon.State.Biting or Dragon.State.Clawing or Dragon.State.Slamming or Dragon.State.Sweeping) Incoming(ref b.arc, from, d.Heart, player.Head + Vector3.down * .30f + Flat(d.Heart - player.Head).normalized * .6f, C(2.9f, .95f, .22f), k, .10f); Cue(from, k, .75f); if (Random.value < dt * 90) { var o = Random.onUnitSphere * Random.Range(.4f, .9f); Add(from + o, o * -2.6f, Color.Lerp(Ember, Gold, Random.value), .34f, .009f, Glow); } if (Random.value < dt * 70) { var o = Random.onUnitSphere * Random.Range(.4f, .9f); Add(mouth + o, o * -2.6f, Color.Lerp(Ember, Gold, Random.value), .34f, .007f, Glow); } }
        if (d.Now == Dragon.State.Stunned && Mathf.Repeat(b.beat, .9f) < dt) Floor(Ring, Flat(d.HeadAt), .35f, Dim(Gold, .7f), Ember, .2f, .8f, 3);
    }
    void Meet(Dragon d)
    {
        var all = d.GetComponent<Garment>().skin.bones; Transform B(string n) { foreach (var t in all) if (t && t.name == n) return t; return null; } boss = new() { d = d, was = d.Now, fresh = true, jaw = B("Jaw"), neck = B("Neck4"), limbs = new[] { B("RightForeFoot"), B("LeftForeFoot"), B("Tail3"), B("Tail4"), B("Tail5"), B("Tail6"), B("RightWingTip"), B("LeftWingTip"), B("Head") } }; int n = boss.limbs.Length; boss.at = new Vector3[n]; boss.v = new Vector3[n]; boss.rest = new float[n]; d.Did += Heard;
    }
    void Heard(string what, Vector3 at)
    {
        switch (what)
        {
            case "land": Slam(at, 3.2f, true); Gust(at, Vector3.zero, 2.5f); break; case "slam": Slam(at, 1.8f, true); break; case "gust": Gust(at, Vector3.zero, 2.2f); break; case "fall": Ground(Flat(at), 1, Dirt, 14); break; case "die": Fallen(at); break;
            case "bite" or "snap": if (boss is { snapped: false }) { boss.snapped = true; Snap(at, boss.d.transform.forward); } break;
        }
    }
    void Rake(Drake b, int side, Vector3 p, Vector3 v, float dt)
    {
        var f = b.d.transform; var across = Vector3.Cross(v.normalized, f.right).normalized; if (across == Vector3.zero) across = Vector3.up; float hot = .7f * Mathf.InverseLerp(4, 10, v.magnitude);
        for (int i = 0; i < 3; i++) { int k = side * 3 + i; if (b.rakes[k] is { used: false }) b.rakes[k] = null; b.rakes[k] ??= Take(Claws.body, Claws.edge, Claws.rough, Claws.cover, .30f); for (int s = 1; s <= 3; s++) { var q = p - v * (dt * (1 - s / 3f)) + f.right * ((i - 1) * .26f * Tuning.DragonSize) + f.forward * (.25f * Tuning.DragonSize); Lay(b.rakes[k], q - across * .24f, q + across * .05f, Time.time - dt * (1 - s / 3f), hot); } }
    }
    void Fallen(Vector3 at)
    {
        blinked = -9; if (Blink(1)) Add(at, Vector3.up * 1.6f, C(3, 2.4f, 1.5f, .9f), .16f, .9f, Flash); var look = Camera.main.transform.position - at; for (int i = 0; i < 2; i++) Hoop(at, i == 0 ? look : Vector3.up + Random.insideUnitSphere * .6f, .4f, i == 1 ? Violet : Gold, .5f + .2f * i, 4.5f + i); Floor(Crack, Flat(at), 3.2f, Gold, Soot, 13, 7, 1, 14); Floor(Ring, Flat(at), .8f, Gold, Ember, .4f, .9f, 4.5f); Ground(Flat(at), 1.4f, Dirt, 22); Face(Rune, at, Vector3.right, .95f, .95f, Gold, Ember, 0, 1.4f, 1.4f);
        for (int i = 0; i < 40; i++) { var d = Random.onUnitSphere; Add(at + d * .6f, d * Random.Range(2f, 6) + Vector3.up, i % 3 == 0 ? Violet : Gold, Random.Range(1.8f, 3), .012f, Soul); } for (int i = 0; i < 26; i++) Add(at + Random.insideUnitSphere, Random.insideUnitSphere * 3 + Vector3.up * 2, C(1.6f, .8f, .22f), Random.Range(.5f, 1), Random.Range(.20f, .42f), Flame);
    }

    void Jet(Vector3 p, Vector3 v, Color c, float life, float size) { Add(p, v, c, life, size, Flame); var b = bits[last]; b.jet = true; bits[last] = b; }
    public void Breathe(Vector3 mouth, Vector3 way, float dt)
    {
        if (dt <= 0) return; way = way.normalized; if (Time.time > blownAt + .2f) blowing = 0; blowing += dt; blownAt = Time.time;
        for (float n = dt * 120 + Random.value; n > 1; n--) Add(mouth + way * Random.Range(.05f, .5f), way * Random.Range(9f, 12) + Random.insideUnitSphere * .3f, C(3.4f, 2.6f, 1.3f), Random.Range(.16f, .32f), Random.Range(.020f, .036f), Glow);
        for (float n = dt * 86 + Random.value; n > 1; n--) { float edge = Random.value; Jet(mouth + way * Random.Range(.1f, .8f), way * Mathf.Lerp(11.5f, 8.5f, edge) + Random.insideUnitSphere * (.2f + 1.3f * edge), Color.Lerp(C(2.0f, 1.10f, .35f), C(1.1f, .20f, .03f), Mathf.Sqrt(edge)), Random.Range(.50f, .85f), Mathf.Lerp(.17f, .31f, edge)); }
        for (float n = dt * 22 + Random.value; n > 1; n--) Add(mouth + way * Random.Range(1.5f, 5) + Vector3.up * .25f, way * 3 + Vector3.up * Random.Range(.7f, 1.7f) + Random.insideUnitSphere, C(.050f, .024f, .016f, .55f), Random.Range(.8f, 1.4f), Random.Range(.16f, .30f), Smoke);
        for (float n = dt * 40 + Random.value; n > 1; n--) Add(mouth + way * .5f, way * Random.Range(7f, 12) + Random.insideUnitSphere * 2.6f, C(3.2f, 1.2f, .2f), Random.Range(.5f, 1.1f), .005f, Glow, true);
        if (way.y > -.05f) return; float far = mouth.y / -way.y; if (far > 11 || blowing < far / 11) return; var hit = mouth + way * far; hit.y = 0; for (float n = dt * 20 + Random.value; n > 1; n--) { var q = Random.insideUnitCircle; Add(hit + new Vector3(q.x * .5f, .1f, q.y * .5f), Flat(way) * Random.Range(.6f, 2.6f) + new Vector3(q.x, Random.Range(.4f, 1.4f), q.y), C(1.6f, .62f, .14f), Random.Range(.35f, .7f), Random.Range(.14f, .28f), Flame); } if ((charred -= dt) > 0) return; charred = .13f; Floor(Scorch, hit + Flat(Random.insideUnitSphere) * .15f, Random.Range(.55f, .85f), Ember, Soot, .9f, 6, 1.15f, 3);
    }

    public void Trace(int mix, Vector3 at, float wide) { if (Scars[mix] is not { } s) return; at.y = 0; Heal(at, wide); Floor(s.kind, at, wide, s.glow, s.dark, s.kind == Scorch ? s.cover * .8f : s.many, s.life * .5f * Tuning.ScarLife, 1.1f, s.smoke * .6f); }
    public void Launched(int mix, Vector3 at, Vector3 way, float power, bool foe = false)
    {
        way = way.sqrMagnitude > .01f ? way.normalized : Vector3.forward; if (!foe) { for (int i = 0; i < 12; i++) Wisp(mix, at + Random.insideUnitSphere * .05f, way * Random.Range(5f, 10) + Random.insideUnitSphere * .8f, .14f); return; } var e = Elements.All[mix]; var x = Vector3.Cross(Vector3.up, way); x = (x.sqrMagnitude > .01f ? x.normalized : Vector3.right) * .125f; var core = Dim(Color.Lerp(e.core, e.edge, .2f), 2.2f); int many = (mix & 1) + (mix >> 1 & 1) + (mix >> 2 & 1) + (mix >> 3 & 1); Put(true, Sigil, at + way * (foe ? .7f : 1.0f), x, Vector3.Cross(way, x), Violet, core, 2 + many, .32f, 1.5f + .2f * power); Put(true, Sigil, at + way * 1.5f, x * .6f, Vector3.Cross(way, x) * .6f, Dim(Violet, .8f), core, 2 + many, .26f, 1.9f);
        Hoop(at + way * .95f, way, .07f, Dim(core, .8f), .22f, 4.5f); if (Blink(.2f)) Add(at, way * .22f, Dim(core, .8f), .09f, .08f, Flash); for (int i = 0; i < 14; i++) Add(at + Random.insideUnitSphere * .05f, way * Random.Range(2f, 6) + Random.insideUnitSphere * 1.2f, Dim(core, 1.2f), Random.Range(.2f, .45f), .005f, Glow);
    }
    readonly List<(int mix, Vector3 at, Vector3 n, float k, float wide)> glyphs = new(); public void Glyph(int mix, Vector3 at, Vector3 n, float k, float wide) => glyphs.Add((mix, at, n, k, wide));
    class Hoop_ { public int mix; public Vector3 at, n; public float k, wide, shown; public bool seen; } readonly List<Hoop_> hoops = new(); public float Hoops { get { float most = 0; foreach (var h in hoops) most = Mathf.Max(most, h.k * h.shown); return most; } }
    void Glyphs()
    {
        float dt = Time.deltaTime; foreach (var h in hoops) h.seen = false; foreach (var (mix, at, n, k, wide) in glyphs) { Hoop_ one = null; float least = .45f; foreach (var h in hoops) if (!h.seen && h.mix == mix && (h.at - at).magnitude is var d && d < least) { least = d; one = h; } if (one == null) hoops.Add(one = new() { mix = mix }); one.at = at; one.n = n; one.k = k; one.wide = wide; one.seen = true; }
        for (int i = hoops.Count - 1; i >= 0; i--) { var h = hoops[i]; h.shown = h.seen ? Mathf.Min(1, h.shown + dt / .14f) : h.shown - dt / .28f; if (h.shown <= 0 && !h.seen) hoops.RemoveAt(i); }
        foreach (var o in hoops) { int mix = o.mix; Vector3 at = o.at, n = o.n; float k = o.k * Mathf.SmoothStep(0, 1, o.shown), wide = o.wide * (o.seen ? 1 : Mathf.Lerp(.72f, 1, o.shown)); if (k < .01f) continue; var e = Elements.All[mix]; if (mix == 0) { var u = Vector3.Cross(Mathf.Abs(n.y) > .9f ? Vector3.forward : Vector3.up, n).normalized * wide; foreach (var (turn, size, sides) in new[] { (95f, 1f, 5), (-150f, .56f, 3) }) { var a = Quaternion.AngleAxis(Time.time * turn, n) * u * size; signs.Quad(at + n * (size < 1 ? .03f : 0), a, Vector3.Cross(n, a), Sigil, Mathf.Lerp(.05f, .78f, k), 0, Dim(Violet, .5f + .9f * k), C(1.9f, 1.4f, 3), sides); } continue; } var x = Vector3.Cross(Mathf.Abs(n.y) > .9f ? Vector3.forward : Vector3.up, n).normalized * wide * Mathf.Lerp(.7f, 1, k); x = Quaternion.AngleAxis(Time.time * 80, n) * x; signs.Quad(at, x, Vector3.Cross(n, x), Sigil, Mathf.Lerp(.05f, .78f, k), mix, Dim(Color.Lerp(e.core, e.edge, .6f), .5f + 1.1f * k), Dim(Color.Lerp(e.core, e.edge, .25f), 2.2f), 2 + (mix & 1) + (mix >> 1 & 1) * 2 + (mix >> 2 & 1) * 3 + (mix >> 3 & 1) * 4); } glyphs.Clear(); }
    public void Halo(int mix, Vector3 at, Vector3 n, float much)
    {
        var e = Elements.All[mix]; var c = Dim(Color.Lerp(e.core, e.edge, .3f), 2.2f); Hoop(at, n, .05f * much, c, .34f, 4.2f); Hoop(at, n, .03f * much, Dim(c, .6f), .5f, 6); if (Blink(.08f * much)) Add(at, n * .04f, Dim(c, .8f), .10f, .06f * much, Flash); for (int i = 0; i < 16 * much; i++) { var d = Vector3.ProjectOnPlane(Random.onUnitSphere, n).normalized; Add(at + d * .03f, d * Random.Range(.4f, 1.1f) * much, c, Random.Range(.25f, .5f), .0035f, Glow); }
    }
    public void Gather(int mix, Vector3 at, float wide)
    {
        if (Busy) return; var e = Elements.All[mix]; var d = Random.onUnitSphere * wide * Random.Range(.7f, 1.2f); var c = Dim(Color.Lerp(e.core, e.edge, Random.value * .6f), 2.2f); Add(at + d, d * -3.1f + Vector3.Cross(d, Vector3.up) * 5, c, .30f, Random.Range(.002f, .0045f), Glow); if (mix is 3 or 7 && Random.value < .12f) Bolt(at + d, at, e.edge, false);
    }
    void Heal(Vector3 at, float wide) { int kept = 0; for (int i = list.Count - 1; i >= 0; i--) { var m = list[i]; if (m.sign || m.kind is not (Crack or Scorch) || m.x.magnitude < .3f) continue; if ((m.p - at).magnitude < (wide + m.x.magnitude) * .7f || ++kept > 6) { m.life = Mathf.Min(m.life, m.age / .8f + .15f); list[i] = m; } } }
    public void Impact(int mix, Vector3 at, Vector3 way, float power, bool big)
    {
        var e = Elements.All[mix]; float size = (big ? 1 : .5f) * Mathf.Clamp(Mathf.Sqrt(power), .7f, 1.6f); var core = Dim(Color.Lerp(e.core, e.edge, .3f), 2.2f); bool low = at.y < .8f; var floor = new Vector3(at.x, Mathf.Min(at.y, 0), at.z); if (Blink(.25f * size)) Add(at, (Vector3.up + Random.insideUnitSphere * .4f).normalized * .42f * size, Color.Lerp(core, White, .3f), .10f, .20f * size, Flash); if ((at - Camera.main.transform.position).magnitude > 1.1f) Hoop(at + Vector3.up * .02f, low ? Vector3.up : way, .22f * size, core, .30f, 4);
        if (low && Scars[mix] is { } s) { Heal(floor, s.wide * size); Floor(s.kind, floor, s.wide * size, s.glow, s.dark, s.kind == Scorch ? s.cover : s.many, (big ? s.life : s.life * .6f) * Tuning.ScarLife, 1.1f, big ? s.smoke : 0); if (mix is 9 or 11 or 3 or 7) Floor(Scorch, floor, s.wide * size * .7f, s.glow, Soot, .8f, s.life * .8f * Tuning.ScarLife); if (mix is 6 or 14) Floor(Crack, floor, s.wide * size * .9f, C(.45f, .85f, 1.3f), C(.55f, .75f, .95f), 9, s.life * .7f * Tuning.ScarLife); if (mix is 6 or 14) Puff.Crystal(mix, floor, .55f * size); }
        Halo(mix, at, player.Head - at, 2.2f * size); if (!big) return; if (mix is 2 or 8 or 10 or 11 or 14) { var dust = Dim(Color.Lerp(e.edge, C(.4f, .4f, .4f), .5f), .9f); Ground(floor, .5f * size, dust, 14); } if (mix is 1 or 9 or 11 or 15) for (int i = 0; i < (mix == 15 ? 4 : 9) * size; i++) { var q = Random.insideUnitCircle; Add(at + new Vector3(q.x, .3f, q.y) * .3f, new Vector3(q.x, Random.Range(1f, 2.6f), q.y) * 1.3f, Dim(Color.Lerp(e.edge, e.core, Random.value * .6f), 1.6f), Random.Range(.4f, .8f), Random.Range(.16f, .36f) * size, Flame); }
        if (mix is 1 or 5 or 9 or 11) for (int i = 0; i < 6; i++) Add(at + Random.insideUnitSphere * .3f, Vector3.up * Random.Range(.7f, 1.6f) + Random.insideUnitSphere * .4f, mix == 5 ? C(.62f, .66f, .72f, .30f) : C(.035f, .03f, .03f, .34f), Random.Range(1.1f, 1.9f), Random.Range(.22f, .42f), Smoke); if (mix is 3 or 7 or 15) for (int i = 0; i < 4; i++) { float a = i * 1.571f + Random.value; Bolt(at + Vector3.up * .3f, floor + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .9f * size, e.edge); }
        if (mix is 8 or 13 or 6 or 14 or 11) for (int i = 0; i < 12; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) + .3f; Shed(mix == 11 ? 8 : mix, at + d * .1f, d * Random.Range(1.5f, 4.5f), .3f * size); } if (mix == 15) { Face(Rune, at + Vector3.up * .4f, Vector3.right, .6f, .6f, Gold, Ember, 0, .7f, 1.5f); Hoop(at, Vector3.up, .4f, White, .55f, 4); }
    }

    public int Flashing { get { int n = 0; foreach (var b in bits) if (b.kind is Flash or Slash) n++; return n; } }
}
