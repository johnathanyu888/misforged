using System.Linq;
using UnityEngine;
using UnityEngine.XR.Hands;

/// One of the player's hands. The model is a right hand, palm down with fingers forward, which is also how a tracked wrist is measured; the left hand is the same model mirrored.
public class Gauntlet : MonoBehaviour
{
    static readonly string[] Fingers = { "Thumb", "Index", "Middle", "Ring", "Little" }, Parts = { "Proximal", "Intermediate", "Distal" };
    static readonly XRHandJointID[] Joints = {
        XRHandJointID.ThumbMetacarpal, XRHandJointID.ThumbProximal, XRHandJointID.ThumbDistal, XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal,
        XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal, XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal,
        XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal };
    Transform[] bones; Quaternion[] bind, aim; Quaternion palm; bool left;

    public static Gauntlet Make(GameObject model, Material mat, bool left)
    {
        var g = Instantiate(model); g.name = left ? "Left hand" : "Right hand"; g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var h = g.AddComponent<Gauntlet>(); h.left = left;
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = mat; r.updateWhenOffscreen = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        var all = g.GetComponentsInChildren<Transform>(); h.bones = Fingers.SelectMany(f => Parts.Select(p => all.First(t => t.name.EndsWith(f + p)))).ToArray(); h.bind = h.bones.Select(b => b.rotation).ToArray(); h.palm = h.bones[3].parent.rotation; h.aim = new Quaternion[15];
        for (int i = 0; i < 15; i++) { int k = i - i % 3 + Mathf.Min(i % 3, 1); h.aim[i] = Quaternion.LookRotation(h.bones[k + 1].position - h.bones[k].position, Vector3.up); }       // the way each finger bone points at rest
        g.transform.localScale = new(left ? -1 : 1, 1, 1); return h;
    }

    /// Turns finger joint i (thumb to little, three each) the way a tracked joint is turned, measured from the wrist.
    void Finger(int i, Quaternion q) { var parent = i % 3 == 0 ? palm : now[i - 1]; now[i] = q * Quaternion.Inverse(aim[i]) * bind[i]; bones[i].localRotation = Quaternion.Inverse(parent) * now[i]; }
    readonly Quaternion[] now = new Quaternion[15];

    /// Follows a tracked hand. "space" turns tracking positions into world ones. False when the wrist can't be seen.
    public bool Track(XRHand hand, Transform space, out Pose wrist)
    {
        if (!hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out wrist)) return false; var back = Quaternion.Inverse(wrist.rotation);
        for (int i = 0; i < 15; i++) { if (hand.GetJoint(Joints[i]).TryGetPose(out var p)) { var q = back * p.rotation; Finger(i, left ? new(q.x, -q.y, -q.z, q.w) : q); } else Finger(i, i % 3 == 0 ? aim[i] : now[i - 1] * Quaternion.Inverse(bind[i - 1]) * aim[i]); }
        wrist = new Pose(space.TransformPoint(wrist.position), space.rotation * wrist.rotation); transform.SetPositionAndRotation(wrist.position, wrist.rotation); return true;
    }

    /// Without tracking: fingers curled from 0 (open) to 1 (fist).
    public void Curl(float c) { for (int i = 0; i < 15; i++) Finger(i, (i < 3 ? Quaternion.Euler((10 + 16 * (i % 3)) * c, 55 * c * (i % 3 + 1) / 3, 0) : Quaternion.Euler((62 + 78 * (i % 3)) * c, 0, 0)) * aim[i]); }

    /// The hand angle that holds a sword at this angle, and the other way round. The blade leaves on the thumb side and the knuckles lead the cut.
    public static Quaternion ForSword(Quaternion sword) => sword * Quaternion.LookRotation(Vector3.right, Vector3.back);
    public static Quaternion ToSword(Quaternion hand) => hand * Quaternion.Inverse(Quaternion.LookRotation(Vector3.right, Vector3.back)) * Quaternion.Euler(0, 0, -18);      // a relaxed fist tips the blade forward
    public static readonly Vector3 Palm = new(0, -.034f, .078f);
}
