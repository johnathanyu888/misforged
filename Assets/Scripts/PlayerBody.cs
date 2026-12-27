using UnityEngine;

[DefaultExecutionOrder(-50)]
public class PlayerBody : MonoBehaviour
{
    public enum Part { None, Head, Chest, Belly, Neck, Arm, Hand }
    public struct Shape { public Vector3 a, b; public float r; }

    [Tooltip("The headset. Uses the main camera when empty.")] public Transform head;
    [Tooltip("The tracking space, whose height is the real floor. Uses the headset's parent when empty.")] public Transform floor;
    [Tooltip("Standing eye height in meters. Learned while playing.")] public float eyes = 1.6f;
    [Tooltip("Shrinks every shape a little, so a hit you feel you dodged doesn't count.")] public float forgive = .02f;

    const int Core = 4; readonly Shape[] now = new Shape[10], was = new Shape[10]; Vector3 hips; bool ready; Player me;
    public Shape this[Part p] => now[p == Part.Hand ? 6 : (int)p - 1]; public int Count => now.Length; public Shape At(int i) => now[i]; static Part Of(int i) => i < Core ? (Part)(i + 1) : (i - Core) % 3 == 2 ? Part.Hand : Part.Arm;

    void OnEnable() { if (!head && Camera.main) head = Camera.main.transform; TryGetComponent(out me); ready = false; }
    void OnDisable() => ready = false;
    void Update() { if (head) Track(head.position, head.rotation, floor ? floor.position.y : head.parent ? head.parent.position.y : 0, Time.deltaTime); }

    public void Moved() => ready = false;

    public void Track(Vector3 eye, Quaternion look, float ground, float dt)
    {
        float tall = eye.y - ground;
        if (float.IsNaN(eye.sqrMagnitude) || tall < .25f || tall > 2.4f) { now.CopyTo(was, 0); return; }
        if (tall > eyes) eyes = Mathf.Min(tall, 2.1f);
        var skull = eye - look * Vector3.forward * .08f + Vector3.up * .01f; var neck = skull + look * new Vector3(0, -.12f, -.02f);
        float low = ground + Mathf.Min(eyes * .56f, Mathf.Max(.18f, tall - eyes * .34f)); var under = new Vector3(neck.x, low, neck.z);
        if (!ready) hips = under; var away = new Vector3(hips.x - under.x, 0, hips.z - under.z); away = Vector3.ClampMagnitude(away * Mathf.Exp(-dt * 2.5f), .32f); hips = under + away;
        var chest = Vector3.Lerp(neck, hips, .24f); var waist = Vector3.Lerp(neck, hips, .62f);
        if (ready) now.CopyTo(was, 0);
        now[0] = new Shape { a = skull, b = skull + look * new Vector3(0, -.06f, .03f), r = .105f - forgive }; now[1] = new Shape { a = chest, b = waist, r = .17f - forgive }; now[2] = new Shape { a = waist, b = hips, r = .15f - forgive }; now[3] = new Shape { a = Vector3.Lerp(neck, chest, .15f), b = Vector3.Lerp(neck, chest, .5f), r = .065f - forgive }; if (me) { Limb(4, me.right); Limb(7, me.left); }
        if (!ready) { now.CopyTo(was, 0); ready = true; }
    }

    void Limb(int i, Hand h)
    {
        bool had = now[i].r > 0; Vector3 wrist = h != null && h.glove ? h.glove.transform.position : default; if (!me.enabled || h == null || !h.glove || !h.glove.gameObject.activeInHierarchy || (wrist - now[0].a).sqrMagnitude > 1.2f) { for (int k = 0; k < 3; k++) now[i + k] = was[i + k] = default; return; }
        now[i] = new Shape { a = Hand.Shoulder(head, h.left, wrist), b = h.elbow, r = .05f - forgive }; now[i + 1] = new Shape { a = h.elbow, b = wrist, r = .045f - forgive }; now[i + 2] = new Shape { a = wrist, b = h.palm, r = .05f - forgive }; if (!had) System.Array.Copy(now, i, was, i, 3);
    }

    public bool Hit(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, float radius, out Part part, out Vector3 point) => Hit(hilt0, tip0, hilt1, tip1, radius, false, out part, out point, out _);
    public bool Hit(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, float radius, bool arms, out Part part, out Vector3 point, out float when)
    {
        part = Part.None; point = default; when = 2; if (!ready) return false; int many = arms ? now.Length : Core;
        float far = Mathf.Max((tip1 - tip0).magnitude, (hilt1 - hilt0).magnitude); for (int i = 0; i < many; i++) far = Mathf.Max(far, (now[i].a - was[i].a).magnitude);
        int steps = Mathf.Clamp(Mathf.CeilToInt(far / .04f), 1, 200);
        for (int s = 0; s <= steps; s++)
        {
            float t = (float)s / steps, best = float.MaxValue; Vector3 h = Vector3.Lerp(hilt0, hilt1, t), e = Vector3.Lerp(tip0, tip1, t);
            float len = Mathf.Lerp((tip0 - hilt0).magnitude, (tip1 - hilt1).magnitude, t); if (len > .001f && (e - h).sqrMagnitude > 1e-6f) e = h + (e - h).normalized * len;
            for (int i = 0; i < many; i++)
            {
                if (now[i].r <= 0 || i >= Core && when <= 1) continue;
                float d = Closest(h, e, Vector3.Lerp(was[i].a, now[i].a, t), Vector3.Lerp(was[i].b, now[i].b, t), out var on) - now[i].r - radius;
                if (d < 0 && d < best) { best = d; part = Of(i); point = on; when = t; }
            }
            if (part is not (Part.None or Part.Arm or Part.Hand)) return true;
        }
        return part != Part.None;
    }

    internal static float Closest(Vector3 p, Vector3 q, Vector3 a, Vector3 b, out Vector3 on)
    {
        Vector3 u = q - p, v = b - a, w = p - a; float uu = u.sqrMagnitude, vv = v.sqrMagnitude, vw = Vector3.Dot(v, w), s = 0, t = 0;
        if (uu < 1e-8f) t = vv < 1e-8f ? 0 : Mathf.Clamp01(vw / vv);
        else
        {
            float uw = Vector3.Dot(u, w);
            if (vv < 1e-8f) s = Mathf.Clamp01(-uw / uu);
            else { float uv = Vector3.Dot(u, v), k = uu * vv - uv * uv; s = k > 1e-8f ? Mathf.Clamp01((uv * vw - uw * vv) / k) : 0; t = (uv * s + vw) / vv; if (t < 0) { t = 0; s = Mathf.Clamp01(-uw / uu); } else if (t > 1) { t = 1; s = Mathf.Clamp01((uv - uw) / uu); } }
        }
        on = p + u * s; return (on - (a + v * t)).magnitude;
    }

    void OnDrawGizmos()
    {
        if (!ready) return; Gizmos.color = new Color(1, .3f, .2f, .8f);
        foreach (var c in now) { Gizmos.DrawWireSphere(c.a, c.r); Gizmos.DrawWireSphere(c.b, c.r); Gizmos.DrawLine(c.a, c.b); }
    }
}
