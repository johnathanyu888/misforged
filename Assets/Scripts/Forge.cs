using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Forge : MonoBehaviour
{
    public Transform top; public Metal metal = new(new SwordData()); public readonly float[] pot = new float[4]; public Item box, hammer, knife, tongs, blank, handle; public SwordData made; public float heat; public float[] rings; public int wood; public float length, roll; public bool Clamped => rings != null;
    public int Shaped { get; private set; } float shapeAt; void Cut_() { if (Time.time > shapeAt) { shapeAt = Time.time + .25f; Shaped++; } }
    public float Bench0 => Clamped ? Bench + rings.Max() * .7f : 0;
    public event System.Action<string, Vector3, float> Did; public readonly List<SwordData> rack = new(); public event System.Action Changed;

    static readonly Vector3 Barrel = new(8.4f, .85f, 2.9f), Fire = new(10, 1.5f, 0); public static readonly Vector3 Pile = new(5.0f, 0, 3.5f); const float BoxSize = .5f; const float Bench = .036f, Water = .757f, HeadKg = .9f, Near = .17f, Front = .355f - Near, Back = -.355f - Near;
    Game game; Player player; Mesh soft, hold; MeshRenderer softLook; GameObject clamp, pool; Material softMat, blankMat, dotMat; LineRenderer stream; Transform dot, rackAt; readonly Dictionary<Item, SwordData> hung = new(); float redraw, struck, joining = -1, sworded, snug = 1; int guard = -1; public readonly Item[] guards = new Item[3]; public bool Guarded => guard >= 0; Item part; bool woodChanged; float poured, refill; bool dipped;
    readonly Vector3[] fall = new Vector3[16]; float flowing, head, tail = 9, dropT, dropDown; Vector3 lipAt, innerAt, outAt; public float Flowing => flowing; public bool Landing => flowing > 0 && head >= dropT; Hand[] both; Hand[] Both => both ??= new[] { player.right, player.left }; float Full => pot[0] + pot[1] + pot[2] + pot[3]; Bits bits; bool told, warned;

    public static Forge Make(Game game, Player player, Dictionary<string, GameObject> scene)
    {
        var f = new GameObject("Forge").AddComponent<Forge>(); f.game = game; f.player = player; var slab = scene["ForgingSlab"].transform; f.top = new GameObject("Top").transform; f.top.SetParent(f.transform); f.top.SetPositionAndRotation(slab.TransformPoint(new Vector3(.19f, .851f, Near)), slab.rotation);
        slab.GetComponent<MeshRenderer>().sharedMaterial = game.slabMat; scene["ForgingBox"].SetActive(false); scene["MoltenPool"].SetActive(false); f.rackAt = scene["SwordRack"].transform;
        f.box = f.Tool("ForgingBox", slab.TransformPoint(new Vector3(-.56f, .85f, .02f)), slab.rotation, BoxSize); f.box.keep = true; f.box.pair = .385f; f.box.grip = new(-.385f, .243f, 0); f.pool = Look("Molten", game.Prop("MoltenPool"), game.hot, f.box.transform); f.pool.SetActive(false);
        f.hammer = f.Tool("Hammer", slab.TransformPoint(new Vector3(.40f, .86f, -.17f)), slab.rotation * Quaternion.Euler(0, 0, -90)); f.hammer.shaft = true; f.hammer.grip = new(0, -.065f, 0); f.hammer.thick = .017f; f.hammer.rest = Quaternion.Euler(0, 90, 0); f.hammer.head = .265f; f.hammer.Ground = f.Ground; f.hammer.Landed = f.Landed; f.hammer.slant = Gauntlet.Tool; f.knife = f.Tool("CarvingKnife", slab.TransformPoint(new Vector3(.02f, .86f, -.17f)), slab.rotation * Quaternion.Euler(0, 0, 90)); f.knife.shaft = true; f.knife.slant = Gauntlet.Tool;
        f.tongs = Look("Tongs", Tongs(0), game.bladeMat, null).AddComponent<Item>(); f.tongs.GetComponent<MeshRenderer>().enabled = false; f.tongs.jaws = true; f.arms = new[] { Look("Left arm", Tongs(-1), game.bladeMat, f.tongs.transform).transform, Look("Right arm", Tongs(1), game.bladeMat, f.tongs.transform).transform }; foreach (var a in f.arms) a.localPosition = Pivot; f.tongs.kind = "Tongs"; f.tongs.tool = f.tongs.shaft = true; f.tongs.home = slab.TransformPoint(new Vector3(-.36f, .868f, -.22f)); f.tongs.homeTurn = slab.rotation * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 0, 90); f.tongs.transform.SetPositionAndRotation(f.tongs.home, f.tongs.homeTurn); f.tongs.Put = _ => { f.Unclasp(); return false; };
        var names = new[] { "GuardBar", "GuardRound", "GuardWings" }; for (int i = 0; i < 3; i++) f.guards[i] = f.Tool(names[i], slab.TransformPoint(new Vector3(-.08f + i * .27f, .87f, -.32f)), slab.rotation * Quaternion.Euler(90, 0, 0));
        f.softMat = new Material(game.bladeMat); f.softMat.SetFloat("_Flat", 1); f.soft = new Mesh { name = "Soft metal" }; f.softLook = Look("Soft metal", f.soft, f.softMat, f.top).GetComponent<MeshRenderer>(); f.softLook.enabled = false;
        f.stream = f.Line(.021f); f.stream.widthCurve = new AnimationCurve(new Keyframe(0, 1.7f), new Keyframe(.13f, 1.45f), new Keyframe(.24f, .85f), new Keyframe(.5f, .52f), new Keyframe(1, .36f)); f.stream.startColor = new(1, .86f, .54f); f.stream.endColor = new(1, .80f, .42f); { var m = f.pool.GetComponent<MeshFilter>().mesh; var c = new Color[m.vertexCount]; var v = m.vertices; float far = m.bounds.extents.x; for (int i = 0; i < c.Length; i++) c[i] = Color.Lerp(new(1, .86f, .54f), new(1, .68f, .26f), Mathf.Abs(v[i].x) / far * .8f + .2f * Mathf.Repeat(i * .618f, 1)); m.colors = c; } f.bits = new Bits(f, Look("Bits", new Mesh { name = "Bits" }, game.timberMat, f.transform)); f.Fill(); f.dotMat = new Material(game.hot); f.dot = Look("Balance", Ball(), f.dotMat, f.top).transform; f.dot.localScale = Vector3.one * .014f; f.dot.gameObject.SetActive(false); f.Stock(); return f;
    }
    LineRenderer Line(float w) { var l = new GameObject("Line").AddComponent<LineRenderer>(); l.transform.SetParent(transform); l.sharedMaterial = game.hot; l.widthMultiplier = w; l.numCapVertices = 3; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false; l.startColor = l.endColor = new(1, .5f, .12f); return l; }
    static Mesh ball; static Mesh Ball() { if (ball) return ball; var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball = g.GetComponent<MeshFilter>().sharedMesh; g.SetActive(false); Destroy(g); return ball; }
    static GameObject Look(string name, Mesh m, Material mat, Transform on) { var g = new GameObject(name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
    Item Tool(string mesh, Vector3 at, Quaternion turn, float size = 1) { var g = Look(mesh, game.Prop(mesh), game.Look(mesh), null); g.transform.SetPositionAndRotation(at, turn); g.transform.localScale = Vector3.one * size; var i = g.AddComponent<Item>(); i.kind = mesh; i.tool = true; i.home = at; i.homeTurn = turn; return i; }
    void Do(string what, Vector3 at, float much = 1) => Did?.Invoke(what, at, much);

    public void Stock()
    {
        int ore = Item.All.Count(i => i.kind == "Bronze"), pine = Item.All.Count(i => i.kind == "Pine"); for (; ore < 3; ore++) game.Drop("Bronze", Pile + new Vector3(ore * .3f - .3f, .25f, .25f)); for (; pine < 2; pine++) game.Drop("Pine", Pile + new Vector3(pine * .35f - .2f, .3f, -.3f));
    }
    public void Gather(int round)
    {
        foreach (var i in Item.All.Where(i => !i.tool && i.by == null).ToArray()) { i.body.isKinematic = false; i.transform.position = i.home = Pile + new Vector3(Random.Range(-.5f, .5f), .4f + Random.value * .5f, Random.Range(-.5f, .5f)); i.body.linearVelocity = Vector3.zero; }
        string old = round < 2 ? "Bronze" : round < 5 ? "Iron" : "Steel"; for (int k = 0; k < 2; k++) game.Drop(old, Pile + new Vector3(k * .2f, .9f, 0)); game.Drop(round < 3 ? "Pine" : round < 6 ? "Oak" : "Yew", Pile + Vector3.up * 1.1f); Effects.Now?.Burst(Pile + Vector3.up * .4f, new(2.6f, 1.6f, .6f), 40, 1.6f);
    }

    public bool Over(Vector3 at) { var p = top.InverseTransformPoint(at); return p.y is < .24f and > -.3f && Mathf.Abs(p.x) < .8f && Mathf.Abs(p.z) < .5f; }
    public bool Done => metal.Any && (metal.data.stone ? metal.data.Keen >= .7f || metal.data.thisHeat >= 9 : metal.heat <= .2f); public float Room => Clamped ? .13f : Done ? .28f : .16f;
    public float FarFrom(Vector3 at)
    {
        var p = top.InverseTransformPoint(at); if (Mathf.Abs(p.x) > 1.1f || Mathf.Abs(p.z) > .9f || p.y > .5f || p.y < -.15f) return 9; if (Clamped) return (p - new Vector3(Mathf.Clamp(p.x, -length * .5f, length * .5f), .03f, 0)).magnitude; bool ringed = metal.data.rings is { Length: > 0 };
        if (!metal.Any || metal.data.Volume < Stuff.Lump * .4f || metal.wet > .4f) return 9; int first = ringed ? System.Array.FindIndex(metal.data.metal, t => t > SwordData.Thinnest) / SwordData.V + 12 : SwordData.U; float best = 81; for (int u = 0; u < first && u < SwordData.U; u++) for (int v = 0; v < SwordData.V; v++) if (metal.data.metal[u * SwordData.V + v] > SwordData.Thinnest) best = Mathf.Min(best, (Metal.Place(u, v) - p).sqrMagnitude); best = Mathf.Sqrt(best); return !ringed && metal.heat > .2f && best > .10f ? 9 : best;
    }
    bool shines; public void Light(bool on) { if (shines == on) return; shines = on; softLook.sharedMaterials = on ? new[] { softMat, game.haloMat } : new[] { softMat }; }
    public bool Grab(Hand h, bool easy)
    {
        if (h.tracked) { if (FarFrom(h.palm) > Room + .04f) return false; if (Clamped) TakeHandle(h); else if (metal.data.rings is not { Length: > 0 } && metal.heat > .2f) Burned(h, h.palm + Vector3.down * .1f); else return Lift(h); return true; }
        var p = top.InverseTransformPoint(h.palm); if (p.y > (h.tracked ? .18f : .45f) || Mathf.Abs(p.x) > .85f || Mathf.Abs(p.z) > .6f) return false;
        if (Clamped && Mathf.Abs(p.x) < length * .5f + .12f && Mathf.Abs(p.z) < .16f) { TakeHandle(h); return true; }
        if (metal.data.Volume < Stuff.Lump * .4f || metal.wet > .4f) return false; int end = 0; float best = 9; for (int u = 0; u < SwordData.U; u++) for (int v = 0; v < SwordData.V; v++) if (metal.data.metal[u * SwordData.V + v] > SwordData.Thinnest) { float d = (Metal.Place(u, v) - new Vector3(p.x, 0, p.z)).magnitude; if (d < best) { best = d; end = u; } }
        if (best > .16f) return false; if (metal.data.rings is not { Length: > 0 }) { if (metal.heat > .2f) Burned(h, h.palm + Vector3.down * .1f); else Lift(h); return true; }
        int first = System.Array.FindIndex(metal.data.metal, t => t > SwordData.Thinnest) / SwordData.V; return (easy || end < first + 12) && Lift(h);
    }
    void Burned(Hand h, Vector3 from) { h.Flinch(from); Effects.Now?.Burst(h.palm, new(3, 1.1f, .2f), 16, 1.2f, .004f, .15f); for (int i = 0; i < 6; i++) Effects.Now?.Dust(h.palm, Vector3.up * .8f + Random.insideUnitSphere * .3f, new Color(.5f, .52f, .58f) * .2f, .6f, .06f); Do("burn", h.palm); Hint.Say("Too hot to touch. Shape it with the hammer, lift it with the tongs."); }

    static readonly Vector3 Pivot = new(0, .15f, 0); Transform[] arms; float clutched; public float Squeeze { get; private set; } = 1; bool opened, biting; float idle;
    static Mesh Tongs(int only)
    {
        var v = new List<Vector3>(); var t = new List<int>(); void Bar(Vector3 a, Vector3 b, float w, float z) { var side = Vector3.Cross((b - a).normalized, Vector3.forward) * w; var deep = Vector3.forward * w; int[] f = { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0 }; var c = new[] { a - side - deep, a + side - deep, a + side + deep, a - side + deep, b - side - deep, b + side - deep, b + side + deep, b - side + deep }; foreach (int i in f) { t.Add(v.Count); v.Add(c[i] + Vector3.forward * z); } }
        foreach (int s in new[] { -1, 1 }) { if (only == -s) continue; float z = s * .0045f; Bar(new(-s * .016f, -.13f, 0), new(-s * .012f, .02f, 0), .0055f, z); Bar(new(-s * .012f, .02f, 0), new(0, .15f, 0), .0055f, z); Bar(new(0, .15f, 0), new(s * .022f, .20f, 0), .006f, z); Bar(new(s * .022f, .20f, 0), new(s * .010f, .30f, 0), .006f, z); } if (only >= 0) Bar(new(0, .142f, 0), new(0, .158f, 0), .009f, 0); if (only != 0) for (int k = 0; k < v.Count; k++) v[k] -= Pivot;
        var m = new Mesh { name = "Tongs" }; m.SetVertices(v); m.SetTriangles(t, 0); m.SetColors(v.ConvertAll(_ => new Color(.40f, .39f, .40f, .6f))); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    float clasping;
    void Clasp(float dt)
    {
        var h = tongs.by; bool real = h != null && h.tracked, carries = blank && blank.on == tongs; Squeeze = Mathf.MoveTowards(Squeeze, h == null ? .4f : real ? Mathf.InverseLerp(.34f, .56f, h.Curl4) : 1, dt * 9); clutched = h == null ? 0 : clutched + dt; if (Squeeze < .45f && (!real || clutched > .45f)) opened = true;
        float wide = Mathf.Lerp(11, carries ? 2 : 0, Squeeze); arms[0].localRotation = Quaternion.Euler(0, 0, wide); arms[1].localRotation = Quaternion.Euler(0, 0, -wide); if (h == null) { clasping = 0; opened = biting = false; return; }
        if (Squeeze > .8f != biting) { biting = !biting; if (real) { Sounds.Now?.Play("press", tongs.transform.position, .5f, biting ? .8f : 1.2f); } } if (carries) { if (real && Squeeze < .3f) { opened = true; Let(); } return; }
        var jaws = tongs.transform.TransformPoint(0, .29f, 0); bool on; if (blank) on = blank.by == null && PlayerBody.Closest(blank.transform.position, blank.transform.TransformPoint(0, made.reach, 0), jaws, jaws + Vector3.up * .01f, out _) < .09f; else { var p = top.InverseTransformPoint(jaws); on = false; if (metal.wet <= .3f && p.y < .08f) for (int i = 0; i < 25 && !on; i++) on = metal.Thick(p + new Vector3(i % 5 - 2, 0, i / 5 - 2) * .0175f) > SwordData.Thinnest; }
        if (hammer.by != null) { clasping = 0; opened = false; return; } bool ready = !real || opened && Squeeze > .75f; idle = real && on && !opened && !game.rounds.Fighting ? idle + dt : 0; if (idle > 1.2f) { idle = -4; Hint.Say("Loosen your grip to open the tongs, then squeeze.", 3.5f); }
        clasping = on && ready ? clasping + dt : 0; if (clasping < (real ? .06f : .25f)) return; clasping = 0; if (!blank && !Lift(null)) return; opened = false; blank.Clasp(tongs, .27f); Do("clasp", jaws);
    }
    void Let() { var i = blank; i.on = null; Do("clang", i.transform.position, .3f); if (!PutBlank(i)) i.Loosen(Vector3.zero, Vector3.zero); }
    void Unclasp() { if (!blank || !blank.on) return; blank.on = null; if (!PutBlank(blank)) blank.Loosen(Vector3.zero, Vector3.zero); }
    bool Moving => blank && (blank.by != null || blank.on);
    public bool Lift(Hand h, out Item got) { bool ok = Lift(h); got = ok ? blank : null; return ok; }
    bool Lift(Hand h)
    {
        var d = metal.data; if (!d.Build()) { Hint.Say("Too small to be a blade. Pour more metal."); return false; } made = d; heat = metal.heat; dipped = d.rings is { Length: > 0 } || d.dips > 1; Blank(h); metal = new Metal(new SwordData()); softLook.enabled = false; Do("lift", h?.palm ?? tongs.transform.position); return true;
    }
    void Blank(Hand h)
    {
        var g = made.Model(game, out blankMat, made.rings != null && made.rings.Length > 0); blank = g.AddComponent<Item>(); blank.kind = "Blade"; blank.shaft = blank.roams = true; blank.thick = made.rings is { Length: > 0 } ? made.Thick : .008f; blank.tool = true; blank.grip = made.rings is { Length: > 0 } ? Sword.Grip : new(0, .03f, 0); blank.home = top.TransformPoint(new(-.45f, .02f, -.17f)); blank.homeTurn = top.rotation * Quaternion.Euler(0, 0, -90) * Quaternion.Euler(0, 90, 0); blank.Put = PutBlank; quench = new(9, 1, 0, 0); blankMat.SetFloat("_Heat", heat); blank.Refuse = who => { if (heat < .2f || made.rings is { Length: > 0 }) return false; Burned(who, blank.transform.position); return true; }; if (h != null) blank.Take(h); else blank.transform.SetPositionAndRotation(tongs.transform.position, tongs.transform.rotation);
    }
    bool PutBlank(Item i)
    {
        var p = top.InverseTransformPoint(i.transform.position); if (heat < .3f && !made.stone || Clamped || p.y > .5f || Mathf.Abs(p.x) > 1 || Mathf.Abs(p.z) > .6f || metal.data.Volume > 1e-6f) return false; metal = new Metal(made) { heat = heat }; made = null; blank = null; Destroy(i.gameObject); return true;
    }
    public void TakeHandle(Hand h)
    {
        Shafted(rings, wood, length); handle.Take(h); Destroy(clamp); clamp = null; rings = null; Do("handle", h.palm);
    }
    void Shafted(float[] rings, int wood, float length)
    {
        var d = new SwordData { rings = rings, wood = wood, length = length }; var g = Look("Handle", d.Grip(), wood == 3 ? game.moonMat : game.timberMat, null); if (Guarded) Look("Guard", game.Prop(guards[guard].kind), game.swordMat, g.transform).transform.localPosition = new(0, -.008f, 0);
        handle = g.AddComponent<Item>(); handle.kind = "Handle"; handle.tool = true; handle.shaft = true; handle.grip = Sword.Grip; handle.thick = d.Thick; handle.home = top.TransformPoint(new(.1f, .03f, -.18f)); handle.homeTurn = top.rotation * Quaternion.Euler(0, 0, -90); kept = (rings, wood, length);
    }
    (float[] rings, int wood, float length) kept;
    public void Fit(int which, float firm = 1)
    {
        var old = handle; var h = old.by; guard = which; snug = firm; Shafted(kept.rings, kept.wood, kept.length); handle.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation); if (h != null) { h.held = null; old.by = null; } Destroy(old.gameObject); if (h != null) handle.Take(h); else handle.Home();
    }

    public bool Aim(Ray ray, out Vector3 at, out bool barrel)
    {
        barrel = false; at = default; if (blank && new Bounds(new(Barrel.x, .65f, Barrel.z), new(.86f, 1.4f, .86f)).IntersectRay(ray, out float w) && w < (game.player.Desk ? 4 : 2.2f)) { at = Barrel; barrel = true; return true; }
        float y = Clamped ? Bench + rings.Max() * .7f : .004f; if (!new Plane(top.up, top.TransformPoint(Vector3.up * y)).Raycast(ray, out float d) || d > (game.player.Desk ? 3.6f : 1.75f)) return false; at = ray.GetPoint(d); var p = top.InverseTransformPoint(at); if (p.x < -.95f || p.x > .62f || p.z > Front || p.z < Back) return false; if (!Clamped) at = top.TransformPoint(new(p.x, metal.Thick(p), p.z)); return true;
    }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; if ((refill -= dt) < 0) { refill = 3; Stock(); }
        Melt(dt); Smelt(dt); foreach (var h in Both) Scald(h); Steady(); Clasp(dt); Carve(dt); Dip(dt); Reheat(dt); Lays(); Crystal(); Join(dt); Slosh(dt); bits.Step(dt); if (metal.wet > 0) metal.Run(dt); metal.heat = Metal.Air(metal.heat, metal.thick, dt);
        if (metal.changed && (redraw -= dt) < 0) { redraw = 1 / 36f; metal.Draw(soft); softLook.enabled = metal.Any; } softMat.SetFloat("_Heat", metal.heat); softMat.SetFloat("_Stone", metal.data.stone ? 1 : 0); Balance(); if (woodChanged) { woodChanged = false; Rebuild(); } Hop(dt);
    }

    void Melt(float dt)
    {
        var mouth = box.transform.TransformPoint(0, .16f, 0); foreach (var i in Item.All) { int m = System.Array.IndexOf(Stuff.MetalNames, i.kind); if (m < 0 || (i.transform.position - mouth).magnitude > (i.by != null ? .24f : .20f)) continue; if (Full + ores.Sum(o => (1 - o.done) * o.rich) * Stuff.Lump > Stuff.Lump * 6.5f) { Hint.Say("The box is full. Pour some out."); break; } Feed(i, m, mouth); break; }
        float total = Full; pool.SetActive(total > 1e-7f); pool.transform.localPosition = Vector3.up * Level; if (total > 0 && Random.value < dt * 5) Effects.Now?.Spark(mouth, Vector3.up * .5f + Random.insideUnitSphere * .2f, new(3, 1.2f, .2f), .8f, .004f);
        float tilt = Vector3.Angle(box.transform.up, Vector3.up); Level_(tilt); Vector3 lip = mouth; foreach (var c in new Vector3[] { new(-.38f, .31f, 0), new(.38f, .31f, 0), new(0, .31f, -.22f), new(0, .31f, .30f) }) { var edge = box.transform.TransformPoint(c); if (edge.y < lip.y) lip = edge; }
        float spills = Mathf.Lerp(60, 34, Mathf.Sqrt(Mathf.Clamp01(total / (Stuff.Lump * 4)))), open = box.by == null || total <= 1e-8f ? 0 : Mathf.InverseLerp(spills, spills + 38, tilt); var p = top.InverseTransformPoint(lip); bool on = Mathf.Abs(p.x) < .53f && p.z < Front - .02f && p.z > -.29f && p.y > -.05f; if (open > 0 && Clamped && on) { Hint.Say("Take the wood off the slab first."); open = 0; } if (!on) open = 0;
        flowing = Mathf.MoveTowards(flowing, open > 0 ? Mathf.Max(open, .12f) : 0, dt * 2.4f); if (flowing <= 0) { head = 0; tail += dt; if (tail < dropT) Draw(tail, dropT, .10f); else stream.enabled = false; return; }
        tail = 0; float down = Mathf.Max(.01f, p.y - metal.Thick(p)); var away = Vector3.ProjectOnPlane(lip - box.transform.position, Vector3.up).normalized; outAt = away * (.18f + .30f * flowing); dropT = Mathf.Sqrt(2 * down / 9.81f); dropDown = down; lipAt = lip + Vector3.up * .006f; innerAt = Vector3.Lerp(pool.transform.position, lipAt, .62f); var drift = top.InverseTransformDirection(outAt * dropT); var q = new Vector3(Mathf.Clamp(p.x + drift.x, -.53f, .53f), 0, Mathf.Clamp(p.z + drift.z, -.29f, Front - .03f)); outAt = top.TransformVector(new(q.x - p.x, 0, q.z - p.z)) / dropT; outAt.y = 0; head += dt; Draw(0, head, flowing);
        if (head < dropT) return; float go = Mathf.Min(total, Stuff.Lump * 2.2f * dt * flowing); for (int m = 0; m < 4; m++) if (pot[m] > 0) { float part = go * pot[m] / total; pot[m] = Mathf.Max(0, pot[m] - part); metal.Pour(q, part, m); } if (total - go < 1e-8f) System.Array.Clear(pot, 0, 4); metal.heat = 1; var land = fall[^1]; if (Random.value < dt * 26) Effects.Now?.Spark(land, Random.insideUnitSphere * .45f + Vector3.up * .8f, new(3.2f, 1.4f, .3f), .45f, .003f, true); if ((poured += dt) > .12f) { poured = 0; Do("pour", land); }
        void Draw(float from, float to, float much)
        {
            to = Mathf.Min(to, dropT); stream.enabled = true; stream.widthMultiplier = .030f * Mathf.Sqrt(much); stream.positionCount = fall.Length; bool whole = from <= 0; for (int i = 0; i < fall.Length; i++) { float s; if (whole && i < 3) { fall[i] = Vector3.Lerp(innerAt, lipAt, i / 3f) + Vector3.up * (.004f * Mathf.Sin(i / 3f * Mathf.PI)); continue; } s = Mathf.Lerp(from, to, whole ? (i - 3f) / (fall.Length - 4f) : i / (fall.Length - 1f)); float k = s / dropT, wave = .0035f * k; fall[i] = lipAt + outAt * s + Vector3.down * (dropDown * k * k) + new Vector3(Mathf.Sin(Time.time * 13 - s * 40), 0, Mathf.Cos(Time.time * 11 - s * 33)) * wave; } stream.SetPositions(fall);
        }
    }
    void Level_(float tilt)
    {
        if (!pool.activeSelf) return; var up = box.transform.up; float turn = Mathf.Min(tilt, 24); pool.transform.rotation = (tilt > .5f ? Quaternion.AngleAxis(turn, Vector3.Cross(up, Vector3.up)) : Quaternion.identity) * box.transform.rotation; var low = Vector3.ProjectOnPlane(Vector3.down, up); pool.transform.position += low * (.035f * turn / 24) + up * (.05f * turn / 24);
    }

    void Scald(Hand h)
    {
        if (h.held || h.Hurting || metal.heat < .3f || Clamped || !metal.Any || (h.palm - top.position).sqrMagnitude > 1) return;
        for (int k = 5; k < 26; k += 5) { var p = top.InverseTransformPoint(h.points[k]); if (p.y > -.06f && p.y < metal.Thick(p) + .004f && metal.Thick(p) > SwordData.Thinnest) { Burned(h, top.TransformPoint(new(p.x, 0, p.z))); return; } }
    }

    class Ore { public Transform at; public int metal; public float rich, done, high; public Material look; public Vector3 spot; }
    readonly List<Ore> ores = new(); static readonly int Molten = Shader.PropertyToID("_Melt");
    void Feed(Item i, int m, Vector3 mouth)
    {
        if (i.by != null) i.by.held = null; var mesh = i.GetComponent<MeshFilter>().sharedMesh; var g = Look("Melting ore", mesh, new Material(game.smeltMat), box.transform); var o = new Ore { at = g.transform, metal = m, rich = i.rich, look = g.GetComponent<MeshRenderer>().sharedMaterial, spot = new((ores.Count % 3 - 1) * .16f, 0, (ores.Count % 2 - .5f) * .10f) };
        g.transform.rotation = i.transform.rotation; g.transform.localScale = i.transform.localScale / BoxSize; o.high = mesh.bounds.size.y * i.transform.localScale.y; ores.Add(o); Destroy(i.gameObject); Effects.Now?.Burst(mouth, new(3, 1.3f, .25f), 26, 1.1f); Do("melt", mouth);
    }
    void Smelt(float dt)
    {
        for (int k = ores.Count - 1; k >= 0; k--)
        {
            var o = ores[k]; float go = Mathf.Min(dt / Tuning.SmeltTime, 1 - o.done); o.done += go; pot[o.metal] += Stuff.Lump * go * o.rich; float line = box.transform.TransformPoint(0, Level, 0).y, e = o.done * o.done;
            o.at.position = new(o.at.position.x, line + o.high * (.42f - 1.05f * e), o.at.position.z); var flat = box.transform.TransformPoint(o.spot.x, Level, o.spot.z); o.at.position = new(flat.x, o.at.position.y, flat.z); o.look.SetVector(Molten, new(o.done, line, o.high, 0));
            if (Random.value < dt * 16) Effects.Now?.Spark(new Vector3(flat.x, line + .01f, flat.z) + Random.insideUnitSphere * .02f, Vector3.up * Random.Range(.4f, 1.1f) + Random.insideUnitSphere * .25f, new(3.2f, 1.3f, .25f), .7f, .004f); if (o.done < 1) continue; Destroy(o.look); Destroy(o.at.gameObject); ores.RemoveAt(k);
        }
    }
    float Level => Mathf.Lerp(.06f, .25f, Full / (Stuff.Lump * 6.5f));

    public bool Held { get; private set; }
    void Steady()
    {
        Held = false; if (Clamped) { foreach (var h in Both) { if (h.held) continue; var p = top.InverseTransformPoint(h.palm); if (Mathf.Abs(p.x) < length / 2 + .10f && Mathf.Abs(p.z) < .11f && p.y < Bench + .11f) Held = true; } return; }
        if (tongs.by == null) return; var j = top.InverseTransformPoint(tongs.transform.TransformPoint(0, .29f, 0)); Held = j.y < .08f && (metal.Thick(j) > 0 || metal.Thick(j + Vector3.right * .02f) > 0 || metal.Thick(j + Vector3.left * .02f) > 0);
    }
    public bool Rest(Vector3 side, out Vector3 at, out bool tong)
    {
        float s = Mathf.Sign(top.InverseTransformDirection(side).x); tong = !Clamped; at = default; if (Clamped) { at = top.TransformPoint(new(s * length * .34f, Bench + .018f, 0)); return true; } if (!metal.Any) return false; at = top.TransformPoint(metal.End(s)); return true;
    }

    const float Face = .085f;
    public bool OnWood(Vector3 p) => Clamped && Mathf.Abs(p.x) < length / 2 + .03f && Mathf.Abs(p.z) < .06f;
    float Ground(Vector3 head) { var p = top.InverseTransformPoint(head); if (Mathf.Abs(p.x) > .60f || p.z > Front || p.z < Back || p.y < -.02f) return -99; return top.position.y + Face + (OnWood(p) ? Bench + .02f : Clamped ? 0 : metal.Thick(p)); }
    float Landed(Vector3 head, float speed)
    {
        var p = top.InverseTransformPoint(head); bool wood = OnWood(p), hot = !Clamped && metal.Under(p); float bounce = wood ? .30f : hot ? Mathf.Lerp(.45f, .16f, metal.heat) : .62f; if (Time.time < struck + .12f || speed < .9f) return bounce; struck = Time.time; float force = Mathf.Clamp(speed / 3.2f, .15f, 1.3f); var at = head + Vector3.down * Face;
        if (hot && metal.data.stone) { metal.Chip(p, Mathf.Clamp01(force)); metal.data.Blow(force); for (int i = 0; i < 4 + 5 * force; i++) { var way = Random.insideUnitCircle.normalized; bits.Add(at + new Vector3(way.x, 0, way.y) * .02f, new Vector3(way.x, Random.Range(.6f, 1.5f), way.y) * Random.Range(.6f, 1.6f), new(.42f, .43f, .45f, 0), Random.Range(.008f, .020f), Random.Range(.006f, .013f), .08f, 6); } Effects.Now?.Burst(at, new(1.8f, 1.6f, 1.2f), 8, 1.4f + force, .0035f, .06f); Do("chip", at, force); return bounce; }
        if (!wood && !hot) { Effects.Now?.Burst(at, new(1.6f, 1.5f, 1.3f), 8, 1.4f + force, .004f, .06f); Do("clang", at, force); return bounce; }
        float blow = 1.3f * Mathf.Pow(Mathf.Clamp01(speed / Tuning.HammerFull), 1.6f); if (!Held) { Slip(p, force); force *= .3f; blow *= .3f; }
        if (wood) { Chop(p.x, force, at); return bounce; }
        metal.Hammer(new(p.x, 0, p.z), blow); metal.data.Blow(force); if (!warned && metal.data.brittle > .12f && !game.tutor.Running) { warned = true; Hint.Say("Middle blows flatten fast but make it brittle. Fire and water, over and over, make it tough again.", 5, Style.Heat); } Flake(at, blow); if (metal.heat < .65f && !told) { told = true; if (!game.tutor.Running) Hint.Say("It is getting stiff. Lift it with the tongs and hold it in the fire to soften it."); } Effects.Now?.Burst(at, new(3.4f, 1.5f, .35f), (int)(6 + 38 * blow), 1.2f + 1.8f * blow, Vector3.ProjectOnPlane(at - player.Head, Vector3.up).normalized * .7f + Vector3.up * .35f, .0045f, .08f + .14f * blow); metal.heat = Mathf.Min(1, metal.heat + .006f * blow); Do("hammer", at, force); return bounce;
    }

    float hop, hopping, tip; int slipped;
    void Slip(Vector3 p, float force)
    {
        hopping = Mathf.Max(hopping, .5f + .7f * force); tip = Random.Range(-1f, 1f); if (Clamped) Turn(Random.Range(18, 40) * Mathf.Sign(p.z == 0 ? 1 : p.z) * force); else if (metal.data.rings is not { Length: > 0 }) { int far = Mathf.Max(1, Mathf.RoundToInt(2.4f * force)); if (p.x > 0) far = -far; if (!metal.Slide(far, Random.Range(-1, 2))) metal.Slide(-far, 0); }
        if (slipped++ % 3 == 0) Hint.Say(player.Hands ? "It jumps away. Hold it down with your other hand" + (Clamped ? "." : " and the tongs.") : "It jumps away. Hold the right button to hold it down."); Do("slip", top.TransformPoint(p), force);
    }
    void Hop(float dt)
    {
        if (hop <= 0 && hopping <= 0) return; hopping -= 9.8f * dt; hop += hopping * dt; if (hop <= 0) { hop = 0; hopping = hopping < -.35f ? hopping * -.3f : 0; } var lean = Quaternion.Euler(0, 0, tip * hop * 260); softLook.transform.SetLocalPositionAndRotation(Vector3.up * hop, lean); if (clamp) clamp.transform.localPosition = new(-length / 2 - .016f, Bench + hop, 0);
    }

    public bool Clamp(Item i)
    {
        int w = System.Array.IndexOf(Stuff.WoodNames, i.kind); if (w < 0 || Clamped) return false; var p = top.InverseTransformPoint(i.transform.position); if (Mathf.Abs(p.x) > .62f || Mathf.Abs(p.z) > .42f || p.y > .4f || p.y < -.1f) return false; if (metal.data.Volume > 1e-6f) { Hint.Say("Lift the metal off the slab first."); return false; }
        if (handle && spare && handle.by == null) { Destroy(handle.gameObject); handle = null; } if (handle) { Hint.Say("You already have a handle. Join it first."); return false; } spare = false; wood = w; Shaped = 0; rings = SwordData.Whole(); length = .34f; roll = 0; guard = -1; woodChanged = true; Destroy(i.gameObject); Do("clamp", top.TransformPoint(new(p.x, .03f, 0))); return true;
    }
    void Rebuild()
    {
        if (!Clamped) return; var m = new SwordData { rings = rings, wood = wood, length = length }.Grip(); if (hold) Destroy(hold); hold = m; if (!clamp) clamp = Look("Clamped wood", m, wood == 3 ? game.moonMat : game.timberMat, top); clamp.GetComponent<MeshFilter>().sharedMesh = m; clamp.transform.SetLocalPositionAndRotation(new(-length / 2 - .016f, Bench, 0), Along);
    }
    Quaternion Along => Quaternion.FromToRotation(Vector3.down, Vector3.right) * Quaternion.Euler(0, roll, 0);
    void Chop(float x, float force, Vector3 at)
    {
        float along = x + length / 2; if (along > length - .035f && length > .17f) length = Mathf.Max(.16f, length - .022f * force); else { var up = Quaternion.Inverse(Along) * Vector3.up; float a = Mathf.Atan2(up.z, up.x); int r0 = Mathf.RoundToInt(along / length * (SwordData.Rings - 1)); for (int r = r0 - 1; r <= r0 + 1; r++) if (r >= 0 && r < SwordData.Rings) for (int s = 0; s < SwordData.Sides; s++) { float off = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, s * 360f / SwordData.Sides)); if (off < 70) Lower(r, s, .004f * force * (1 - off / 90)); } }
        Cut_(); woodChanged = true; Chips(at, 7, 1.6f); Do("chop", at, force);
    }
    bool Lower(int r, int s, float by) { int i = r * SwordData.Sides + s; float was = rings[i]; rings[i] = Mathf.Max(.0115f, was - by); return rings[i] < was; }
    void Chips(Vector3 at, int n, float speed) { var c = Stuff.Woods[wood].light; for (int i = 0; i < n; i++) bits.Add(at, (Random.insideUnitSphere + Vector3.up) * speed * .7f, new(c.r, c.g, c.b, 1), Random.Range(.012f, .022f), Random.Range(.006f, .011f), .05f, 5); }
    void Shave(Vector3 at) { var c = Stuff.Woods[wood].light; bits.Add(at, Vector3.up * .5f + Random.insideUnitSphere * .5f, new(c.r, c.g, c.b, 1), Random.Range(.026f, .042f), Random.Range(.006f, .010f), Random.Range(.35f, .7f), 2.2f); }
    void Flake(Vector3 at, float blow) { for (int i = 0; i < 3 + (int)(6 * blow); i++) { var way = Random.insideUnitCircle.normalized; bits.Add(at + new Vector3(way.x, 0, way.y) * .03f, new Vector3(way.x, Random.Range(.4f, 1.1f), way.y) * Random.Range(.5f, 1.4f), new(.34f, .33f, .36f, 0), Random.Range(.005f, .012f), Random.Range(.004f, .009f), .06f, 4); } }

    float shaved; Vector3 bladeWas;
    void Carve(float dt)
    {
        if (!Clamped) return; if (knife.by != null)
        {
            var mid = knife.transform.TransformPoint(0, .1f, 0); float speed = bladeWas == Vector3.zero ? 0 : (mid - bladeWas).magnitude / dt; bladeWas = mid; if (speed > .03f && speed < 6)
            {
                bool cut = false; var into = Quaternion.Inverse(Along); for (int k = 0; k <= 8; k++) { var p = top.InverseTransformPoint(knife.transform.TransformPoint(0, Mathf.Lerp(.02f, .16f, k / 8f), 0)); float along = (p.x + length / 2) / length * (SwordData.Rings - 1); if (along < -.5f || along > SwordData.Rings - .5f) continue; var q = into * new Vector3(0, p.y - Bench, p.z); float d = new Vector2(q.x, q.z).magnitude, a = Mathf.Atan2(q.z, q.x) * Mathf.Rad2Deg; int r0 = Mathf.Clamp(Mathf.RoundToInt(along), 0, SwordData.Rings - 1); for (int r = Mathf.Max(0, r0 - 1); r <= Mathf.Min(SwordData.Rings - 1, r0 + 1); r++) for (int s = 0; s < SwordData.Sides; s++) { float off = Mathf.Abs(Mathf.DeltaAngle(a, s * 360f / SwordData.Sides)); if (off > 40) continue; float to = d / Mathf.Cos(off * Mathf.Deg2Rad), over = rings[r * SwordData.Sides + s] - to; if (over > 0) cut |= Lower(r, s, Mathf.Min(over, dt * .05f * (r == r0 ? 1 : .6f))); } }
                if (cut) { Cut_(); woodChanged = true; if ((shaved += speed * dt) > .05f) { shaved = 0; Shave(mid); knife.by.Jolt(Vector3.up * .10f + Random.insideUnitSphere * .08f); Do("carve", mid, speed); } }
            }
        }
        else bladeWas = Vector3.zero;
        for (int i = 0; i < 2; i++) { var h = i == 0 ? player.right : player.left; if (h.held || h.Fist) continue; var p = top.InverseTransformPoint(h.points[10]); if (Mathf.Abs(p.x) < length / 2 && Mathf.Abs(p.z) < .07f && p.y < Bench + .06f && p.y > 0) Turn(-top.InverseTransformVector(h.speed).z * dt / .026f * Mathf.Rad2Deg); }
    }
    public void Turn(float by) { if (!Clamped || by == 0) return; roll += by; woodChanged = true; }

    public float Lumps => Full / Stuff.Lump + ores.Sum(o => (1 - o.done) * o.rich);
    void Lay(Item i)
    {
        var p = top.InverseTransformPoint(i.transform.position); if (Mathf.Abs(p.x) > .62f || Mathf.Abs(p.z) > .42f || p.y is > .18f or < -.05f || Clamped || blank || metal.Any) return; if (i.by != null) i.by.held = null; metal = new Metal(SwordData.Flint()) { heat = 0 }; Destroy(i.gameObject); Do("clamp", top.position);
    }
    static Mesh flint; public Item Flint(Vector3 at)
    {
        if (!flint) { var d = SwordData.Flint(); d.Build(); flint = d.blade; var v = flint.vertices; var mid = flint.bounds.center; for (int k = 0; k < v.Length; k++) v[k] -= mid; flint.vertices = v; flint.RecalculateBounds(); }
        var look = new Material(game.bladeMat); look.SetFloat("_Stone", 1); var g = Look("Stone", flint, look, null); g.transform.SetPositionAndRotation(at, Quaternion.Euler(90, 35, 0)); var i = g.AddComponent<Item>(); i.kind = "Stone"; i.home = at; i.Loosen(Vector3.zero, Vector3.zero); return i;
    }
    bool spare;
    public void Spare()
    {
        if (handle || Clamped) return; var r = SwordData.Whole(); spare = true; for (int k = 0; k < r.Length; k++) r[k] = .0165f; guard = 0; snug = 1; Shafted(r, 0, .30f); handle.transform.SetPositionAndRotation(handle.home, handle.homeTurn);
    }
    public void Clean() { foreach (var h in Both) if (h.held && !h.held.tool) h.held.Drop(default); if (blank) { if (blank.by != null) blank.by.held = null; Destroy(blank.gameObject); } if (handle) { if (handle.by != null) handle.by.held = null; Destroy(handle.gameObject); } if (clamp) Destroy(clamp); blank = handle = null; clamp = null; made = null; rings = null; heat = 0; metal = new Metal(new SwordData()); softLook.enabled = false; System.Array.Clear(pot, 0, 4); foreach (var o in ores) { Destroy(o.look); Destroy(o.at.gameObject); } ores.Clear(); }

    void Lays()
    {
        foreach (var h in Both) { var i = h.held; if (!i) continue; if (i.kind == "Stone") { Lay(i); continue; } if (i.kind is "Pine" or "Oak" or "Yew" or "Moonwood" && top.InverseTransformPoint(i.transform.position).y is < .16f and > -.05f && Clamp(i)) h.held = null; }
    }

    Vector4 quench; bool dunked; float steam, shallow, surge;
    void Dip(float dt)
    {
        if (!blank || heat <= 0) { dunked = false; return; } Vector3 a = blank.transform.position, b = blank.transform.TransformPoint(0, made.reach, 0); var low = a.y < b.y ? a : b; if (!Moving || Vector3.ProjectOnPlane(low - Barrel, Vector3.up).magnitude > .42f || low.y > Barrel.y - .02f) { dunked = false; return; }
        if (!dunked) { dunked = true; Do("hiss", Barrel, heat); Splash(low, 12); for (int i = 0; i < 12; i++) Steam(1.6f); } else if (Random.value < dt * 3) Do("hiss", Barrel, heat);
        float level = Water + rise, drop = a.y - b.y, way = drop < 0 ? -1 : 1, wet = Mathf.Abs(drop) < .02f ? -1 : (a.y - level) / drop * made.reach * way; if (way != quench.y) quench = new(9, way, 0, 0); quench.x = Mathf.Min(quench.x, wet); quench.z = Mathf.Min(1, quench.z + dt * 2.5f); boil = Mathf.Max(boil, Mathf.Clamp01(heat * 1.6f));
        float under = Mathf.Clamp01((level + .01f - low.y) / Mathf.Max(Mathf.Abs(drop), .02f)); bool whole = under > .97f || low.y < .06f; surge = Mathf.MoveTowards(surge, .085f * Mathf.InverseLerp(.35f, .9f, under), dt * .4f); heat = Mathf.Max(whole ? 0 : .16f, heat - dt * 1.5f * under); if (whole && heat < .15f) heat = 0; shallow = whole || heat > .17f ? 0 : shallow + dt; if (shallow > .6f) { shallow = -4; Hint.Say("Push the whole blade under the water."); } blankMat.SetFloat("_Heat", heat); blankMat.SetVector(Quench, quench);
        for (steam += dt * 70 * (.3f + heat); steam > 1; steam--) Steam(1); if (Random.value < dt * 20) Splash(Barrel, 1); if (heat > 0) return; Effects.Now?.Burst(new(Barrel.x, Water, Barrel.z), new(.8f, 1.1f, 1.6f), 40, 2, .006f, .5f);
        Do("cool", Barrel); made.thisHeat = 0; bool again = dipped; if (again) Temper(made); dipped = true; if (made.rings is { Length: > 0 }) { var h = blank.by; var d = made; Destroy(blank.gameObject); blank = null; made = null; if (h != null) h.held = null; else tongs.Drop(default); Finish(d, h ?? player.Arm, true); if (!game.tutor.Running) Hint.Say(Tempers(d), 4, Style.Heat); } else { made.rings = null; Spare(); if (!game.tutor.Running) Hint.Say(again ? Tempers(made) : "Hard and sharp. A handle lies ready: hold the two together. Or heat the blade again to toughen it.", 4.5f, Style.Heat); }
    }

    void Temper(SwordData d) { float was = d.Tough; d.Temper(); Do("beat", Barrel, 1); Words.Pop($"Tougher +{Mathf.Max(0, d.Tough - was):F0}", new(Barrel.x, Water + .35f, Barrel.z), Style.Heat); }
    static string Tempers(SwordData d) => d.Tempered >= SwordData.Tempers ? $"Fully tempered. Toughness {d.Tough:F0}" : $"Tempered {d.Tempered} of {SwordData.Tempers}. Toughness {d.Tough:F0}. Fire and water again makes it tougher";
    static readonly int Quench = Shader.PropertyToID("_Quench"), Ring = Shader.PropertyToID("_Ring"), Boil = Shader.PropertyToID("_Boil");
    void Steam(float fast) => Effects.Now?.Dust(new Vector3(Barrel.x + Random.Range(-.22f, .22f), Water + .03f, Barrel.z + Random.Range(-.22f, .22f)), Vector3.up * (Random.Range(.7f, 1.5f) * fast) + Random.insideUnitSphere * .35f, new Color(.55f, .60f, .68f) * .20f, Random.Range(.7f, 1.5f), Random.Range(.09f, .18f));
    void Splash(Vector3 at, int n) { for (int i = 0; i < n; i++) { var way = Random.insideUnitCircle; Effects.Now?.Spark(new(at.x + way.x * .06f, Water + .02f, at.z + way.y * .06f), new(way.x * .7f, Random.Range(.8f, 1.9f), way.y * .7f), new(.42f, .52f, .66f), .5f, .005f, true); } }

    Transform tub; Material tubMat; Vector2 lean, leaning; float rise, boil, high; Vector3 ring = new(0, 0, 9); readonly bool[] sunk = new bool[3]; readonly Vector3[] sinks = new Vector3[3];
    void Fill()
    {
        var lake = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).SelectMany(r => r.sharedMaterials).FirstOrDefault(x => x && x.shader.name == "Misforged/Water"); if (!lake) return; const int n = 24; var v = new Vector3[n + 1]; var t = new int[n * 3]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v[i + 1] = new(Mathf.Cos(a) * .31f, 0, Mathf.Sin(a) * .31f); t[i * 3 + 1] = (i + 1) % n + 1; t[i * 3 + 2] = i + 1; }
        var m = new Mesh { name = "Barrel water", vertices = v, triangles = t }; m.RecalculateBounds(); tubMat = new Material(lake); tubMat.SetFloat("_Pool", 1); tub = Look("Barrel water", m, tubMat, transform).transform; tub.position = new(Barrel.x, Water, Barrel.z);
    }
    static readonly int Dipped = Shader.PropertyToID("_Dip"); Vector2 dipAt;
    void Slosh(float dt)
    {
        if (!tub) return; if (blank && Moving && heat > 0) { var e = blank.transform.TransformPoint(0, made.reach * .5f, 0); dipAt = Vector2.ClampMagnitude(new(e.x - Barrel.x, e.z - Barrel.z), .2f); } float full = 0; for (int i = 0; i < 3; i++)
        {
            bool blade = i == 2; Vector3 at = default; if (blade && blank && Moving) { at = blank.transform.position; var end = blank.transform.TransformPoint(0, made.reach, 0); if (end.y < at.y) at = end; } else if (!blade) at = Both[i].points[10]; var off = new Vector2(at.x - Barrel.x, at.z - Barrel.z); bool on = at.y > .1f && at.y < Water + rise && off.magnitude < .30f;
            if (on) { full += blade ? .004f : .002f; if (sunk[i]) { var go = Vector3.ClampMagnitude(at - sinks[i], .1f); leaning += new Vector2(go.x, go.z) * 2; } }
            if (on != sunk[i]) { ring = new(off.x, off.y, 0); high = on ? .32f : .18f; leaning += off.normalized * (on ? .20f : .10f); if (on && !dunked) Splash(at, 5); } sunk[i] = on; sinks[i] = at;
        }
        ring.z += dt; if (boil > .3f && ring.z > .4f) { var way = Random.insideUnitCircle * .1f; ring = new(way.x, way.y, 0); high = .2f * boil; } if (!dunked) boil = Mathf.MoveTowards(boil, 0, dt * .9f); if (!dunked) surge = Mathf.MoveTowards(surge, 0, dt * .12f); rise = Mathf.MoveTowards(rise, full + surge, dt * (surge > 0 ? .4f : .03f));
        leaning += (lean * -58.2f - leaning * 1.4f) * Mathf.Min(dt, .03f); lean = Vector2.ClampMagnitude(lean + leaning * Mathf.Min(dt, .03f), .045f); tub.SetPositionAndRotation(new(Barrel.x, Water + rise, Barrel.z), Quaternion.FromToRotation(Vector3.up, new(-lean.x, 1, -lean.y))); tubMat.SetVector(Ring, new(ring.x, ring.y, ring.z, high)); tubMat.SetFloat(Boil, boil); tubMat.SetVector(Dipped, new(dipAt.x, dipAt.y, 0, 0));
    }

    void Reheat(float dt)
    {
        var s = player.sword; if (blank) { if (heat < 1 && Moving && (blank.transform.TransformPoint(0, made.reach * .7f, 0) - Fire).magnitude < 1.15f) { heat = Mathf.Min(1, heat + dt * 1.1f); quench.z = Mathf.Max(0, quench.z - dt * 2); if (quench.z <= 0) quench.x = 9; blankMat.SetFloat("_Heat", heat); blankMat.SetVector(Quench, quench); if (heat > .25f && blank.by != null && made.rings is not { Length: > 0 }) Burned(blank.by, Fire); } else if (heat > Metal.Warm) { heat = Metal.Air(heat, .005f, dt); blankMat.SetFloat("_Heat", heat); } return; }
        if (!s.Held) return; bool on = (s.Body.position + s.Body.rotation * Vector3.Lerp(s.hilt, s.tip, .7f) - Fire).magnitude < 1.15f; if (on && s.Data is { stone: true }) { Hint.Say("Stone won't soften. Forge metal to make a better sword."); return; } if (on && s.Data == null) { Hint.Say("This old blade won't soften. Forge your own."); return; } if (s.Data == null || !on && sworded <= 0) return; sworded = Mathf.Clamp01(sworded + dt * (on ? 1 : -.4f)); s.BladeLook.SetFloat("_Heat", sworded); if (sworded < 1) return; sworded = 0; heat = 1; made = s.Data; dipped = true; rack.Remove(made); player.Unhand(); Blank(player.Arm); Hang(); if (!game.tutor.Running) Hint.Say("Glowing hot. Push it under the water to toughen it, or lay it on the slab to change it.", 4, Style.Heat);
    }

    public bool Bonding => joining >= 0; public Vector3 Bond { get; private set; } public Hand Blade { get; private set; } public Hand Shaft { get; private set; } public float Gap { get; private set; }
    float near, wobble, chimed; LineRenderer bar, back; public float Bonded { get; private set; } const float Takes = 1.2f;
    void Join(float dt)
    {
        Hand a = player.right, b = player.left; if (handle && a.held == handle || blank && b.held == blank) (a, b) = (b, a); var i = a.held; bool shaft = handle && b.held == handle, fits = shaft && i && i.kind.StartsWith("Guard"), blade = i && i == blank, ready = fits || shaft && blade && heat <= 0 && Guarded;
        if (!ready)
        {
            string why = !blade || !b.held ? "" : shaft ? heat > 0 ? "Cool the blade in the water first." : "The handle needs a crossguard first. Put the blade down and hold one against the handle." : System.Array.IndexOf(Stuff.WoodNames, b.held.kind) >= 0 ? "Lay the wood on the table first, to make a handle." : "";
            near = why == "" ? 0 : near + dt; if (near > .4f) { near = -5; Hint.Say(why, 4); } if (joining >= 0) Apart(); return;
        }
        float apart = (a.palm - b.palm).magnitude;
        if (joining < 0)
        {
            near = !a.tracked || apart < .30f ? near + dt : 0; if (near < .2f) return; joining = near = 0; if (Time.time > partAt + 6 || part != i) Bonded = wobble = chimed = 0; part = i; (Blade, Shaft) = (a, b); Gap = Loose; Bond = a.tracked && apart > .08f ? (a.palm - b.palm) / apart : Vector3.up; if (!game.tutor.Running) Hint.Say(fits ? "Hold the crossguard against the handle." : "Hold the blade and the handle together."); i.pin = () => (Seat + Bond * (Gap - (fits ? .008f : 0)), Upright); handle.pin = () => (Seat, Upright);
        }
        if (a.tracked && apart > .55f) { Apart(); return; } bool holds = !a.tracked || apart < .36f; if (a.tracked && apart > .08f) Bond = Vector3.Slerp(Bond, (a.palm - b.palm) / apart, 1 - Mathf.Exp(-dt * 10)).normalized; joining += dt; float takes = fits ? .8f : Takes; var at = Seat + Bond * (Gap * .5f); if (holds) { Bonded = Mathf.Min(1, Bonded + dt / takes); wobble += (a.tracked ? Mathf.Min((a.speed - b.speed).magnitude, 1) : .06f) * dt; if (Random.value < dt * (10 + 40 * Bonded)) Effects.Now?.Spark(at + Random.insideUnitSphere * .03f, Random.insideUnitSphere * .5f + Vector3.up * .3f, new(3.2f, 1.8f, .5f), .4f, .004f); }
        if (Bonded >= chimed + .2f) { chimed += .2f; Do("beat", at, .4f + .5f * chimed); b.Jolt(-Bond * .25f); a.Jolt(-Bond * .15f); } Gap = Mathf.MoveTowards(Gap, holds ? Loose * (1 - Mathf.SmoothStep(0, 1, Bonded)) : Loose * (1 - .6f * Bonded), dt * .5f); if (a.tracked) a.snap = Vector3.ClampMagnitude(Seat + Bond * (Gap + (fits ? .02f : .07f)) - a.palm, .22f); Bar(at, holds); if (Bonded < 1) return;
        float calm = 1 - Mathf.Clamp01(wobble / takes / .45f); Effects.Now?.Burst(at, new(3.4f, 2.2f, .6f), 40, 1.6f, .005f, .3f); Apart(); partAt = -9;
        if (fits) { a.held = null; i.Drop(default); i.Home(); Fit(System.Array.IndexOf(guards, i), calm); Do("guard", at); if (!game.tutor.Running) Hint.Say("The crossguard is on. Now bond the blade to it.", 4, Style.Heat); return; }
        var d = made; (d.rings, d.wood, d.length) = kept; d.guard = guard; d.join = .65f + .35f * (calm * .75f + snug * .25f); Do("join", at, d.join); if (!game.tutor.Running) Hint.Say(calm > .8f ? "A perfect bond." : calm > .4f ? "A good bond." : "A weak bond. Hold still next time.", 4, Style.Heat);
        Destroy(handle.gameObject); Destroy(blank.gameObject); a.held = b.held = null; blank = handle = null; made = null; Finish(d, player.Arm, false);
    }
    public void Lean(Vector3 way) => Bond = way; const float Loose = .11f; Vector3 Seat => Shaft.palm + Shaft.kick + Bond * .085f; Quaternion Upright { get { var face = Vector3.ProjectOnPlane(Seat - player.Head, Bond); return Quaternion.LookRotation(face.sqrMagnitude > .001f ? face : Vector3.Cross(Bond, Vector3.right), Bond); } }
    float partAt = -9; void Apart() { joining = -1; partAt = Time.time; Blade.snap = Vector3.zero; foreach (var h in Both) if (h.held) h.held.pin = null; if (part) part.pin = null; if (blank) blank.pin = null; if (handle) handle.pin = null; if (bar) bar.enabled = back.enabled = false; }
    void Bar(Vector3 at, bool holds)
    {
        if (!bar) { back = Line(.0105f); bar = Line(.0085f); back.positionCount = bar.positionCount = 2; back.startColor = back.endColor = new(.10f, .07f, .05f); }
        var look = Vector3.RotateTowards(player.Aiming, (at + Vector3.up * .28f - player.Head).normalized, .24f, 0); at = player.Head + look * .38f; var x = Vector3.Cross(Vector3.up, look).normalized; var from = at - x * .075f; back.enabled = bar.enabled = true; back.SetPosition(0, from); back.SetPosition(1, at + x * .075f); bar.SetPosition(0, from - look * .004f); bar.SetPosition(1, from - look * .004f + x * (.15f * Mathf.Max(.02f, Bonded))); bar.startColor = bar.endColor = holds ? Color.Lerp(new(1, .55f, .16f), new(1, .9f, .5f), Bonded) : new(.45f, .30f, .20f);
    }
    public float Deep(Item i) => blank && blank.on == i ? Mathf.Max(Water - .09f, made.reach + .05f) + .27f - Barrel.y : blank && i == blank ? Water + .06f - Barrel.y : .42f; public float Long => made?.reach ?? .5f;

    public void Finish(SwordData d, Hand h, bool again)
    {
        d.Build(); if (!again && d.name == "Sword") d.name = Name(d); if (!rack.Contains(d)) rack.Add(d); while (rack.Count > 6) rack.RemoveAt(0); player.Wield(d); Hang(); Effects.Now?.Burst(player.Arm.palm + Vector3.up * .2f, new(3, 2.4f, 1.2f), 60, 2.2f, .006f, .6f); Do("sword", player.Arm.palm); if (!game.tutor.Running) Hint.Say(d.name, 4, Style.Heat); Changed?.Invoke();
    }
    static string Name(SwordData d) { float kg = d.lumps.Sum(l => l.kg); int m = System.Array.IndexOf(d.mix, d.mix.Max()); string what = d.lines.All(l => !l.sharp) ? "Club" : kg > 3 ? "Slab" : d.reach < .35f ? "Dagger" : d.reach > .85f ? "Longsword" : "Sword"; return (d.stone ? "Stone" : Stuff.MetalNames[m]) + " " + what; }

    public void Hang()
    {
        foreach (var i in hung.Keys) if (i) Destroy(i.gameObject); hung.Clear(); int slot = 0; foreach (var d in rack) { if (d == player.sword.Data) continue; if (d.blade == null && !d.Build()) continue; var g = d.Model(game, out _); var i = g.AddComponent<Item>(); i.kind = "Sword"; i.tool = true; i.shaft = true; i.thick = d.Thick; i.grip = Sword.Grip; i.home = rackAt.TransformPoint(-.70f + .28f * slot++, 1.28f, .12f); i.homeTurn = rackAt.rotation * Quaternion.Euler(180, 0, 0); g.transform.SetPositionAndRotation(i.home, i.homeTurn); hung[i] = d; }
    }
    public bool Equip(Item i) { if (!hung.TryGetValue(i, out var d)) return false; if (i.by != null) i.by.held = null; player.Wield(d); Hang(); Changed?.Invoke(); return true; }
    void Crystal() { foreach (var h in Both) { var i = h.held; if (!i || !i.kind.StartsWith("C") || System.Array.IndexOf(Stuff.CrystalNames, i.kind) < 0) continue; SwordData d = null; if (blank && heat > .3f && PlayerBody.Closest(blank.transform.position, blank.transform.TransformPoint(0, made.reach, 0), i.transform.position, i.transform.position + Vector3.up * .01f, out _) < .14f) d = made; else if (metal.Any) { var p = top.InverseTransformPoint(i.transform.position); if (p.y < .14f && metal.Thick(p) > SwordData.Thinnest) d = metal.data; } if (d != null && player.magic.Lock(d, i)) { h.held = null; Destroy(i.gameObject); } } }

    public void Kept() { Hang(); Changed?.Invoke(); }
    public void Shatter()
    {
        var d = player.sword.Data; if (d == null) return; rack.Remove(d); if (d.stone) { player.Wield(rack.LastOrDefault()); Hang(); Changed?.Invoke(); return; } int n = Mathf.Max(1, Mathf.RoundToInt(d.Volume / Stuff.Lump)); float total = d.mix.Sum(); for (int m = 0; m < 4; m++) for (int k = Mathf.RoundToInt(n * d.mix[m] / total); k > 0; k--) game.Drop(Stuff.MetalNames[m], Pile + Vector3.up * (.5f + k * .15f)); game.Drop(Stuff.WoodNames[d.wood], Pile + Vector3.up * .6f); if (d.crystal >= 0) game.Drop(Stuff.CrystalNames[d.crystal], Pile + Vector3.up * .8f); player.Wield(rack.LastOrDefault()); Hang(); Changed?.Invoke();
    }

    static readonly int HotAt = Shader.PropertyToID("_Hot"), HotLine = Shader.PropertyToID("_HotLine");
    void Balance()
    {
        bool on = metal.data.Volume > Stuff.Lump * .5f; dot.gameObject.SetActive(on); if (!on) { if (blank && heat > 0) { Vector3 low = blank.transform.position, tip = blank.transform.TransformPoint(0, made.reach, 0); Shader.SetGlobalVector(HotAt, (Vector4)((low + tip) / 2) + new Vector4(0, 0, 0, Metal.Glow(heat))); Shader.SetGlobalVector(HotLine, (tip - low) / 2); } else Shader.SetGlobalVector(HotAt, Vector4.zero); return; } var c = Vector3.zero; float w = 0; var t = metal.data.metal; for (int u = 0; u < SwordData.U; u += 2) for (int v = 0; v < SwordData.V; v += 2) { float h = t[u * SwordData.V + v]; c += Metal.Place(u, v) * h; w += h; } int lo = System.Array.FindIndex(t, x => x > SwordData.Thinnest) / SwordData.V, hi = System.Array.FindLastIndex(t, x => x > SwordData.Thinnest) / SwordData.V; Shader.SetGlobalVector(HotAt, (Vector4)top.TransformPoint(Metal.Place((lo + hi) / 2f, 0) + Vector3.forward * (c.z / Mathf.Max(w, 1e-9f) - Metal.Place(0, 0).z)) + new Vector4(0, 0, 0, Metal.Glow(metal.heat))); Shader.SetGlobalVector(HotLine, top.TransformVector(new((hi - lo) * .5f * SwordData.Cell, 0, 0))); if (w > 0) dot.localPosition = c / w + Vector3.up * (.05f + .004f * Mathf.Sin(Time.time * 3));
    }

    class Bits
    {
        struct Bit { public Vector3 p, v, spin; public Quaternion q; public Color c; public float age, size, wide, bend, falls; public bool lies; }
        const int Most = 64; const float Life = 5; readonly Bit[] all = new Bit[Most]; readonly Vector3[] at = new Vector3[Most * 8]; readonly Color[] tone = new Color[Most * 8]; readonly Mesh mesh; readonly GameObject look; readonly Forge forge; int next, alive;
        public Bits(Forge forge, GameObject look)
        {
            this.forge = forge; this.look = look; mesh = look.GetComponent<MeshFilter>().sharedMesh; for (int i = 0; i < Most; i++) all[i].age = Life; var t = new int[Most * 18]; for (int i = 0, k = 0; i < Most; i++) for (int j = 0; j < 3; j++) { int a = i * 8 + j * 2; t[k++] = a; t[k++] = a + 1; t[k++] = a + 2; t[k++] = a + 1; t[k++] = a + 3; t[k++] = a + 2; }
            mesh.MarkDynamic(); mesh.vertices = at; mesh.triangles = t; look.SetActive(false);
        }
        public void Add(Vector3 p, Vector3 v, Color c, float size, float wide, float bend, float falls) { all[next] = new Bit { p = p, v = v, c = c, size = size, wide = wide, bend = bend, falls = falls, spin = Random.insideUnitSphere * 1400, q = Random.rotationUniform }; next = (next + 1) % Most; alive = Most; }
        public void Step(float dt)
        {
            if (alive == 0) return; alive = 0; for (int i = 0; i < Most; i++)
            {
                ref var b = ref all[i]; b.age += dt; float left = Mathf.Clamp01((Life - b.age) * 2); if (left > 0) alive++; if (left > 0 && !b.lies)
                {
                    b.v += (Physics.gravity - b.v * (b.v.magnitude * 9.81f / (b.falls * b.falls))) * dt; b.p += b.v * dt; b.q = Quaternion.Euler(b.spin * dt) * b.q; var s = forge.top.InverseTransformPoint(b.p); float floor = s.x > -.90f && s.x < .52f && s.z < Front - .01f && s.z > Back + .01f && s.y > -.06f ? forge.top.position.y + forge.metal.Thick(s) * 1.25f + .002f : .012f;
                    if (b.p.y < floor) { b.p.y = floor; b.v = new(b.v.x * .5f, -b.v.y * .2f, b.v.z * .5f); b.spin *= .4f; if (b.v.magnitude < .3f) { b.lies = true; b.q = Quaternion.Euler(0, b.q.eulerAngles.y, 0); } }
                }
                for (int k = 0; k < 4; k++) { float u = k / 3f - .5f; for (int j = 0; j < 2; j++) { int n = i * 8 + k * 2 + j; at[n] = b.p + b.q * new Vector3(u * b.size, u * u * b.bend * b.size * 2, (j - .5f) * b.wide) * left; tone[n] = b.c; } }
            }
            look.SetActive(alive > 0); if (alive == 0) return; mesh.vertices = at; mesh.colors = tone; mesh.RecalculateNormals(); mesh.bounds = new Bounds(forge.top.position, Vector3.one * 12);
        }
    }
}
