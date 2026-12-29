using System.Collections.Generic;
using UnityEngine;

public class Sheet
{
    readonly GameObject body; readonly Mesh mesh; readonly MeshRenderer show; readonly List<Vector3> P = new(); readonly List<Vector4> U = new(); readonly List<Color> C = new(); readonly List<int> T = new(); static MaterialPropertyBlock paint;
    static readonly int Kind = Shader.PropertyToID("_Kind"), Trait = Shader.PropertyToID("_Trait"), Core = Shader.PropertyToID("_Core"), Edge = Shader.PropertyToID("_Edge"), Flow = Shader.PropertyToID("_Flow"), Grain = Shader.PropertyToID("_Noise");
    public Sheet(string name, Transform on, Material look = null, float enter = -1) { body = new GameObject(name); body.transform.SetParent(on); mesh = new Mesh { name = name }; mesh.MarkDynamic(); body.AddComponent<MeshFilter>().sharedMesh = mesh; show = body.AddComponent<MeshRenderer>(); show.sharedMaterial = look ? look : Game.Now.auraMat; show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; haze = body.AddComponent<Haze>(); haze.show = show; haze.mesh = mesh; haze.enter = enter >= 0 ? enter : look ? 0 : .10f; body.SetActive(false); } readonly Haze haze;
    public void Clear() { P.Clear(); U.Clear(); C.Clear(); T.Clear(); }
    public void Add(Vector3 p, Vector4 u, Color c) { P.Add(p); U.Add(u); C.Add(c); }
    public void Weave(int from, int across, int rows) { for (int i = 0; i < across - 1; i++) for (int j = 0; j < rows - 1; j++) { int a = from + i * rows + j, b = a + rows; T.Add(a); T.Add(a + 1); T.Add(b); T.Add(a + 1); T.Add(b + 1); T.Add(b); } }
    public Color? core, edge;
    public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
    public int Count => P.Count;
    static readonly Color DustCore = new(.74f, .64f, .52f), DustEdge = new(.30f, .25f, .20f);
    public void Draw(int mix, Vector4 flow, bool soft = false)
    {
        if (!body) return; if (T.Count == 0) { haze.Leave(); return; } haze.Come(); body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); mesh.Clear(); mesh.SetVertices(P); mesh.SetUVs(0, U); mesh.SetColors(C); mesh.SetTriangles(T, 0); mesh.RecalculateBounds();
        var e = Elements.All[mix]; var b = paint ??= new(); show.GetPropertyBlock(b); b.SetVector(Kind, e.kind); b.SetVector(Trait, Spell.Traits[mix]); b.SetColor(Core, e.core); b.SetColor(Edge, e.edge); b.SetVector(Flow, flow); if (core is { } c_) b.SetColor(Core, c_); if (edge is { } d_) b.SetColor(Edge, d_); if (soft) { if (mix is 9 or 11) { b.SetVector(Kind, Elements.All[1].kind); b.SetVector(Trait, default); b.SetColor(Core, Elements.All[1].core); b.SetColor(Edge, Elements.All[1].edge); } else if (Spell.Hard(mix)) { b.SetVector(Kind, new(0, 1, 0, 0)); b.SetVector(Trait, new(1, 0, 0, 0)); if (mix == 8) { b.SetColor(Core, DustCore); b.SetColor(Edge, DustEdge); } } else if (e.kind.w > .4f) b.SetVector(Kind, new(mix == 15 ? 1 : 0, mix == 7 ? 1 : 0, 0, 0)); } if (Effects.Noise) b.SetTexture(Grain, Effects.Noise); show.SetPropertyBlock(b);
    }
    public void Free() { if (body) haze.Free(); }
}
