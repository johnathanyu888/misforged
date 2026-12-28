using UnityEngine;

public class Runner : MonoBehaviour
{
    Stance rig; Material look; Stance.Pose rest; float age; bool placed;
    public static Runner Make(Game g, Transform on)
    {
        var o = Instantiate(g.Foe("Bandit"), on); o.name = "Runner"; if (o.TryGetComponent<Garment>(out var cloth)) Destroy(cloth); var r = o.AddComponent<Runner>(); r.look = new Material(g.ghostMat); foreach (var s in o.GetComponentsInChildren<Renderer>()) { s.sharedMaterial = r.look; s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } r.rig = new Stance(o, "Bandit"); r.rest = Stance.Ready("Bandit"); return r;
    }
    public void Stand(Vector3 head, Vector3 way) { if (placed && Vector3.ProjectOnPlane(transform.position - head, Vector3.up).magnitude < 3.2f) return; placed = true; var side = Vector3.Cross(Vector3.up, way); var at = head + way * 1.9f + side * .95f; at.y = 0; transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.Slerp(way, side, .35f))); }
    void LateUpdate()
    {
        age += Time.deltaTime; float a = age * 8.5f, l = Mathf.Max(0, Mathf.Sin(a)), r = Mathf.Max(0, -Mathf.Sin(a)), s = Mathf.Sin(a); var p = rest; p.twist = 8 * s; p.lean = 7; p.drop = .05f + .035f * Mathf.Cos(a * 2); p.footL = new(-.11f, .30f * l, .02f + .16f * l); p.footR = new(.11f, .30f * r, .02f + .16f * r); p.pitchL = 28 * l; p.pitchR = 28 * r; p.right = new(.27f, 1.02f + .10f * s, .20f + .20f * s); p.left = new(-.27f, 1.02f - .10f * s, .20f - .20f * s); rig.Set(p); look.SetFloat("_Seen", Mathf.Clamp01(age * 2) * .9f);
    }
    void OnDestroy() => Destroy(look);
}
