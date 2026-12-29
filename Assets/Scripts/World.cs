using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class World : MonoBehaviour
{
    [Range(0, 1)] public float courtyard, valley, sky;
    [Range(0, 1.5f)] public float fire = 1;
    public float fadeSeconds = 6;
    public Vector4[] fae = new Vector4[5], faeColor = new Vector4[5];
    static readonly int Wake = Shader.PropertyToID("_MfWake"), Magic = Shader.PropertyToID("_MfMagic");
    Vector4 now; float magic, lit, wantMagic, wantLit, surge = -1; Mesh motes;

    static readonly Vector4[] Steps = { new(.06f, .05f, .02f, 1.12f), new(.08f, .06f, .03f, 1.15f), new(.10f, .08f, .04f, 1.15f), new(.12f, .11f, .05f, 1.18f), new(.14f, .14f, .06f, 1.2f), new(.18f, .20f, .08f, 1.2f), new(.22f, .25f, .10f, 1.25f), new(.28f, .40f, .16f, 1.25f), new(1, 1, 1, 1.3f) };
    static readonly float[] Levels = { .52f, .58f, .65f, .72f, .79f, .86f, .95f, 1.05f, .85f };
    public static readonly string[] Wakes = { "", "The forge chimney glows again", "The lanterns on the walls are lit", "Windows light up in the village", "The bell tower wakes", "Watch fires burn along the hills", "The castle windows shine", "The river catches the light", "The sun rises" };
    public float Level => magic;
    public void Woken(int beaten, bool burst = false) { int n = Mathf.Clamp(beaten, 0, 8); var s = Steps[n]; (courtyard, valley, sky, fire) = (s.x, s.y, s.z, s.w); wantMagic = Levels[n]; wantLit = n; if (burst) surge = 0; else { magic = wantMagic; lit = wantLit; } }

    void OnEnable() { if (fae.Length == 5 && faeColor.Length == 5) { Shader.SetGlobalVectorArray("_FaeP", fae); Shader.SetGlobalVectorArray("_FaeC", faeColor); } Shader.SetGlobalVector(Wake, now = Target); Shader.SetGlobalVector(Magic, Vector4.zero); }
    void Start() { if (Application.isPlaying) Motes(); }
    void OnDestroy() { if (motes) Destroy(motes); }
    Vector4 Target => new(courtyard, valley, sky, fire);
    void Update()
    {
        float dt = Time.deltaTime; now = Application.isPlaying ? Vector4.MoveTowards(now, Target, dt / fadeSeconds) : Target; Shader.SetGlobalVector(Wake, now); if (!Application.isPlaying) return;
        float reach = 0, strong = 0; if (surge >= 0) { surge += dt; reach = 7 * surge + 9 * surge * surge; strong = Mathf.Clamp01(surge * 6) * Mathf.Clamp01((9 - surge) / 3); if (surge > 9) surge = -1; }
        magic = Mathf.MoveTowards(magic, wantMagic, dt * .10f); lit = Mathf.MoveTowards(lit, wantLit, dt * .30f); Embers(dt); Shader.SetGlobalVector(Magic, new(magic, reach, strong, lit));
    }

    static readonly (Vector3 at, float wide, float rate)[] Hearths = { (new(4.14f, 1.75f, 6.13f), .22f, 9), (new(-4.14f, 1.75f, 6.13f), .22f, 9), (new(5.63f, 1.75f, -4.16f), .22f, 9), (new(-5.63f, 1.75f, -4.16f), .22f, 9), (new(9.7f, 1.45f, 0), .55f, 22) };
    void Embers(float dt)
    {
        if (Effects.Now is not { } fx || !Camera.main) return; var eye = Camera.main.transform.position; foreach (var (at, wide, rate) in Hearths) { if ((at - eye).sqrMagnitude > 196) continue; for (float k = dt * rate * now.w; k > Random.value; k--) fx.Spark(at + new Vector3(Random.Range(-.3f, .3f) * wide, Random.Range(0, .3f), Random.Range(-1f, 1) * wide), new Vector3(Random.Range(-.35f, .15f) - (wide > .3f ? .35f : 0), Random.Range(.7f, 1.7f), Random.Range(-.25f, .25f)), new Color(3.2f, 1.15f, .22f), Random.Range(.9f, 2.0f), Random.Range(.010f, .020f)); }
    }

    void Motes()
    {
        var from = transform.Find("Sparks"); if (!from) return; var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var c = new List<Color>(); var k = new List<Vector4>(); var rng = new System.Random(9); float F(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Color violet = new(.80f, .50f, 1, 1), teal = new(.42f, 1, .98f, 1), gold = new(1, .80f, .45f, 1); Color Hue() { float a = F(0, 1); return a < .5f ? violet : a < .85f ? teal : gold; }
        void Q(Vector3 p, float kind, float size, Color col, float need) { int b = v.Count; float s = F(0, 1); foreach (var q in new Vector2[] { new(-1, -1), new(1, -1), new(-1, 1), new(1, 1) }) { v.Add(p); uv.Add(q); c.Add(col); k.Add(new(kind, s, size, need)); } t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
        for (int i = 0; i < 520; i++) { float a = F(0, 6.283f), r = 16 * Mathf.Sqrt(F(.02f, 1)); Q(new(r * Mathf.Cos(a), F(0, 3.5f), r * Mathf.Sin(a)), 7, F(.026f, .070f), Hue(), i / 520f); }
        for (int i = 0; i < 260; i++) Q(new(F(-70, 70), F(-6, 9), F(22, 130)), 7, F(.10f, .28f), Hue(), i / 260f);
        for (int i = 0; i < 36; i++) { float a = i * 6.283f / 36; Q(new(3.4f * Mathf.Cos(a), .05f, 3.4f * Mathf.Sin(a)), 7, F(.03f, .06f), violet, .05f + .5f * (i % 6) / 6f); }
        Q(new(11.6f, 10.6f, 0), 1, 3.2f, new(1, .5f, .2f, .22f), 0); Q(new(3.9f, 3, 8.3f), 7, .4f, gold, .5f);
        const int Links = 40; for (int n = 0; n < 7; n++) { float s = F(0, 1), wide = F(.22f, .42f), need = .05f + n * .15f; var col = n % 2 == 0 ? violet : teal; int b = v.Count; for (int i = 0; i <= Links; i++) for (int j = -1; j < 2; j += 2) { v.Add(Vector3.zero); uv.Add(new(i / (float)Links, j)); c.Add(col); k.Add(new(8, s, wide, need)); if (i < Links && j < 0) { int q = b + i * 2; t.AddRange(new[] { q, q + 1, q + 2, q + 2, q + 1, q + 3 }); } } }
        motes = new Mesh { name = "Motes" }; motes.SetVertices(v); motes.SetUVs(0, uv); motes.SetColors(c); motes.SetUVs(1, k); motes.SetTriangles(t, 0); motes.bounds = new Bounds(new Vector3(0, 10, 40), new Vector3(300, 80, 300)); var g = new GameObject("Motes"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = motes; var r2 = g.AddComponent<MeshRenderer>(); r2.sharedMaterial = from.GetComponent<MeshRenderer>().sharedMaterial; r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r2.receiveShadows = false;
    }
}
