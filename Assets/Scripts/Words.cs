using TMPro;
using UnityEngine;

public enum Style { Plain, Prompt, Crit, Heat, Element, Banner }

[DefaultExecutionOrder(120)]
public class Words : MonoBehaviour
{
    static float clock; static int beat = -1; public static float Tick => Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime; public static float Clock { get { if (beat != Time.frameCount) { beat = Time.frameCount; clock += Tick; } return clock; } }
    class Look { public Color top, low; public float enter, gap, leave, pop, rise, spread; public bool big; }
    static readonly Look[] Looks =
    {
        new() { top = new(.97f, .95f, .90f), low = new(.82f, .76f, .66f) },
        new() { top = new(1, .97f, .88f), low = new(.88f, .74f, .50f), enter = .28f, gap = .014f, leave = .45f, rise = .35f },
        new() { top = new(1, .90f, .42f), low = new(.95f, .20f, .10f), enter = .22f, gap = .022f, leave = .40f, pop = 1, big = true },
        new() { top = new(1, .94f, .72f), low = new(1, .42f, .08f), enter = .34f, gap = .016f, leave = .55f, rise = .5f, big = true },
        new() { enter = .30f, gap = .020f, leave = .55f, pop = .6f, rise = .2f, big = true },
        new() { top = new(1, .88f, .56f), low = new(.66f, .42f, .17f), enter = 1.1f, gap = .03f, leave = 1.0f, spread = .55f, big = true }
    };
    TextMeshPro text; Style style; Color top, low; float born, gone = -1, life = -1; Vector3[] rest, now; Color32[] dyes; string said = ""; bool still, floats; Vector3 up0; static readonly Material[] mats = new Material[2]; static Words lastPop; static float popped = -9;
    public string Said { get => said; set { if (said == value && gone < 0) return; said = value; text.text = value; text.ForceMeshUpdate(true); var m = text.textInfo.meshInfo[0]; int n = m.vertexCount; if (rest == null || rest.Length < m.vertices.Length) { rest = new Vector3[m.vertices.Length]; now = new Vector3[m.vertices.Length]; dyes = new Color32[m.vertices.Length]; } System.Array.Clear(now, 0, now.Length); System.Array.Copy(m.vertices, rest, n); gone = -1; born = Clock; Move(); } }
    public bool Leaving => gone >= 0; public bool Done => gone >= 0 && Clock - gone > Looks[(int)style].leave;

    public static Words Make(Transform on, Vector3 at, float em, Style style = Style.Plain, float wide = 9)
    {
        var g = new GameObject("Words"); g.transform.SetParent(on, false); g.transform.localPosition = at; var w = g.AddComponent<Words>(); var t = w.text = g.AddComponent<TextMeshPro>(); t.fontSize = em * 10; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.Normal; t.rectTransform.sizeDelta = new(wide, 1); t.raycastTarget = false; t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; w.Dress(style); return w;
    }
    public void Dress(Style s, int mix = 0)
    {
        style = s; var l = Looks[(int)s]; top = l.top; low = l.low; if (s == Style.Element) { var e = Elements.All[mix]; top = Color.Lerp(e.core, Color.white, .35f); low = Color.Lerp(e.edge, e.core, .35f); float m = low.maxColorComponent; if (m < .6f) low *= .6f / Mathf.Max(m, .05f); } still = l.enter == 0; int k = l.big ? 1 : 0; var font = l.big ? Game.Now.fontBig : Game.Now.fontSmall; if (!mats[k]) { mats[k] = new Material(Game.Now.lettersMat) { mainTexture = font.atlasTexture }; mats[k].SetFloat("_Fat", k == 1 ? .075f : .015f); mats[k].SetFloat("_GradientScale", font.atlasPadding + 1); mats[k].SetFloat("_TextureWidth", font.atlasWidth); mats[k].SetFloat("_TextureHeight", font.atlasHeight); }
        text.font = font; text.fontSharedMaterial = mats[k]; said = null;
    }
    public Color Dye { set { if (top == value) return; top = value; low = new(value.r * .84f, value.g * .80f, value.b * .74f, 1); Move(); } }
    static readonly string[] Numbers = { "none", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" }; public static string Count(int n) => n >= 0 && n < Numbers.Length ? Numbers[n] : n.ToString();
    public void Leave() { if (gone < 0) gone = Clock; }

    public static void Pop(string what, Vector3 at, Style style, int mix = 0, float life = .9f)
    {
        if (Clock < popped + .3f || !Camera.main) return; popped = Clock; var cam = Camera.main.transform; var to = cam.position - at; float far = to.magnitude; if (lastPop) lastPop.Leave(); var w = lastPop = Make(Game.Now.transform, default, Mathf.Clamp(far * .055f, .06f, .3f), style); if (style == Style.Element) w.Dress(style, mix); w.Said = what; w.life = life; w.floats = true; w.transform.position = w.up0 = at + to * Mathf.Min(.35f, .4f / Mathf.Max(far, .1f)) + Vector3.up * Mathf.Clamp(far * .12f, .15f, .5f); w.transform.rotation = Quaternion.LookRotation(w.transform.position - cam.position);
    }

    void LateUpdate()
    {
        if (life >= 0) { float age = Clock - born; if (age > life) Leave(); transform.position = up0 + Vector3.up * (.10f * age); if (Done) { Destroy(gameObject); return; } } if (!still || gone >= 0) Move();
    }
    static float Out(float x) => 1 - (1 - x) * (1 - x) * (1 - x); static float Back(float x) { float y = x - 1; return 1 + 2.9f * y * y * y + 1.9f * y * y; }

    void Move()
    {
        if (rest == null || string.IsNullOrEmpty(said)) return; var l = Looks[(int)style]; var info = text.textInfo; float t = Clock - born, em = text.fontSize * .1f, off = gone >= 0 ? (Clock - gone) / Mathf.Max(l.leave, .01f) : 0; int n = info.characterCount;
        for (int i = 0; i < n; i++)
        {
            var c = info.characterInfo[i]; if (!c.isVisible) continue; int v = c.vertexIndex; float k = l.enter == 0 ? 1 : Mathf.Clamp01((t - i * Mathf.Min(l.gap, .45f / Mathf.Max(n, 1))) / l.enter), eased = Out(k), size = l.pop > 0 ? Mathf.LerpUnclamped(1 - l.pop * .85f, 1, Back(k)) : 1, seed = i * 1.7f; var mid = (rest[v] + rest[v + 2]) * .5f; var move = Vector3.down * (l.rise * em * (1 - eased));
            if (l.spread > 0) move.x -= mid.x * l.spread * (1 - eased) - mid.x * .015f * Mathf.Min(t, 4); if (!still) move.y += em * .018f * Mathf.Sin(t * 1.9f + seed); if (style == Style.Crit && t < .3f) move += new Vector3(Mathf.Sin(t * 170 + seed * 9), Mathf.Cos(t * 143 + seed * 7)) * (em * .06f * (1 - t / .3f)); if (style == Style.Heat) move += new Vector3(Mathf.Sin(t * 7 + mid.y * 30 + seed) * em * .012f, 0); if (off > 0) move.y += em * .5f * off * off * (.7f + .3f * Mathf.Sin(seed * 5));
            float a = eased * Mathf.Clamp01(1 - Mathf.Clamp01(off * 1.25f - .25f * i / Mathf.Max(n, 1))), warm = style == Style.Heat ? .5f + .5f * Mathf.Sin(t * 5 - i * .7f) : style is Style.Element or Style.Banner ? Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat(t * 1.1f - i * .09f, 3.2f) - .3f) * 4) : 0, flash = style == Style.Crit ? Mathf.Clamp01(1 - t * 5) : 0; Color hi = Color.Lerp(top, Color.white, Mathf.Max(warm * .5f, flash)), lo = Color.Lerp(Color.Lerp(low, top, warm * .6f), Color.white, flash); hi.a = lo.a = a;
            for (int q = 0; q < 4; q++) { now[v + q] = mid + (rest[v + q] - mid) * size + move; dyes[v + q] = q is 1 or 2 ? hi : lo; }
        }
        text.mesh.vertices = now; text.mesh.colors32 = dyes; if (!still) text.mesh.RecalculateBounds();
    }
}
