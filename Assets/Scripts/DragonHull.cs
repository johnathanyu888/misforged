using System.Collections.Generic;
using UnityEngine;

public partial class Dragon
{
    Hull shape; bool posed, pressed; float[] worths; bool[] solid, heads, paws, sails, whips; int snapped = -1, clawed = -1;
    public Hull Shape { get { if (shape == null) { shape = new Hull(transform, coat.skin, null); worths = new float[shape.Count]; solid = new bool[shape.Count]; heads = new bool[shape.Count]; paws = new bool[shape.Count]; whips = new bool[shape.Count]; sails = new bool[shape.Count]; for (int i = 0; i < worths.Length; i++) { string n = shape.Bone(i); worths[i] = Worth(n); heads[i] = Head(n) || n == "Neck4"; whips[i] = n is "Tail4" or "Tail5" or "Tail6" or "TailTip"; sails[i] = n.Contains("Wing"); paws[i] = n.EndsWith("ForeFoot") || n.Contains("ForeClaw"); solid[i] = Stands(n) && Mathf.Min(shape.now[i].half.y, shape.now[i].half.z) + shape.now[i].ra > .1f; } } return shape; } }

    Hull Placed() { var h = Shape; if (!posed) { h.Place(); posed = true; } return h; }

    static bool Head(string n) => n is "Head" or "Jaw" or "Tongue" || n.EndsWith("Eye");
    static float Worth(string n) => Head(n) ? 1.5f : n.StartsWith("Neck") || n == "Throat" ? 1.3f : n is "Hips" or "Ribs" || n.StartsWith("Tail") ? .7f : .8f;
    static bool Stands(string n) => n is "Hips" or "Spine" or "Chest" or "Ribs" or "Neck1" or "Neck2" or "Neck3" or "Throat" || n.EndsWith("Upper") || n.EndsWith("HindLower");

    void Fit()
    {
        var skin = coat.skin; Hull.Early(transform, skin, null); var bind = skin.sharedMesh.bindposes; var bones = skin.bones; var from = skin.transform.worldToLocalMatrix * transform.localToWorldMatrix;
        for (int i = 0; i < bones.Length; i++)
        {
            Vector3 mid, size; switch (bones[i].name) { case "Hips": mid = new(0, 1.95f, -.75f); size = new(.95f, 1.05f, 1.2f); break; case "Spine": mid = new(0, 2.05f, .15f); size = new(1.05f, 1.15f, 1.1f); break; case "Chest": mid = new(0, 2.3f, 1); size = new(1, 1.15f, 1.2f); break; default: continue; }
            var m = bind[i] * from; var c = new GameObject("Bulk").AddComponent<BoxCollider>(); c.transform.SetParent(bones[i], false); c.transform.localPosition = m.MultiplyPoint3x4(mid); c.transform.localRotation = m.rotation; c.size = size * (transform.lossyScale.y / bones[i].lossyScale.y);
        }
    }

    const float Apart = .45f, Clear = .7f, Room = .45f, Wide = 1.3f, Least = .45f;
    public Vector3 Yield(Vector3 step)
    {
        if (Now is State.Landing or State.Stunned) return step; Placed(); Vector3 eye = player.Head, low = new(eye.x, Mathf.Min(ground.y * Size + .3f, eye.y), eye.z), away = Vector3.ProjectOnPlane(Heart - eye, Vector3.up), go = step *= Size; away = away.sqrMagnitude > .01f ? away.normalized : -transform.forward;
        bool free = Live && Now is State.Clawing or State.Slamming;
        for (int pass = 0; pass < 6; pass++)
        {
            float push = 0; for (int i = 0; i < worths.Length; i++) { ref var s = ref shape.now[i]; float room = solid[i] ? Apart : Now == State.Sweeping && sails[i] ? Wide : Room; if (heads[i] && !solid[i] || whips[i] || free && paws[i] || (s.mid + go - eye).magnitude - s.far > room + (solid[i] ? 2 : 0)) continue; push = Mathf.Max(push, room - Hull.Gap(s, solid[i] ? low - go : eye - go, eye - go, out _, out _, out _)); } if (push < .005f) break; go += away * push;
        }
        pressed = (go - step).magnitude > .02f; return (step + Vector3.ClampMagnitude(go - step, step.magnitude + Time.deltaTime * (Now == State.Sweeping ? 14 : 8))) / Size;
    }

    public Vector3 Shy(Vector3 goal) => Shun(goal * Size, Now == State.Biting && clock is >= 0 and < Tuning.BiteEnd ? Least : Clear) / Size;
    Vector3 Shun(Vector3 at, float least)
    {
        if (Now is State.Landing or State.Dead || Now == State.Stunned && clock < 3.3f) return at; Placed(); Vector3 eye = player.Head, away = (Vector3.ProjectOnPlane(Heart - eye, Vector3.up).normalized + Vector3.up * Mathf.Clamp((at.y - eye.y) * 4, -.7f, .7f)).normalized, go = at - head.position;
        for (int pass = 0; pass < 6; pass++)
        {
            float gap = least; for (int i = 0; i < worths.Length; i++) { ref var s = ref shape.now[i]; if (heads[i] && (s.mid + go - eye).magnitude - s.far < gap) gap = Mathf.Min(gap, Hull.Gap(s, eye - go, eye - go, out _, out _, out _)); } if (gap > least - .005f) break; go += away * (least - gap);
        }
        return head.position + go;
    }

    public Vector3 Out(Vector3 at, float wide)
    {
        Placed(); float most = 0; var way = Vector3.zero; for (int i = 0; i < worths.Length; i++) { if (!solid[i] || (shape.now[i].mid - at).magnitude > shape.now[i].far + wide) continue; float d = wide - Hull.Gap(shape.now[i], at, at, out _, out _, out var n); n.y = 0; if (d > most) { most = d; way = (n.sqrMagnitude > .01f ? n.normalized : transform.right) * d; } } return way;
    }

    bool Snaps(out Vector3 at) => Meets(ref snapped, n => n is "Head" or "Jaw", Tuning.BiteNear, out at);
    bool Claws(int side, out Vector3 at) { string s = side == 0 ? "Right" : "Left"; return Meets(ref clawed, n => n.StartsWith(s) && (n.EndsWith("ForeFoot") || n.Contains("ForeClaw")), .16f, out at); }
    bool Meets(ref int last, System.Predicate<string> mine, float pad, out Vector3 at)
    {
        at = default; Placed(); if (Time.frameCount - last > 2) shape.Keep(); last = Time.frameCount; float first = 2; var mouth = Vector3.Dot(head.position, transform.forward);
        for (int i = 0; i < worths.Length; i++) if (mine(shape.Bone(i)) && Vector3.Dot(shape.now[i].mid, transform.forward) > mouth - 1.8f * Size && shape.Lands(i, body, pad, true, out _, out var o, out float w) && w < first) { first = w; at = o; } shape.Keep(); return first <= 1;
    }
}
