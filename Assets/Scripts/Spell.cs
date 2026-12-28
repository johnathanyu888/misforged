using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Spell : Hittable
{
    public int mix; public float power = 1; public bool foe; public Vector3 speed; public int side; public System.Action<Spell> Stolen; public float blast;
    static readonly int Kind = Shader.PropertyToID("_Kind"), Core = Shader.PropertyToID("_Core"), Edge = Shader.PropertyToID("_Edge"), Seed = Shader.PropertyToID("_Seed"), Gone = Shader.PropertyToID("_Gone"), Wild = Shader.PropertyToID("_Wild"), Trait = Shader.PropertyToID("_Trait"), Drift = Shader.PropertyToID("_Drift"), Grain = Shader.PropertyToID("_Noise"), Shell = Shader.PropertyToID("_Shell");
    public static readonly Vector4[] Traits = { default, default, new(1, 0, 0, 0), default, new(0, 1, 0, 0), new(2, 0, 0, 0), new(0, .7f, 1, 0), new(.6f, .2f, 0, 0), new(0, 0, 0, .55f), new(0, 0, 0, 1), new(.75f, 0, 0, 0), new(0, 0, 0, 1), new(.4f, 0, 0, 0), new(0, 0, .15f, .4f), new(.6f, 0, .6f, 0), default };
    static readonly float[] Pulls = { 0, -.6f, 0, 0, 7, -.4f, 6, 0, 9.81f, 8, 4, 9.81f, 4, 9.81f, 5, 0 }; static MaterialPropertyBlock paint;
    public static readonly List<Spell> Flying = new(); Elements.Row row; float age, life = 2.4f, size, pull, next, shed; bool burst; readonly HashSet<Enemy> met = new(); MeshRenderer show; Player player; Rounds rounds; Vector3 last; float ground = .02f; Quaternion face; Effects.Ribbon tail, curlA, curlB; bool main; public float Glow => size * Mathf.Clamp01(age * 7) * Mathf.Clamp01((life - age) * 5); public Vector3 Heading => speed;

    public static GameObject Ball(string name, int mix, float size) { var g = new GameObject(name); g.AddComponent<MeshFilter>().sharedMesh = Round(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Game.Now.essenceMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var m = new GameObject("Mantle"); m.transform.SetParent(g.transform, false); m.AddComponent<MeshFilter>().sharedMesh = round; var o = m.AddComponent<MeshRenderer>(); o.sharedMaterial = Game.Now.spellMat; o.shadowCastingMode = r.shadowCastingMode; g.AddComponent<Living>().mix = mix; Paint(r, mix, 0, .5f); g.transform.localScale = Vector3.one * size; return g; }
    public static bool Hard(int mix) => mix is 6 or 8 or 12 or 13 or 14 or 9 or 11;
    public static void Paint(Renderer r, int mix, float gone, float wild, Vector3 drift = default)
    {
        if (r.TryGetComponent<Living>(out var life)) { life.mix = mix; life.gone = gone; } Cover(r, mix, gone, wild, drift, 0); if (r.transform.childCount == 0 || !r.transform.GetChild(0).TryGetComponent<MeshRenderer>(out var m)) return; bool hard = Hard(mix); float t = Time.time, beat = 1 + .05f * Mathf.Sin(t * 9 + mix); bool rock = Rocky(mix); m.enabled = (hard || rock) && mix != 12; if (!m.enabled) return; m.GetComponent<MeshFilter>().sharedMesh = rock ? Rocks() : Crystals(); m.transform.localRotation = Quaternion.Euler(12 * Mathf.Sin(t * .9f), t * (rock ? 46 : 70), 9 * Mathf.Sin(t * 1.3f)); m.transform.localScale = Vector3.one * ((rock ? 1.05f : .98f) * beat * (1 - gone)); Cover(m, mix, gone, 0, drift, -1);
    }
    public static void Cover(Renderer r, int mix, float gone, float wild, Vector3 drift, float shell) { var b = paint ??= new(); var e = Elements.All[mix]; b.SetVector(Kind, e.kind); b.SetColor(Core, e.core); b.SetColor(Edge, e.edge); b.SetFloat(Seed, r.GetInstanceID() % 97 * 1.7f); b.SetFloat(Gone, gone); b.SetFloat(Wild, wild); b.SetFloat(Shell, shell); b.SetVector(Trait, Traits[mix]); if (Effects.Noise) b.SetTexture(Grain, Effects.Noise); b.SetVector(Drift, drift == default ? Vector3.up : drift); r.SetPropertyBlock(b); }

    public static bool Rocky(int mix) => mix is 8 or 9 or 11 or 14;
    static Mesh rocks; public static Mesh Rocks()
    {
        if (rocks) return rocks; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var was = Random.state; Random.InitState(11);
        void Stone(Vector3 at, float size)
        {
            const int A = 7, B = 4; var p = new Vector3[A * B + 2]; var turn = Random.rotationUniform; var squash = new Vector3(Random.Range(.85f, 1.1f), Random.Range(.65f, .85f), Random.Range(.8f, 1.05f)); Vector3 P(float a, float b) => at + turn * Vector3.Scale(new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b)), squash) * (size * Random.Range(.80f, 1.06f));
            for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) p[j * A + i] = P((i + j * .5f) * Mathf.PI * 2 / A, Mathf.PI * (j + 1) / (B + 1)); p[^2] = P(0, 0); p[^1] = P(0, Mathf.PI); for (int i = 0; i < A; i++) { int k = (i + 1) % A; Tri(p[^2], p[k], p[i]); Tri(p[^1], p[(B - 1) * A + i], p[(B - 1) * A + k]); for (int j = 0; j < B - 1; j++) { Tri(p[j * A + i], p[j * A + k], p[(j + 1) * A + i]); Tri(p[j * A + k], p[(j + 1) * A + k], p[(j + 1) * A + i]); } }
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c) { var f = Vector3.Cross(b - a, c - a).normalized; if (Vector3.Dot(f, a + b + c) < 0 && v.Count < 200) { f = -f; (b, c) = (c, b); } for (int i = 0; i < 3; i++) { t.Add(v.Count); v.Add(i == 0 ? a : i == 1 ? b : c); n.Add(f); } }
        Stone(Vector3.zero, .30f); for (int i = 0; i < 7; i++) { float a = i * 2.4f, y = .30f * Mathf.Sin(i * 2.1f); Stone(new(Mathf.Cos(a) * .47f, y, Mathf.Sin(a) * .47f), .055f + .055f * (i * 5 % 7 / 6f)); }
        Random.state = was; rocks = new Mesh { name = "Rocks" }; rocks.SetVertices(v); rocks.SetNormals(n); rocks.SetTriangles(t, 0); return rocks;
    }
    static Mesh crystals, fan;
    public static Mesh Crystals(bool ahead = false)
    {
        if (ahead ? fan : crystals) return ahead ? fan : crystals; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); const int many = 13;
        for (int i = 0; i < many; i++)
        {
            float y = 1 - 2 * (i + .5f) / many, a = i * 2.39996f, s = Mathf.Sqrt(1 - y * y), len = .30f + .20f * (i * 7 % 5 / 4f), wide = .060f + .035f * (i * 3 % 4 / 3f); var d = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s); if (ahead) { float r = .05f + .30f * Mathf.Sqrt((i + .5f) / many); d = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 1).normalized; wide *= .45f; len *= .8f; } var q = Quaternion.FromToRotation(Vector3.up, ahead ? d : (d + new Vector3(Mathf.Sin(i * 5f), Mathf.Sin(i * 3f), Mathf.Cos(i * 4f)) * .28f).normalized); var from = d * (ahead ? .35f + .6f * (i * 5 % 13 / 12f) : .15f); Vector3 root = from - q * Vector3.up * .10f, top = from + q * Vector3.up * len;
            for (int k = 0; k < 5; k++) { Vector3 b0 = from + q * (Quaternion.Euler(0, k * 72, 0) * Vector3.right * wide + Vector3.up * len * .35f), b1 = from + q * (Quaternion.Euler(0, k * 72 + 72, 0) * Vector3.right * wide + Vector3.up * len * .35f); Tri(top, b1, b0); Tri(root, b0, b1); }
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c) { var f = Vector3.Cross(b - a, c - a).normalized; for (int i = 0; i < 3; i++) { t.Add(v.Count); v.Add(i == 0 ? a : i == 1 ? b : c); n.Add(f); } }
        var m = new Mesh { name = "Crystals" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); return ahead ? fan = m : crystals = m;
    }
    static Mesh round; public static Mesh Round()
    {
        if (round) return round; float g = (1 + Mathf.Sqrt(5)) / 2; var v = new List<Vector3> { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) }.ConvertAll(p => p.normalized * .5f); var t = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        for (int k = 0; k < 3; k++) { var mid = new Dictionary<(int, int), int>(); int Mid(int a, int b) { var key = a < b ? (a, b) : (b, a); if (!mid.TryGetValue(key, out int i)) { mid[key] = i = v.Count; v.Add((v[a] + v[b]).normalized * .5f); } return i; } var next = new List<int>(); for (int i = 0; i < t.Count; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2], x = Mid(a, b), y = Mid(b, c), z = Mid(c, a); next.AddRange(new[] { a, x, z, b, y, x, c, z, y, x, y, z }); } t = next; }
        round = new Mesh { name = "Spell" }; round.SetVertices(v); round.SetNormals(v.ConvertAll(p => p.normalized)); round.SetTriangles(t, 0); return round;
    }

    public static Spell Send(int mix, Vector3 from, Vector3 way, float power, bool foe, float heavy = 1)
    {
        var g = Ball("Spell", mix, .1f); g.transform.position = from; g.GetComponent<Living>().trails = true; var s = g.AddComponent<Spell>(); s.mix = mix; s.row = Elements.All[mix]; s.power = power; s.foe = foe; s.player = Game.Now.player; s.rounds = Game.Now.rounds; s.show = g.GetComponent<MeshRenderer>(); s.last = from; way = way.normalized; s.face = Quaternion.LookRotation(way == Vector3.zero ? Vector3.forward : way);
        s.size = .34f * Mathf.Lerp(.9f, 1.5f, (power - 1) / 3); s.speed = way * 10 * Mathf.Clamp(heavy, .7f, 1.7f);
        if (mix == 11 && !foe) { var aim = s.Near(from + way * 7, 5)?.Chest ?? from + way * 6; s.transform.position = aim + Vector3.up * 7 - way * 2; s.speed = (aim - s.transform.position).normalized * 14; }
        s.pull = Pulls[mix] * (foe ? .4f : 1); if (s.speed != Vector3.zero) { var there = mix == 11 && !foe ? 7.28f : foe ? (s.player.Head - from).magnitude : s.Near(from + way * 4.5f, 4.5f) is { } goal ? (goal.Chest - from).magnitude : Game.Now.Boss ? (Game.Now.Boss.Heart - from).magnitude : 6; s.speed += Vector3.up * .5f * s.pull * Mathf.Min(there, 9) / s.speed.magnitude; }
        s.main = !foe && power > .7f; if (s.main && Hard(mix) && mix != 8 && mix != 12) Puff.Blast(mix, from, way, power); s.last = s.transform.position; return s;
    }

    Enemy Near(Vector3 p, float far, HashSet<Enemy> not = null) { Enemy best = null; foreach (var e in rounds.Alive) if (e && e.Alive && (not == null || !not.Contains(e))) { float d = (e.Chest - p).magnitude; if (d < far) { far = d; best = e; } } return best; }
    protected override void OnEnable() { base.OnEnable(); Flying.Add(this); } protected override void OnDisable() { base.OnDisable(); Flying.Remove(this); }

    void Update()
    {
        float dt = Time.deltaTime; age += dt; if (age > life) { if (!burst) Burst(transform.position); Fade(); return; }
        float grow = Mathf.Clamp01(age * 7); if (!foe && Near(transform.position + speed * .3f, 2.4f) is { } aim) speed = Vector3.RotateTowards(speed, (aim.Chest - transform.position).normalized * speed.magnitude, dt * 1.6f, 0);
        transform.position += speed * dt + Vector3.down * .5f * pull * dt * dt; speed += Vector3.down * pull * dt; if (speed != Vector3.zero) face = Quaternion.LookRotation(speed); bool solid = row.kind.z > .4f; transform.rotation = solid ? face * Quaternion.Euler(age * 200, 0, 0) : face; transform.localScale = (solid ? Vector3.one : new Vector3(.92f, .92f, 1.2f)) * size * grow; Paint(show, mix, 0, .5f, Vector3.up * 2 - speed);
        if (Effects.Now is { } fx) { tail ??= fx.Tail(mix, .28f); fx.Follow(tail, transform.position - speed.normalized * size * .15f, size * .46f * grow); if (main) { curlA ??= fx.Tail(mix, .30f); curlB ??= fx.Tail(mix, .30f); for (int i = 1; i <= 2; i++) { var o = face * Quaternion.Euler(0, 0, (age - dt * (1 - i / 2f)) * 1150) * Vector3.right * (size * (.62f + .10f * Mathf.Sin(age * 17))); var c = transform.position - speed * (dt * (1 - i / 2f)); fx.Follow(curlA, c + o, size * .11f * grow, 1.3f); fx.Follow(curlB, c - o, size * .11f * grow, 1.3f); } } }
        for (shed += dt * (26 + size * 110); shed > 1; shed--) Effects.Now?.Wisp(mix, transform.position + Random.insideUnitSphere * size * .4f - speed * dt * Random.value, speed * .22f + Random.insideUnitSphere * .55f, size);
        if (foe) { if (player.GetComponent<PlayerBody>().Hit(last, last + Vector3.up * .01f, transform.position, transform.position + Vector3.up * .01f, size * .4f, out _, out var at)) { rounds.Hurt(1, at, speed); Burst(at); Fade(); return; } }
        else for (int i = rounds.Alive.Count - 1; i >= 0; i--) if (i < rounds.Alive.Count && rounds.Alive[i] is var e && e && e.Alive && !met.Contains(e) && PlayerBody.Closest(last, transform.position, e.transform.position + Vector3.up * .3f, e.Chest + Vector3.up * .35f, out var on) < .26f + size * .5f) { Touch(e, on, speed.normalized, power); Burst(on); Fade(); return; }
        if (Game.Now.Boss is var boss && boss && !foe && boss.Touch(this, last, transform.position)) { Burst(transform.position); Fade(); return; }
        if (Physics.Linecast(last, transform.position, out var hit, 1 << Sword.Stops) && !hit.collider.GetComponentInParent<Enemy>()) { Burst(hit.point); Fade(); return; } if (transform.position.y < ground + size * .3f) { Burst(new(transform.position.x, ground, transform.position.z)); Fade(); return; } last = transform.position;
    }

    void Touch(Enemy e, Vector3 at, Vector3 way, float much, int jumps = -1)
    {
        met.Add(e); Work(mix, e, much, way); Effects.Now?.Break(mix, at, way * .8f, 12, 2.2f, .22f); if (jumps < 0) jumps = row.jumps; if (jumps > 0 && Near(at, 4.5f, met) is { } other) { Bolt(at, other.Chest, mix); Touch(other, other.Chest, (other.Chest - at).normalized, much * .7f, jumps - 1); }
    }
    public static void Work(int mix, Enemy e, float much, Vector3 way)
    {
        var r = Elements.All[mix]; if (r.slow > 0) e.slowed = Mathf.Max(e.slowed, r.slow); if (r.hold > 0) e.held = Mathf.Max(e.held, r.hold); if (r.blind > 0) e.blind = Mathf.Max(e.blind, r.blind); if (r.burn > 0) e.burning = Mathf.Max(e.burning, r.burn);
        bool brittle = e.frozen > 0; if (r.freeze > 0) { e.frozen = Mathf.Max(e.frozen, r.freeze * Mathf.Min(1.2f, much)); if (!brittle) Effects.Now?.Break(Elements.Water | Elements.Wind, e.Chest, Vector3.up * .3f, 20, 1.2f, .3f); } e.Harm(r.hurt * much * (brittle ? 2.5f : 1) * e.Ward(mix), way * r.push * .5f); if (e.Alive && r.push > 1.5f) e.Stagger(way * r.push * .35f);
    }
    public static void Bolt(Vector3 a, Vector3 b, int mix = Elements.Fire | Elements.Wind) => Effects.Now?.Bolt(a, b, Elements.All[mix].edge);
    static readonly Collider[] around = new Collider[24]; static void Push(Vector3 at, float wide, float force)
    {
        int n = Physics.OverlapSphereNonAlloc(at, wide, around, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var b = around[i].attachedRigidbody; around[i] = null; if (!b || b.isKinematic || b.GetComponentInParent<Item>() || b.GetComponentInParent<Sword>()) continue; var to = b.worldCenterOfMass - at; b.AddForce(Vector3.ClampMagnitude((to.normalized + Vector3.up * .35f) * force * (1 - .7f * Mathf.Clamp01(to.magnitude / wide)), 6 * b.mass), ForceMode.Impulse); }
    }

    void Burst(Vector3 at)
    {
        if (burst) return; burst = true; float wide = 1.7f * Mathf.Sqrt(Mathf.Max(power, .5f)) * (mix == 14 ? 1.8f : 1) * (1 + 1.3f * blast); if (blast > .12f) { for (int i = 0; i < 3; i++) Effects.Now?.Impact(mix, at + Random.insideUnitSphere * wide * .25f, Random.onUnitSphere + Vector3.up, power + 1.5f * blast, true); Effects.Now?.Halo(mix, at + Vector3.up * .3f, Vector3.up, 3 + 4 * blast); Effects.Now?.Stomp(at, 1 + blast); Puff.Burst(mix, at, wide); for (int i = 0; i < 40 + 60 * blast; i++) Effects.Now?.Wisp(mix, at + Vector3.up * .2f, (Random.onUnitSphere + Vector3.up * .3f) * Random.Range(2f, 5 + 6 * blast), .30f); } var off = at.y < .1f ? Vector3.up * .7f : speed.normalized * -.35f + Vector3.up * .15f; Effects.Now?.Break(mix, at, off, 36, 3, .42f); Effects.Now?.Impact(mix, at, speed, power, true); Push(at, wide + .8f, row.push * power * 2.2f); Game.Now.magic?.Say("burst", at, power, mix); if (!foe) Game.Now.magic?.Strike(mix, at, 3 + power);
        if (foe) return; for (int i = rounds.Alive.Count - 1; i >= 0; i--) if (i < rounds.Alive.Count && rounds.Alive[i] is var e && e && e.Alive && !met.Contains(e) && (e.Chest - at).magnitude < wide + .5f) Touch(e, e.Chest, (e.Chest - at).normalized, power * .7f); Patch.Make(mix, new(at.x, 0, at.z), power);
    }
    public void Pop() { Burst(transform.position); Fade(); } void Fade() { Destroy(gameObject); }

    public override Hit Strike(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt, Sword by = null)
    {
        if (!foe || burst) return Hit.None; float len = (tip1 - hilt1).magnitude; if ((transform.position - hilt1).magnitude > len + 1) return Hit.None; int n = Steps(hilt0, tip0, hilt1, tip1);
        for (int s = 0; s <= n; s++) { var (h, e) = At(hilt0, tip0, hilt1, tip1, (float)s / n); if (PlayerBody.Closest(h, e, last, transform.position, out var on) > size * .5f + .14f) continue; var v = Moving(hilt0, tip0, hilt1, tip1, Mathf.Clamp01((on - h).magnitude / len), (e - h) / len, dt); if (v.magnitude < 1.8f) continue; Where = on; Way = v; bool down = Mathf.Abs(v.y) > new Vector2(v.x, v.z).magnitude; burst = true; Effects.Now?.Break(mix, on, v.normalized * .8f, 34, 2.6f, .35f); if (down == (side == 0)) Stolen?.Invoke(this); else Hint.Say(side == 0 ? "Arm up: cut down." : "Arm out: cut sideways."); Fade(); return Hit.Clang; } return Hit.None;
    }
}

public class Puff : MonoBehaviour
{
    int mix, shell; float age, life, hold; Vector3 small, big; MeshRenderer show; Vector3 drift; static readonly Queue<Puff> cold = new();
    static Puff Make(string name, Mesh mesh, int mix, int shell, Vector3 at, Quaternion turn, Vector3 small, Vector3 big, float life, float hold, Vector3 drift)
    {
        var g = new GameObject(name); g.transform.SetPositionAndRotation(at, turn); g.AddComponent<MeshFilter>().sharedMesh = mesh; var p = g.AddComponent<Puff>(); p.show = g.AddComponent<MeshRenderer>(); p.show.sharedMaterial = Game.Now.spellMat; p.show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.mix = mix; p.shell = shell; p.small = small; p.big = big; p.life = life; p.hold = hold; p.drift = drift; p.Update(); return p;
    }
    Vector3 climb; public static void Waft(int mix, Vector3 at, float wide, Vector3 climb) { var p = Make("Waft", Spell.Round(), mix, 0, at, Random.rotation, Vector3.one * (wide * .45f), Vector3.one * wide, Random.Range(1.0f, 1.5f), .30f, Vector3.up); p.climb = climb; }
    public static void Blast(int mix, Vector3 at, Vector3 way, float power)
    {
        way = way.normalized; float far = 1.7f + .4f * power; Make("Shards", Spell.Crystals(true), mix, -1, at + way * .15f, Quaternion.LookRotation(way), Vector3.one * .3f, new(far * .9f, far * .9f, far * 1.15f), .36f, .5f, way);
        for (int i = 0; i < 16; i++) Effects.Now?.Wisp(mix, at + way * .15f, (way + Random.insideUnitSphere * .32f) * Random.Range(4f, 10), .22f);
    }
    public static void Burst(int mix, Vector3 at, float wide) { Make("Blast", Spell.Round(), mix, 0, at + Vector3.up * .25f, Random.rotation, Vector3.one * .3f, Vector3.one * (wide * 1.5f), .42f, .25f, Vector3.up); if (Spell.Hard(mix)) Make("Blast shards", Spell.Crystals(), mix, -1, at + Vector3.up * .2f, Random.rotation, Vector3.one * .4f, Vector3.one * (wide * 1.7f), .5f, .35f, Vector3.up); }
    public static void Rise(int mix, Vector3 at, float tall, Vector3 way) => Make("Spike", Spell.Rocky(mix) ? Spell.Rocks() : Spell.Crystals(), mix, -1, new(at.x, 0, at.z), Quaternion.FromToRotation(Vector3.up, (Vector3.up + way * .35f + Random.insideUnitSphere * .25f).normalized) * Quaternion.Euler(0, Random.value * 360, 0), new(tall * .5f, .05f, tall * .5f), new(tall * .9f, tall * 1.7f, tall * .9f), 1.15f, .55f, Vector3.up);
    public static void Crystal(int mix, Vector3 at, float wide) { var p = Make("Crystals", Spell.Crystals(), mix, -1, at, Quaternion.Euler(Random.Range(-12, 12), Random.value * 360, 0), Vector3.one * wide * .1f, new Vector3(1.5f, 1, 1.5f) * wide, 9, .88f, Vector3.up); cold.Enqueue(p); while (cold.Count > 6) if (cold.Dequeue() is var old && old) old.age = Mathf.Max(old.age, old.life * old.hold); }
    void Update()
    { transform.position += climb * Time.deltaTime;
        age += Time.deltaTime; float k = age / life; if (k >= 1) { Destroy(gameObject); return; } float grow = Mathf.Min(1, life > 1 ? age * 6 : k * 1.15f); transform.localScale = Vector3.Lerp(small, big, 1 - (1 - grow) * (1 - grow) * (1 - grow)); Spell.Cover(show, mix, Mathf.InverseLerp(hold, 1, k), .4f, drift, shell);
    }
}

public class Patch : MonoBehaviour
{
    const float Life = 1.7f, Wide = 1.7f; int mix; float power, age, next, shed;
    public static void Make(int mix, Vector3 at, float power) { var p = new GameObject("Patch").AddComponent<Patch>(); p.mix = mix; p.power = power; p.transform.position = at; }
    void Update()
    {
        float dt = Time.deltaTime; age += dt; if (age > Life) { Destroy(gameObject); return; } float k = Mathf.Clamp01(age * 5) * Mathf.Clamp01((Life - age) * 2.5f), grown = Wide * (1 - Mathf.Exp(-age * 9)); Effects.Now?.Glyph(mix, transform.position + Vector3.up * .035f, Vector3.up, k, grown * .92f);
        for (shed += dt * 60 * k; shed > 1; shed--) { float a = Random.value * 6.283f, r = grown * Mathf.Sqrt(Random.value); Effects.Now?.Wisp(mix, transform.position + new Vector3(Mathf.Cos(a) * r, .04f, Mathf.Sin(a) * r), Vector3.up * Random.Range(.7f, 1.9f) + new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * .8f, .30f); } if ((next -= dt) > 0) return; next = .34f;
        var alive = Game.Now.rounds.Alive; for (int i = alive.Count - 1; i >= 0; i--) if (i < alive.Count && alive[i] is var e && e && e.Alive && Vector3.ProjectOnPlane(e.transform.position - transform.position, Vector3.up).magnitude < Wide + .2f) { if (Elements.All[mix].jumps > 0) Spell.Bolt(transform.position + Vector3.up * 2.4f, e.Chest); Spell.Work(mix, e, .22f * power, Vector3.zero); }
    }
}

public class Wave : MonoBehaviour
{
    const int Many = 37, Rows = 7; const float Far = 11, Broad = 3.3f, Charge = .16f; int mix; float power, age, gone, half, shed, next, wide; Vector3 from, way, side; readonly Vector3[] start = new Vector3[Many]; readonly HashSet<Enemy> met = new(); Sheet wall, wake; bool boss; static readonly List<Wave> all = new(); void OnEnable() => all.Add(this); void OnDisable() { all.Remove(this); wall?.Free(); wake?.Free(); }
    public static bool Stops(Vector3 a, Vector3 b) { foreach (var w in all) { float x = Vector3.Dot(a - w.from, w.way) - w.gone, y = Vector3.Dot(b - w.from, w.way) - w.gone; if (x > 0 != y > 0 && Mathf.Abs(Vector3.Dot(Vector3.Lerp(a, b, x / (x - y)) - w.from, w.side)) < w.wide) return true; } return false; }
    public static Wave Send(int mix, List<Vector3> links, Vector3 way, float power)
    {
        var w = new GameObject("Wave").AddComponent<Wave>(); w.mix = mix; w.power = power; w.way = Vector3.ProjectOnPlane(way, Vector3.up).normalized; w.side = Vector3.Cross(Vector3.up, w.way); var row = new List<Vector3>(links); row.Sort((a, b) => Vector3.Dot(a, w.side).CompareTo(Vector3.Dot(b, w.side))); foreach (var p in row) w.from += p / row.Count; w.half = Mathf.Max(.2f, (Vector3.Dot(row[^1], w.side) - Vector3.Dot(row[0], w.side)) * .5f);
        for (int i = 0; i < Many; i++) { float k = i * (row.Count - 1f) / (Many - 1); int a = Mathf.Min((int)k, row.Count - 2); w.start[i] = Vector3.Lerp(row[a], row[a + 1], k - a); }
        w.wall = new Sheet("Wall", w.transform); w.wake = new Sheet("Wake", w.transform); w.Update(); return w;
    }
    static float Ease(float k) { k = 1 - Mathf.Clamp01(k); return 1 - k * k * k; }
    void Update()
    {
        float dt = Time.deltaTime, was = gone; age += dt; if (age > Charge) gone += dt * Mathf.Lerp(4, 11.5f, (age - Charge) / .4f); if (gone > Far) { Destroy(gameObject); return; }
        float form = Mathf.SmoothStep(0, 1, gone / 1.5f), fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.74f, 1, gone / Far)), high = Mathf.Lerp(.24f, 1.55f + .18f * power, Ease(gone / 3.2f)) * (1 - .55f * fade), flash = Mathf.Clamp01(1 - gone / 1.4f); wide = Mathf.Lerp(half, Broad, Ease(gone / 5)); var c = from + way * gone; c.y = 0; wall.Clear(); wake.Clear();
        for (int i = 0; i < Many; i++)
        {
            float x = i / (Many - 1f) * 2 - 1, roll = .5f + .5f * Mathf.Sin(x * 7 + age * 5) , tall = high * (1 - .42f * x * x) * (.88f + .20f * roll), edge = Mathf.SmoothStep(0, 1, (1 - Mathf.Abs(x)) * 5); var there = c + side * (x * wide) - way * (1.1f * form * x * x); var early = start[i] + way * gone; var foot = Vector3.Lerp(early + Vector3.down * .12f, there, form);
            for (int j = 0; j < Rows; j++) { float v = j / (Rows - 1f); wall.Add(foot + Vector3.up * (tall * v) + way * (tall * (.62f * v * v - .22f * v) * form), new(x * wide * Mathf.Lerp(8, 1.9f, form) + 9, v, Mathf.Lerp(2, 3.4f, form), Mathf.Lerp(.4f, 1.25f, form)), new(flash * .5f, edge * (1 - fade) * (j == 0 ? form : 1), .80f, 1 - fade * .6f)); }
            for (int j = 0; j < 4; j++) { float v = j / 3f; wake.Add(there + Vector3.up * .035f - way * (v * 2.1f * form), new(x * wide * 1.9f + 3, v, 3, 1), new(.15f * (1 - v), edge * (1 - fade) * form * .75f, .5f, 1)); }
        }
        wall.Weave(0, Many, Rows); wake.Weave(0, Many, 4); wall.Draw(mix, new(.10f, 2.1f, 0, 0)); wake.Draw(Spell.Hard(mix) ? Heat(mix) : mix, new(.05f, 1.2f, 0, 0));
        Vector3 On(float x) => c + side * (x * wide) - way * (1.1f * form * x * x); for (shed += dt * 190 * (1 - fade) * form; shed > 1; shed--) { float x = Random.Range(-1f, 1); Effects.Now?.Wisp(mix, On(x) + Vector3.up * (Random.value * high), way * Random.Range(2f, 5) + Vector3.up * Random.Range(.4f, 2.2f), .30f); }
        if ((next -= gone - was) < 0 && gone > .8f && fade < .5f) { next = .50f; if (Spell.Hard(mix)) for (int i = 0; i < 5; i++) { float x = (i + Random.value) / 2.5f - 1; Puff.Rise(mix, On(x) - way * .1f, Random.Range(.8f, 1.5f) * Mathf.Lerp(.5f, 1, form), way); } if (Elements.All[mix].jumps > 0) for (int i = 0; i < 2; i++) { var p = On(Random.Range(-.8f, .8f)); Spell.Bolt(p + Vector3.up * high * 1.3f, p + way * .4f, mix); } Effects.Now?.Stomp(On(Random.Range(-.7f, .7f)), .35f); }
        var alive = Game.Now.rounds.Alive; for (int i = alive.Count - 1; i >= 0; i--) if (i < alive.Count && alive[i] is var e && e && e.Alive && !met.Contains(e))
        {
            var to = e.transform.position - from; float x = Vector3.Dot(to, side) / wide, along = Vector3.Dot(to, way) + 1.1f * form * x * x; if (along < was - .9f || along > gone + .35f || Mathf.Abs(x) * wide > wide + .35f) continue; met.Add(e); Effects.Now?.Impact(mix, e.Chest, way, power, false); Effects.Now?.Break(mix, e.Chest, way, 26, 3.2f, .34f); if (Elements.All[mix].jumps > 0) Spell.Bolt(c + Vector3.up * high, e.Chest, mix); Spell.Work(mix, e, power * Tuning.WaveHurt, way); if (e && e.Alive) e.Stagger(way * Tuning.WaveShove); Game.Now.magic?.Say("burst", e.Chest, power, mix);
        }
        for (int i = Spell.Flying.Count - 1; i >= 0; i--) if (Spell.Flying[i] is var s && s.foe && Mathf.Abs(Vector3.Dot(s.transform.position - from, way) - gone) < .7f && Mathf.Abs(Vector3.Dot(s.transform.position - from, side)) < wide + .3f) s.Pop();
        if (!boss && Game.Now.Boss is var d && d && Vector3.Dot(d.Heart - from, way) < gone + 1.6f) { boss = true; Spell.Send(mix, d.Heart - way * 1.4f, way, power * Tuning.WaveHurt, false); }
    }
    static int Heat(int mix) => mix is 9 or 11 or 8 ? Elements.Fire : mix is 6 or 14 ? Elements.Wind : mix;

}
