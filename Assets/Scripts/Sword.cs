using System.Collections.Generic;
using UnityEngine;

/// A sword with real weight. The grip stays in the hand; the blade is turned toward the hand's angle by a joint of limited strength, so weight makes it lag and gravity makes it sag.
/// Model axes: blade up +Y, sharp edges along X, grip below the origin.
public class Sword : MonoBehaviour
{
    public static readonly Vector3 Grip = new(0, -.085f, 0);
    public Vector3 hilt = new(0, .03f, 0), tip = new(0, .77f, 0);
    [Tooltip("How firmly the hand turns it. Better wood will raise these.")] public float strength = 60, damping = 4.5f, most = 40;
    public Rigidbody Body { get; private set; }
    public event System.Action<Cuttable.Hit> Struck;

    Rigidbody hand; Transform look; Vector3 palm, lastHilt, lastTip; Quaternion turn = Quaternion.identity; int skip = 2; bool inside, placed;

    public static Sword Make(Mesh mesh, Material mat)
    {
        var s = new GameObject("Sword").AddComponent<Sword>(); s.look = new GameObject("Look").transform; s.look.SetParent(s.transform, false);
        s.look.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; var r = s.look.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        s.Body = s.gameObject.AddComponent<Rigidbody>(); s.Body.interpolation = RigidbodyInterpolation.Interpolate; s.Body.maxAngularVelocity = 60; s.Body.solverIterations = 16;
        // the starter sword in lumps: steel blade tapering to the tip, guard, leather grip, pommel
        Weigh(s.Body, new[] { (new Vector3(0, .13f, 0), new Vector3(.053f, .24f, .008f), .30f), (new Vector3(0, .37f, 0), new Vector3(.050f, .24f, .007f), .26f), (new Vector3(0, .62f, 0), new Vector3(.036f, .26f, .006f), .18f), (Vector3.zero, new Vector3(.21f, .02f, .03f), .16f), (Grip, new Vector3(.03f, .15f, .036f), .14f), (new Vector3(0, -.187f, 0), new Vector3(.048f, .04f, .04f), .20f) });
        s.hand = new GameObject("Grip").AddComponent<Rigidbody>(); s.hand.isKinematic = true; s.hand.transform.position = s.transform.TransformPoint(Grip);
        var j = s.gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = s.hand; j.autoConfigureConnectedAnchor = false; j.anchor = Grip; j.connectedAnchor = Vector3.zero; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
        j.rotationDriveMode = RotationDriveMode.Slerp; j.slerpDrive = new JointDrive { positionSpring = s.strength, positionDamper = s.damping, maximumForce = s.most }; return s;
    }

    /// Mass, balance point and swing resistance from solid lumps (middle, size, kilograms).
    /// shortcut: keeps only the three main axes, right for blades with matching sides; forged lopsided ones need the full tensor.
    public static void Weigh(Rigidbody b, IEnumerable<(Vector3 at, Vector3 size, float kg)> lumps)
    {
        float m = 0; var com = Vector3.zero; foreach (var (at, _, kg) in lumps) { m += kg; com += at * kg; } com /= m; var I = Vector3.zero;
        foreach (var (at, s, kg) in lumps) { var d = at - com; I += kg * new Vector3((s.y * s.y + s.z * s.z) / 12 + d.y * d.y + d.z * d.z, (s.x * s.x + s.z * s.z) / 12 + d.x * d.x + d.z * d.z, (s.x * s.x + s.y * s.y) / 12 + d.x * d.x + d.y * d.y); }
        b.mass = m; b.centerOfMass = com; b.inertiaTensorRotation = Quaternion.identity; b.inertiaTensor = Vector3.Max(I, Vector3.one * .001f);      // spinning a thin blade along its length is nearly free, which the solver can't take
    }

    /// Where the hand is now, every frame.
    public void Hold(Vector3 at, Quaternion angle) { palm = at; turn = angle; if (!placed) Moved(); }

    /// Call when the hand jumps (a teleport, or tracking coming back), so the jump is never a hit.
    public void Moved()
    {
        placed = true; skip = 2; inside = false; hand.position = hand.transform.position = palm; hand.rotation = hand.transform.rotation = turn;
        var p = palm - turn * Grip; Body.position = transform.position = p; Body.rotation = transform.rotation = turn; Body.linearVelocity = Body.angularVelocity = Vector3.zero;
    }

    void FixedUpdate()
    {
        if (!placed) return; hand.MovePosition(palm); hand.MoveRotation(turn);
        Vector3 h = Body.position + Body.rotation * hilt, t = Body.position + Body.rotation * tip;
        if (skip > 0) skip--; else Sweep(h, t);
        lastHilt = h; lastTip = t;
    }

    void Sweep(Vector3 h, Vector3 t)
    {
        var hit = Cuttable.Hit.None; foreach (var c in Cuttable.All) { hit = c.Strike(lastHilt, lastTip, h, t, Body.rotation * Vector3.right, Time.fixedDeltaTime); if (hit != Cuttable.Hit.None) break; }
        bool fresh = hit != Cuttable.Hit.None && !(inside && hit == Cuttable.Hit.Bash); inside = hit == Cuttable.Hit.Bash;           // resting against something is one bash, not ninety a second
        if (!fresh) return; Body.angularVelocity *= hit == Cuttable.Hit.Cut ? .7f : -.3f; Struck?.Invoke(hit);
    }

    // The drawn sword keeps its grip exactly in the drawn hand, even between physics steps.
    void LateUpdate() { if (placed) look.SetPositionAndRotation(palm - transform.rotation * Grip, transform.rotation); }
    void OnDestroy() { if (hand) Destroy(hand.gameObject); }
}
