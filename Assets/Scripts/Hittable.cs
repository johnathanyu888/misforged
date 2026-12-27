using System.Collections.Generic;
using UnityEngine;

public enum Hit { None, Bash, Cut, Gash, Clang, Stab }

public abstract class Hittable : MonoBehaviour
{
    public static readonly List<Hittable> All = new();
    public const float MinSpeed = 2.5f, MaxAngle = 60;
    public Vector3 Where { get; protected set; } public Vector3 Way { get; protected set; } public float Girth { get; protected set; } = .075f; public float Hard { get; protected set; } = 1;
    Vector3 faced; public Vector3 Facet { get => faced == default || Vector3.Dot(faced, Way) > 0 ? -Way.normalized : faced; protected set => faced = value.normalized; }
    protected virtual void OnEnable() => All.Add(this);
    protected virtual void OnDisable() => All.Remove(this);

    public abstract Hit Strike(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt, Sword by = null);

    protected static (Vector3 hilt, Vector3 tip) At(Vector3 h0, Vector3 t0, Vector3 h1, Vector3 t1, float k) { var h = Vector3.Lerp(h0, h1, k); return (h, h + (Vector3.Lerp(t0, t1, k) - h).normalized * (t1 - h1).magnitude); }
    protected static int Steps(Vector3 h0, Vector3 t0, Vector3 h1, Vector3 t1) => Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((t1 - t0).magnitude, (h1 - h0).magnitude) / .03f), 1, 200);
    protected static Vector3 Moving(Vector3 h0, Vector3 t0, Vector3 h1, Vector3 t1, float f, Vector3 blade, float dt) => Vector3.ProjectOnPlane(Vector3.Lerp(h1, t1, f) - Vector3.Lerp(h0, t0, f), blade) / dt;
    protected static bool Stabs(Vector3 tip0, Vector3 tip1, Vector3 blade, Vector3 across, float f, float dt, Sword by, out float drive) { drive = Vector3.Dot(tip1 - tip0, blade) / dt; return by && !by.Thrown && by.live && f > .55f && drive > Tuning.StabFrom && drive > across.magnitude * .8f; }
    protected static bool Cuts(Vector3 v, Vector3 edge, float f, Sword by) { float off = Vector3.Angle(v, edge); return v.magnitude >= MinSpeed && Mathf.Min(off, 180 - off) <= MaxAngle && (!by || by.Sharp(f)); }
}
