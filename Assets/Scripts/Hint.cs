using UnityEngine;

public class Hint : MonoBehaviour
{
    static Hint now; Words text, old; float left, turned; Vector3 going; bool follows; Transform cam; Style style; int mix;
    public static string Showing => now && now.left > 0 ? now.text.Said : "";
    public static void Say(string what, float seconds = 4, Style style = Style.Prompt, int mix = 0)
    {
        if (!now) now = new GameObject("Hint").AddComponent<Hint>(); var h = now; h.left = seconds; if (h.text && !h.text.Leaving && h.text.Said == what && h.style == style && h.mix == mix) return;
        if (h.old) Destroy(h.old.gameObject); h.old = h.text; if (h.old) h.old.Leave(); h.style = style; h.mix = mix; h.text = Words.Make(h.transform, Vector3.zero, style switch { Style.Prompt => .062f, Style.Banner => .15f, _ => .085f }, style, 1.9f); if (style == Style.Element) h.text.Dress(style, mix); h.text.Said = what;
    }
    public static void Clear() { if (now) now.left = Mathf.Min(now.left, .05f); }
    void LateUpdate()
    {
        if (!cam) { if (!Camera.main) return; cam = Camera.main.transform; } float dt = Words.Tick; left -= dt; if (left <= 0 && text && !text.Leaving) text.Leave(); if (old && old.Done) Destroy(old.gameObject); if (text && text.Done) { Destroy(text.gameObject); text = null; }
        var face = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; if (face == Vector3.zero) return; bool banner = style == Style.Banner; float tilt = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(cam.forward.y, -1, 1)) + .30f, -.95f, -.24f), away = Mathf.Lerp(.78f, 1.7f, Mathf.InverseLerp(-.55f, -.30f, tilt)); foreach (var t in Hittable.All) if (t is Enemy or Tear) { var d = Vector3.ProjectOnPlane(t.transform.position - cam.position, Vector3.up); if (d.magnitude < 3 && Vector3.Angle(d, face) < 32) away = Mathf.Max(.55f, Mathf.Min(away, (d.magnitude - .55f) / Mathf.Cos(tilt))); } var to = banner ? cam.position + face * 2.4f + Vector3.up * .30f : cam.position + (face * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt)) * away; if (text) text.transform.localScale = Vector3.one * (banner ? 1 : away / 1.7f); var gap = to - transform.position;
        if (gap.magnitude > 3 || !text && !old) { transform.position = to; going = Vector3.zero; } else { float off = Vector3.Angle(transform.position - cam.position, to - cam.position); follows = follows ? off > 1.5f || gap.magnitude > .05f : off > 11 || gap.magnitude > .35f; const float w = 5.5f; dt = Mathf.Min(dt, .05f); going += ((follows ? gap : Vector3.zero) * (w * w) - going * (2 * w)) * dt; transform.position += going * dt; }
        transform.rotation = Quaternion.LookRotation(transform.position - cam.position);
    }
}
