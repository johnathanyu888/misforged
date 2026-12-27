using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Spell : Hittable
{
    public int mix, shape, launch; public float power = 1; public bool foe; public Vector3 speed; public int side; public System.Action<Spell> Stolen;
    static readonly int Kind = Shader.PropertyToID("_Kind"), Core = Shader.PropertyToID("_Core"), Edge = Shader.PropertyToID("_Edge"), Seed = Shader.PropertyToID("_Seed"), Gone = Shader.PropertyToID("_Gone"), Wild = Shader.PropertyToID("_Wild"), Trait = Shader.PropertyToID("_Trait"), Drift = Shader.PropertyToID("_Drift"), Grain = Shader.PropertyToID("_Noise"), Shell = Shader.PropertyToID("_Shell");
    static readonly Vector4[] Traits = { default, default, new(1, 0, 0, 0), default, new(0, 1, 0, 0), new(.95f, 0, 0, 0), new(0, .7f, 1, 0), new(.6f, .2f, 0, 0), default, new(0, 0, 0, 1), new(.75f, 0, 0, 0), new(0, 0, 0, 1), new(.4f, 0, 0, 0), new(0, 0, .15f, .4f), new(.6f, 0, .6f, 0), default };
    static readonly float[] Pulls = { 0, -.6f, 0, 0, 7, -.4f, 6, 0, 9.81f, 8, 4, 9.81f, 4, 9.81f, 5, 0 }; static MaterialPropertyBlock paint;
    public static readonly List<Spell> Flying = new(); Elements.Row row; float age, life = 2.4f, size, pull, next, shed; bool burst; readonly HashSet<Enemy> met = new(); MeshRenderer show; Player player; Rounds rounds; Vector3 last; float ground = .02f; Quaternion face; Effects.Ribbon tail, curlA, curlB; bool main; public float Glow => size * Mathf.Clamp01(age * 7) * Mathf.Clamp01((life - age) * 5); public Vector3 Heading => speed;

    public static GameObject Ball(string name, int mix, float size) { var g = new GameObject(name); g.AddComponent<MeshFilter>().sharedMesh = Round(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Game.Now.spellMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var m = new GameObject("Mantle"); m.transform.SetParent(g.transform, false); m.AddComponent<MeshFilter>().sharedMesh = round; var o = m.AddComponent<MeshRenderer>(); o.sharedMaterial = r.sharedMaterial; o.shadowCastingMode = r.shadowCastingMode; Paint(r, mix, 0, .5f); g.transform.localScale = Vector3.one * size; return g; }
    public static bool Hard(int mix) => mix is 6 or 8 or 12 or 13 or 14;
    public static void Paint(Renderer r, int mix, float gone, float wild, Vector3 drift = default)
    {
        Cover(r, mix, gone, wild, drift, 0); if (r.transform.childCount == 0 || !r.transform.GetChild(0).TryGetComponent<MeshRenderer>(out var m)) return; bool hard = Hard(mix); float t = Time.time, beat = 1 + .05f * Mathf.Sin(t * 9 + mix); m.GetComponent<MeshFilter>().sharedMesh = hard ? Crystals() : Round(); m.transform.localRotation = Quaternion.Euler(t * 47, t * (hard ? 70 : 130), 0); m.transform.localScale = Vector3.one * ((hard ? 1.05f : 1.24f) * beat); Cover(m, mix, gone, wild * .6f, drift, hard ? -1 : 1);
    }
    public static void Cover(Renderer r, int mix, float gone, float wild, Vector3 drift, float shell) { var b = paint ??= new(); var e = Elements.All[mix]; b.SetVector(Kind, e.kind); b.SetColor(Core, e.core); b.SetColor(Edge, e.edge); b.SetFloat(Seed, r.GetInstanceID() % 97 * 1.7f); b.SetFloat(Gone, gone); b.SetFloat(Wild, wild); b.SetFloat(Shell, shell); b.SetVector(Trait, Traits[mix]); if (Effects.Noise) b.SetTexture(Grain, Effects.Noise); b.SetVector(Drift, drift == default ? Vector3.up : drift); r.SetPropertyBlock(b); }

    static Mesh crystals, fan, cone;
    public static Mesh Crystals(bool ahead = false)
    {
        if (ahead ? fan : crystals) return ahead ? fan : crystals; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); const int many = 13;
        for (int i = 0; i < many; i++)
        {
            float y = 1 - 2 * (i + .5f) / many, a = i * 2.39996f, s = Mathf.Sqrt(1 - y * y), len = .22f + .20f * (i * 7 % 5 / 4f), wide = .050f + .030f * (i * 3 % 4 / 3f); var d = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s); if (ahead) { float r = .05f + .30f * Mathf.Sqrt((i + .5f) / many); d = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 1).normalized; wide *= .45f; len *= .8f; } var q = Quaternion.FromToRotation(Vector3.up, ahead ? d : (d + new Vector3(Mathf.Sin(i * 5f), Mathf.Sin(i * 3f), Mathf.Cos(i * 4f)) * .28f).normalized); var from = d * (ahead ? .35f + .6f * (i * 5 % 13 / 12f) : .40f); Vector3 root = from - q * Vector3.up * .10f, top = from + q * Vector3.up * len;
            for (int k = 0; k < 5; k++) { Vector3 b0 = from + q * (Quaternion.Euler(0, k * 72, 0) * Vector3.right * wide + Vector3.up * len * .35f), b1 = from + q * (Quaternion.Euler(0, k * 72 + 72, 0) * Vector3.right * wide + Vector3.up * len * .35f); Tri(top, b1, b0); Tri(root, b0, b1); }
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c) { var f = Vector3.Cross(b - a, c - a).normalized; for (int i = 0; i < 3; i++) { t.Add(v.Count); v.Add(i == 0 ? a : i == 1 ? b : c); n.Add(f); } }
        var m = new Mesh { name = "Crystals" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); return ahead ? fan = m : crystals = m;
    }
    public static Mesh Cone()
    {
        if (cone) return cone; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); for (int j = 0; j <= 8; j++) for (int i = 0; i <= 20; i++) { float a = i * Mathf.PI / 10, z = j / 8f, r = .06f + .44f * Mathf.Pow(z, .8f); v.Add(new(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z)); n.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), -.5f).normalized); if (i < 20 && j < 8) { int k = j * 21 + i; t.AddRange(new[] { k, k + 21, k + 1, k + 1, k + 21, k + 22 }); } }
        cone = new Mesh { name = "Cone" }; cone.SetVertices(v); cone.SetNormals(n); cone.SetTriangles(t, 0); return cone;
    }
    static Mesh round; public static Mesh Round()
    {
        if (round) return round; float g = (1 + Mathf.Sqrt(5)) / 2; var v = new List<Vector3> { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) }.ConvertAll(p => p.normalized * .5f); var t = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        for (int k = 0; k < 3; k++) { var mid = new Dictionary<(int, int), int>(); int Mid(int a, int b) { var key = a < b ? (a, b) : (b, a); if (!mid.TryGetValue(key, out int i)) { mid[key] = i = v.Count; v.Add((v[a] + v[b]).normalized * .5f); } return i; } var next = new List<int>(); for (int i = 0; i < t.Count; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2], x = Mid(a, b), y = Mid(b, c), z = Mid(c, a); next.AddRange(new[] { a, x, z, b, y, x, c, z, y, x, y, z }); } t = next; }
        round = new Mesh { name = "Spell" }; round.SetVertices(v); round.SetNormals(v.ConvertAll(p => p.normalized)); round.SetTriangles(t, 0); return round;
    }

    public static Spell Send(int mix, int shape, int launch, Vector3 from, Vector3 way, float power, bool foe, float heavy = 1)
    {
        var g = Ball("Spell", mix, .1f); g.transform.position = from; var s = g.AddComponent<Spell>(); s.mix = mix; s.row = Elements.All[mix]; s.shape = shape; s.launch = launch; s.power = power; s.foe = foe; s.player = Game.Now.player; s.rounds = Game.Now.rounds; s.show = g.GetComponent<MeshRenderer>(); s.last = from; way = way.normalized; s.face = Quaternion.LookRotation(way == Vector3.zero ? Vector3.forward : way);
        s.size = (shape switch { 0 => .16f, 1 => .34f, 2 => .12f, _ => .5f }) * Mathf.Lerp(.9f, 1.5f, (power - 1) / 3); s.speed = way * (shape switch { 0 => 17, 1 => 10, 2 => 11, _ => 0 }) * Mathf.Clamp(heavy, .7f, 1.7f);
        if (launch == 4) { s.life = 5 / Mathf.Max(1, s.speed.magnitude); s.power *= .5f; } if (shape == 3) { s.transform.GetChild(0).gameObject.SetActive(false); s.life = 7; s.transform.position = from + way * 1.6f; s.speed = Vector3.zero; } if (launch == 1 || mix == 11) { var aim = s.Near(from + way * 7, 5)?.Chest ?? from + way * 6; s.transform.position = aim + Vector3.up * 7 - way * 2; s.speed = (aim - s.transform.position).normalized * 14; }
        s.pull = Pulls[mix] * (foe ? .4f : 1); if (s.speed != Vector3.zero) { var there = launch == 1 || mix == 11 ? 7.28f : foe ? (s.player.Head - from).magnitude : s.Near(from + way * 4.5f, 4.5f) is { } goal ? (goal.Chest - from).magnitude : Game.Now.Boss ? (Game.Now.Boss.Heart - from).magnitude : 6; s.speed += Vector3.up * .5f * s.pull * Mathf.Min(there, 9) / s.speed.magnitude; }
        if (launch == 0 && shape != 3) foreach (float a in new[] { -26f, -13f, 13f, 26f }) { var o = Send(mix, shape, 2, from, Quaternion.Euler(0, a, 0) * way, power * .45f, foe, heavy); o.met.UnionWith(s.met); }
        s.main = !foe && power > .7f && launch != 0 && shape != 3; if (s.main && !foe && (shape == 2 || Hard(mix) && mix != 8 && mix != 12)) Puff.Blast(mix, from, way, power); if (shape == 2) for (int i = 0; i < 5; i++) { var o = Send(mix, 0, 2, from + Random.insideUnitSphere * .15f, way + Random.insideUnitSphere * .22f, power * .28f, foe, .8f); o.size = .09f; } s.last = s.transform.position; return s;
    }

    Enemy Near(Vector3 p, float far, HashSet<Enemy> not = null) { Enemy best = null; foreach (var e in rounds.Alive) if (e && e.Alive && (not == null || !not.Contains(e))) { float d = (e.Chest - p).magnitude; if (d < far) { far = d; best = e; } } return best; }
    protected override void OnEnable() { base.OnEnable(); Flying.Add(this); } protected override void OnDisable() { base.OnDisable(); Flying.Remove(this); }

    void Update()
    {
        float dt = Time.deltaTime; age += dt; if (age > life) { if (!burst && shape != 3 && launch != 4) Burst(transform.position); Fade(); return; }
        float grow = Mathf.Clamp01(age * 7); if (shape == 3) { Wall(dt, grow); return; } if (launch == 2 && !foe && shape != 0 && Near(transform.position + speed * .3f, 2.4f) is { } aim) speed = Vector3.RotateTowards(speed, (aim.Chest - transform.position).normalized * speed.magnitude, dt * 1.6f, 0);
        transform.position += speed * dt + Vector3.down * .5f * pull * dt * dt; speed += Vector3.down * pull * dt; if (speed != Vector3.zero) face = Quaternion.LookRotation(speed); bool solid = row.kind.z > .4f; transform.rotation = shape == 1 && solid ? face * Quaternion.Euler(age * 200, 0, 0) : face; transform.localScale = (shape == 0 ? new Vector3(.7f, .7f, 3.4f) : solid ? Vector3.one : new Vector3(.88f, .88f, 1.35f)) * size * grow; Paint(show, mix, 0, shape == 0 ? .25f : .5f, Vector3.up * 2 - speed);
        if (Effects.Now is { } fx) { tail ??= fx.Tail(mix, shape == 0 ? .20f : .28f); fx.Follow(tail, transform.position - speed.normalized * size * .15f, size * (shape == 0 ? .30f : .46f) * grow); if (main) { curlA ??= fx.Tail(mix, .30f); curlB ??= fx.Tail(mix, .30f); for (int i = 1; i <= 2; i++) { var o = face * Quaternion.Euler(0, 0, (age - dt * (1 - i / 2f)) * 1150) * Vector3.right * (size * (.62f + .10f * Mathf.Sin(age * 17))); var c = transform.position - speed * (dt * (1 - i / 2f)); fx.Follow(curlA, c + o, size * .11f * grow, 1.3f); fx.Follow(curlB, c - o, size * .11f * grow, 1.3f); } } }
        for (shed += dt * (26 + size * 110); shed > 1; shed--) Effects.Now?.Wisp(mix, transform.position + Random.insideUnitSphere * size * .4f - speed * dt * Random.value, speed * .22f + Random.insideUnitSphere * .55f, size);
        if (foe) { if (player.GetComponent<PlayerBody>().Hit(last, last + Vector3.up * .01f, transform.position, transform.position + Vector3.up * .01f, size * .4f, out _, out var at)) { rounds.Hurt(1, at, speed); Burst(at); Fade(); return; } }
        else for (int i = rounds.Alive.Count - 1; i >= 0; i--) if (i < rounds.Alive.Count && rounds.Alive[i] is var e && e && e.Alive && !met.Contains(e) && PlayerBody.Closest(last, transform.position, e.transform.position + Vector3.up * .3f, e.Chest + Vector3.up * .35f, out var on) < .26f + size * .5f) { Touch(e, on, speed.normalized, power); if (shape == 1 || launch is 1 or 3) { Burst(on); Fade(); return; } }
        if (Game.Now.Boss is var boss && boss && !foe && boss.Touch(this, last, transform.position)) { Burst(transform.position); Fade(); return; }
        if (Physics.Linecast(last, transform.position, out var hit, 1 << Sword.Stops) && !hit.collider.GetComponentInParent<Enemy>()) { Burst(hit.point); Fade(); return; } if (transform.position.y < ground + size * .3f) { Burst(new(transform.position.x, ground, transform.position.z)); Fade(); return; } last = transform.position;
    }

    void Wall(float dt, float grow)
    {
        transform.rotation = face; ground = 0; transform.position = new(transform.position.x, .85f * grow, transform.position.z); transform.localScale = new Vector3(2.6f, 1.9f, .35f) * grow; Paint(show, mix, Mathf.Clamp01((age - life + 1.2f) / 1.2f), .55f); if (age < life - 1) for (shed += dt * 34; shed > 1; shed--) Effects.Now?.Wisp(mix, transform.position + face * new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-.7f, .6f), 0), Vector3.up * Random.Range(.1f, .8f) + Random.insideUnitSphere * .4f, .32f); if ((next -= dt) > 0) return; next = .5f;
        for (int i = rounds.Alive.Count - 1; i >= 0; i--) if (i < rounds.Alive.Count && rounds.Alive[i] is var e && e && e.Alive) { var p = Quaternion.Inverse(face) * (e.transform.position - transform.position); if (Mathf.Abs(p.x) < 1.5f && Mathf.Abs(p.z) < .8f) Touch(e, e.Chest, face * Vector3.forward * Mathf.Sign(p.z), power * .5f); } for (int i = Flying.Count - 1; i >= 0; i--) if (Flying[i] is var s && s.foe && !s.burst && (s.transform.position - transform.position).magnitude < 1.6f) { s.Burst(s.transform.position); s.Fade(); }
    }

    void Touch(Enemy e, Vector3 at, Vector3 way, float much, int jumps = -1)
    {
        met.Add(e); Work(mix, e, much, way); Effects.Now?.Break(mix, at, way * .8f, 12, 2.2f, .22f); if (jumps < 0) jumps = row.jumps; if (jumps > 0 && Near(at, 4.5f, met) is { } other) { Bolt(at, other.Chest, mix); Touch(other, other.Chest, (other.Chest - at).normalized, much * .7f, jumps - 1); }
    }
    public static void Work(int mix, Enemy e, float much, Vector3 way)
    {
        var r = Elements.All[mix]; if (r.slow > 0) e.slowed = Mathf.Max(e.slowed, r.slow); if (r.hold > 0) e.held = Mathf.Max(e.held, r.hold); if (r.blind > 0) e.blind = Mathf.Max(e.blind, r.blind); if (r.burn > 0) e.burning = Mathf.Max(e.burning, r.burn);
        bool brittle = e.frozen > 0; if (r.freeze > 0) { e.frozen = Mathf.Max(e.frozen, r.freeze * Mathf.Min(1.2f, much)); if (!brittle) Effects.Now?.Break(Elements.Water | Elements.Wind, e.Chest, Vector3.up * .3f, 20, 1.2f, .3f); } e.Harm(r.hurt * much * (brittle ? 2.5f : 1), way * r.push * .5f); if (e.Alive && r.push > 1.5f) e.Stagger(way * r.push * .35f);
    }
    public static void Bolt(Vector3 a, Vector3 b, int mix = Elements.Fire | Elements.Wind) => Effects.Now?.Bolt(a, b, Elements.All[mix].edge);
    static readonly Collider[] around = new Collider[24]; static void Push(Vector3 at, float wide, float force)
    {
        int n = Physics.OverlapSphereNonAlloc(at, wide, around, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var b = around[i].attachedRigidbody; around[i] = null; if (!b || b.isKinematic || b.GetComponentInParent<Item>() || b.GetComponentInParent<Sword>()) continue; var to = b.worldCenterOfMass - at; b.AddForce(Vector3.ClampMagnitude((to.normalized + Vector3.up * .35f) * force * (1 - .7f * Mathf.Clamp01(to.magnitude / wide)), 6 * b.mass), ForceMode.Impulse); }
    }

    void Burst(Vector3 at)
    {
        if (burst) return; burst = true; float wide = shape == 1 || mix is 11 or 14 or 15 ? 1.7f * Mathf.Sqrt(Mathf.Max(power, .5f)) * (mix == 14 ? 1.8f : 1) : .6f; var off = at.y < .1f ? Vector3.up * .7f : speed.normalized * -.35f + Vector3.up * .15f; Effects.Now?.Break(mix, at, off, shape == 1 ? 36 : 12, shape == 1 ? 3 : 1.9f, shape == 1 ? .42f : .2f); Effects.Now?.Impact(mix, at, speed, power, shape == 1 || mix is 11 or 14 or 15); if (shape == 1 || row.push > 4) Push(at, wide + .8f, row.push * power * 2.2f); Game.Now.magic?.Say("burst", at, power);
        if (foe) return; for (int i = rounds.Alive.Count - 1; i >= 0; i--) if (i < rounds.Alive.Count && rounds.Alive[i] is var e && e && e.Alive && !met.Contains(e) && (e.Chest - at).magnitude < wide + .5f) Touch(e, e.Chest, (e.Chest - at).normalized, power * .7f); if (mix is 9 or 7 or 1 && at.y < .4f && shape != 0) Patch.Make(mix, at, power);
    }
    void Fade() { Destroy(gameObject); }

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
    public static void Shock(int mix, Vector3 at, float wide) => Make("Shock", Spell.Round(), mix, 1, at, Random.rotation, Vector3.one * wide * .25f, Vector3.one * wide, .20f, .2f, Vector3.up);
    public static void Blast(int mix, Vector3 at, Vector3 way, float power)
    {
        way = way.normalized; float far = 1.7f + .4f * power; Make("Blast", Spell.Cone(), mix, 1, at + way * .10f, Quaternion.LookRotation(way), new(.25f, .25f, .25f), new(far * .75f, far * .75f, far), .42f, .25f, -way * 2); if (Spell.Hard(mix)) Make("Shards", Spell.Crystals(true), mix, -1, at + way * .15f, Quaternion.LookRotation(way), Vector3.one * .3f, new(far * .9f, far * .9f, far * 1.15f), .36f, .5f, way);
        for (int i = 0; i < 16; i++) Effects.Now?.Wisp(mix, at + way * .15f, (way + Random.insideUnitSphere * .32f) * Random.Range(4f, 10), .22f);
    }
    public static void Crystal(int mix, Vector3 at, float wide) { var p = Make("Crystals", Spell.Crystals(), mix, -1, at, Quaternion.Euler(Random.Range(-12, 12), Random.value * 360, 0), Vector3.one * wide * .1f, new Vector3(1.5f, 1, 1.5f) * wide, 9, .88f, Vector3.up); cold.Enqueue(p); while (cold.Count > 6) if (cold.Dequeue() is var old && old) old.age = Mathf.Max(old.age, old.life * old.hold); }
    void Update()
    {
        age += Time.deltaTime; float k = age / life; if (k >= 1) { Destroy(gameObject); return; } float grow = Mathf.Min(1, life > 1 ? age * 6 : k * 1.15f); transform.localScale = Vector3.Lerp(small, big, 1 - (1 - grow) * (1 - grow) * (1 - grow)); Spell.Cover(show, mix, Mathf.InverseLerp(hold, 1, k), .4f, drift, shell);
    }
}

public class Patch : MonoBehaviour
{
    int mix; float power, age, next, shed;
    public static void Make(int mix, Vector3 at, float power) { var p = new GameObject("Patch").AddComponent<Patch>(); p.mix = mix; p.power = power; p.transform.position = at; }
    void Update()
    {
        float dt = Time.deltaTime; age += dt; if (age > 5) { Destroy(gameObject); return; } bool storm = mix == 7; var row = Elements.All[mix]; var c = transform.position + (storm ? Vector3.up * 3.2f : Vector3.zero);
        for (shed += dt * (storm ? 44 : 34); shed > 1; shed--) { var q = Random.insideUnitCircle * 1.3f; Effects.Now?.Wisp(mix, c + new Vector3(q.x, .03f, q.y), storm ? Random.insideUnitSphere * .4f : Vector3.up * Random.Range(.4f, 1.3f), storm ? .45f : .28f); } if ((next -= dt) > 0) return; next = storm ? .8f : .5f;
        var alive = Game.Now.rounds.Alive; for (int i = alive.Count - 1; i >= 0; i--) if (i < alive.Count && alive[i] is var e && e && e.Alive && Vector3.ProjectOnPlane(e.transform.position - transform.position, Vector3.up).magnitude < 1.8f) { if (storm) Spell.Bolt(c, e.Chest); Spell.Work(storm ? 3 : 1, e, .3f * power, Vector3.zero); }
    }
}
