using UnityEngine;

public partial class Enemy
{
    Hull hull; public Hull Shell => hull; Limb[] owner; float grazedAt = -9, barredAt = -9; Vector3 edgeA, edgeB; static readonly Vector3[] line = new Vector3[8], past = new Vector3[8];

    void Fit()
    {
        hull = new Hull(transform, coat.skin, coat.cloth); owner = new Limb[hull.Count];
        for (int i = 0; i < owner.Length; i++) { var t = hull.Of(i); Limb best = null; foreach (var l in limbs) if (t.IsChildOf(l.root) && (best == null || l.root != best.root && l.root.IsChildOf(best.root))) best = l; owner[i] = best ?? System.Array.Find(limbs, l => l.name == "Waist"); }
    }
    Hit Barred() { barredAt = Time.time; return Hit.Clang; }
    void Trim() { for (int i = 0; i < owner.Length; i++) hull.off[i] = owner[i].gone || !armed && hull.forms[i].kind == Hull.Weapon; }

    Vector3 Across(Limb l, Vector3 on, Vector3 n)
    {
        Vector3 a = l.a.position, u = l.b.position + transform.rotation * l.past - a; n.Normalize(); float along = Vector3.Dot(u, n), t = Mathf.Abs(along) > .25f * u.magnitude ? Vector3.Dot(on - a, n) / along : Vector3.Dot(on - a, u) / u.sqrMagnitude; return a + u * Mathf.Clamp(t, .06f, .96f);
    }

    bool Plated(in Hull.Touch c, Limb l)
    {
        if (kind.armor <= 0 || !hull.forms[c.i].hard || hull.Bone(c.i).EndsWith("Neck")) return false; if (l.name is "Chest" or "Waist" or "Head") return Vector3.Dot(c.n, transform.forward) > -.35f;
        var u = l.b.position - l.a.position; float t = Vector3.Dot(c.on - l.a.position, u) / u.sqrMagnitude; return t is > .14f and < .88f or > 1.05f;
    }

    void Bite()
    {
        Trim(); hull.Place(); float dt = Time.deltaTime; var s = player.sword; bool held = s && s.Held; Vector3 a = held ? s.Body.position + s.Body.rotation * s.hilt : default, b = held ? s.Body.position + s.Body.rotation * s.tip : default; if (!hull.Fresh) { hull.Keep(); (edgeA, edgeB) = (a, b); }
        if (!landed)
        {
            float struck = 2, met = 2; PlayerBody.Part part = default; Vector3 point = default, cross = default, way = transform.forward;
            for (int i = 0; i < hull.Count; i++)
            {
                if (hull.off[i] || hull.forms[i].kind != Hull.Weapon) continue; var go = hull.now[i].mid - hull.was[i].mid; if (go.magnitude < 1.5f * dt) continue;
                if (held && Crosses(i, a, b, s, out var x, out float m) && m < met) { met = m; cross = x; }
                if (hull.Lands(i, target, 0, true, out var p, out var o, out float w) && w < struck) { struck = w; part = p; point = o; way = go / dt; }
            }
            if (met <= 1 && met <= struck + .1f) { landed = true; Parried(cross); }
            else if (struck <= 1) { landed = true; rounds?.Hurt(kind.harm * (part == PlayerBody.Part.Head ? 1.5f : part is PlayerBody.Part.Arm or PlayerBody.Part.Hand ? .5f : 1), point, way); }
        }
        hull.Keep(); (edgeA, edgeB) = (a, b); lastHilt = rig.handR.position; lastTip = lastHilt + rig.Weapon * Blades;
    }

    bool Crosses(int i, Vector3 a, Vector3 b, Sword s, out Vector3 at, out float when)
    {
        at = default; when = 2; int n = hull.Edges(i, past, line, out float r); var side = s.Body.rotation * Vector3.right; Vector3 back = s.Body.rotation * Vector3.up; float far = Mathf.Max((a - edgeA).magnitude, (b - edgeB).magnitude); for (int k = 0; k < n * 2; k++) far = Mathf.Max(far, (line[k] - past[k]).magnitude); int steps = Mathf.Clamp(Mathf.CeilToInt(far / .03f), 1, 60);
        for (int j = 0; j <= steps; j++)
        {
            float t = (float)j / steps; Vector3 h = Vector3.Lerp(edgeA, a, t), e = Vector3.Lerp(edgeB, b, t), guard = h - back * .038f;
            for (int k = 0; k < n; k++)
            {
                Vector3 p = Vector3.Lerp(past[k * 2], line[k * 2], t), q = Vector3.Lerp(past[k * 2 + 1], line[k * 2 + 1], t);
                if (PlayerBody.Closest(h, e, p, q, out at) < r + .035f + s.Half || PlayerBody.Closest(guard - side * .11f, guard + side * .11f, p, q, out at) < r + .035f || PlayerBody.Closest(guard, guard - back * .15f, p, q, out at) < r + .02f) { when = t; return true; }
            }
        }
        return false;
    }

    void FixedUpdate()
    {
        if (!Alive || !player) return; Clear(player.Head, .56f, 1, Vector3.ProjectOnPlane(transform.position - player.Head, Vector3.up).sqrMagnitude < .1f ? 4 : 1.1f); if (rounds) foreach (var o in rounds.Alive) if (o && o != this && o.Alive) Clear(o.transform.position, .54f, .5f);
        if (Now != State.Coming && Game.Now && Game.Now.Boss is { } boss && boss && boss.Alive) { var way = boss.Out(transform.position + Vector3.up * .9f, .3f); if (way != Vector3.zero) Slide(way); }
        void Clear(Vector3 at, float room, float share, float most = 99) { var d = transform.position - at; d.y = 0; float far = d.magnitude; if (Now != State.Coming && far < room) Slide((far > .01f ? d / far : -transform.forward) * Mathf.Min((room - far) * share, most * Time.fixedDeltaTime)); }
    }
    void Slide(Vector3 way)
    {
        float far = way.magnitude; if (far < 1e-4f || Physics.SphereCast(transform.position + Vector3.up * .8f, .2f, way / far, out var hit, far + .05f, 1 << Sword.Stops) && !hit.collider.GetComponentInParent<Enemy>()) return; transform.position += way; was += way;
    }
}
