using UnityEngine;

/// The player's body for being hit. Nothing is drawn: a head, chest and belly are worked out from the headset alone, so leaning, ducking and sidestepping really dodge.
/// Attacks call Hit every frame with where the blade was and where it is now. The path between is checked, so a fast swing or a slow frame can't pass through.
/// It doesn't use Unity's physics, so there are no layers or colliders to set up wrong.
[DefaultExecutionOrder(-50)]
public class PlayerBody : MonoBehaviour
{
    public enum Part { None, Head, Chest, Belly }
    public struct Shape { public Vector3 a, b; public float r; }

    [Tooltip("The headset. Uses the main camera when empty.")] public Transform head;
    [Tooltip("The tracking space, whose height is the real floor. Uses the headset's parent when empty.")] public Transform floor;
    [Tooltip("Standing eye height in meters. Learned while playing.")] public float eyes = 1.6f;
    [Tooltip("Shrinks every shape a little, so a hit you feel you dodged doesn't count.")] public float forgive = .02f;

    readonly Shape[] now = new Shape[3], was = new Shape[3]; Vector3 hips; bool ready;
    public Shape this[Part p] => now[(int)p - 1];

    void OnEnable() { if (!head && Camera.main) head = Camera.main.transform; ready = false; }
    void OnDisable() => ready = false;
    void Update() { if (head) Track(head.position, head.rotation, floor ? floor.position.y : head.parent ? head.parent.position.y : 0, Time.deltaTime); }

    /// Call after moving the player on purpose (a teleport or respawn), so the jump isn't treated as movement.
    public void Moved() => ready = false;

    public void Track(Vector3 eye, Quaternion look, float ground, float dt)
    {
        float tall = eye.y - ground;
        if (float.IsNaN(eye.sqrMagnitude) || tall < .25f || tall > 2.4f) { now.CopyTo(was, 0); return; }        // tracking lost: keep the last good body
        if (tall > eyes) eyes = Mathf.Min(tall, 2.1f);
        var skull = eye - look * Vector3.forward * .08f + Vector3.up * .01f; var neck = skull + look * new Vector3(0, -.12f, -.02f);
        // Hips stay put while you lean and follow once you step. Knees bend when you duck, so they drop too.
        float low = ground + Mathf.Min(eyes * .56f, Mathf.Max(.18f, tall - eyes * .34f)); var under = new Vector3(neck.x, low, neck.z);
        if (!ready) hips = under; var away = new Vector3(hips.x - under.x, 0, hips.z - under.z); away = Vector3.ClampMagnitude(away * Mathf.Exp(-dt * 2.5f), .32f); hips = under + away;
        var chest = Vector3.Lerp(neck, hips, .24f); var waist = Vector3.Lerp(neck, hips, .62f);
        if (ready) now.CopyTo(was, 0);
        now[0] = new Shape { a = skull, b = skull + look * new Vector3(0, -.06f, .03f), r = .105f - forgive }; now[1] = new Shape { a = chest, b = waist, r = .17f - forgive }; now[2] = new Shape { a = waist, b = hips, r = .15f - forgive };
        if (!ready) { now.CopyTo(was, 0); ready = true; }
    }

    /// Did a weapon moving from (hilt0, tip0) to (hilt1, tip1) since the last frame touch the player? For a spell or arrow use the same point for hilt and tip, and its size as the radius.
    public bool Hit(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, float radius, out Part part, out Vector3 point)
    {
        part = Part.None; point = default; if (!ready) return false;
        float far = Mathf.Max((tip1 - tip0).magnitude, (hilt1 - hilt0).magnitude); for (int i = 0; i < 3; i++) far = Mathf.Max(far, (now[i].a - was[i].a).magnitude);
        int steps = Mathf.Clamp(Mathf.CeilToInt(far / .04f), 1, 200);
        for (int s = 0; s <= steps; s++)
        {
            float t = (float)s / steps, best = float.MaxValue; Vector3 h = Vector3.Lerp(hilt0, hilt1, t), e = Vector3.Lerp(tip0, tip1, t);
            // a swung tip travels on an arc, so keep the blade's length instead of cutting the corner
            float len = Mathf.Lerp((tip0 - hilt0).magnitude, (tip1 - hilt1).magnitude, t); if (len > .001f && (e - h).sqrMagnitude > 1e-6f) e = h + (e - h).normalized * len;
            for (int i = 0; i < 3; i++)
            {
                float d = Closest(h, e, Vector3.Lerp(was[i].a, now[i].a, t), Vector3.Lerp(was[i].b, now[i].b, t), out var on) - now[i].r - radius;
                if (d < 0 && d < best) { best = d; part = (Part)(i + 1); point = on; }
            }
            if (part != Part.None) return true;
        }
        return false;
    }

    // Distance between two line pieces, and the closest point on the first.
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

    void OnDrawGizmos()                                  // visible in the editor while playing
    {
        if (!ready) return; Gizmos.color = new Color(1, .3f, .2f, .8f);
        foreach (var c in now) { Gizmos.DrawWireSphere(c.a, c.r); Gizmos.DrawWireSphere(c.b, c.r); Gizmos.DrawLine(c.a, c.b); }
    }
}
