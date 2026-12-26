using System.Linq;
using UnityEngine;

/// How each enemy stands when it is ready to fight. Used for pictures, and as the starting point for real idle animations.
/// Hands and feet are given as places around the enemy (right, up, forward, in meters for someone whose hips are 1 m up), and the limbs bend to reach them.
public static class Stance
{
    struct Pose { public Vector3 right, left, weapon, footR, footL; public float drop, twist, lean; }
    static Vector3 V(float x, float y, float z) => new(x, y, z);

    public static void Apply(GameObject g, string who)
    {
        var p = who switch
        {   // sword back and up behind the shield
            "Knight" => new Pose { right = V(.46f, 1.12f, .16f), left = V(-.20f, 1.12f, .38f), weapon = V(-.18f, .86f, .42f), footR = V(.20f, 0, -.24f), footL = V(-.13f, 0, .22f), drop = .07f, twist = 28, lean = 7 },
            // walks at you with the axe hanging ready
            "HauntedArmor" => new Pose { right = V(.40f, .80f, .14f), left = V(-.40f, .84f, .10f), weapon = V(-.10f, -.42f, .90f), footR = V(.17f, 0, -.20f), footL = V(-.15f, 0, .20f), drop = .05f, twist = 12, lean = 9 },
            // club resting on the shoulder
            "Bandit" => new Pose { right = V(.27f, 1.24f, .24f), left = V(-.34f, .92f, .16f), weapon = V(.20f, .62f, -.76f), footR = V(.20f, 0, -.10f), footL = V(-.17f, 0, .14f), drop = .04f, twist = -10, lean = 3 },
            // crouched, about to jump
            "Goblin" => new Pose { right = V(.46f, .92f, .26f), left = V(-.30f, .88f, .40f), weapon = V(.25f, .75f, .30f), footR = V(.24f, 0, -.22f), footL = V(-.20f, 0, .22f), drop = .17f, twist = 14, lean = 14 },
            // leans on the staff, other hand gathering a spell
            "Wizard" => new Pose { right = V(.40f, 1.12f, .30f), left = V(-.38f, 1.08f, .46f), weapon = V(.03f, 1, .02f), footR = V(.10f, 0, -.04f), footL = V(-.10f, 0, .06f), drop = 0, twist = -8, lean = 2 },
            // drags its sword, reaching out
            _ => new Pose { right = V(.36f, .86f, .10f), left = V(-.20f, 1.20f, .44f), weapon = V(.12f, -.48f, .87f), footR = V(.15f, 0, -.22f), footL = V(-.12f, 0, .20f), drop = .06f, twist = 16, lean = 10 }
        };
        var all = g.GetComponentsInChildren<Transform>(); Transform B(string n) => all.First(t => t.name == n || t.name.EndsWith(":" + n) || t.name.EndsWith("_" + n)); var root = g.transform;
        Transform hips = B("Hips"), hand = B("RightHand"), head = B("Head"); float k = root.InverseTransformPoint(B("LeftUpperLeg").position).y; Vector3 At(Vector3 v) => root.TransformPoint(v * k);
        var look = head.rotation; var grip = Quaternion.Inverse(hand.rotation) * root.TransformDirection(V(0, .43f, .903f)); var feet = new[] { B("RightFoot"), B("LeftFoot") }; var flat = feet.Select(f => f.rotation).ToArray(); float ankle = root.InverseTransformPoint(feet[0].position).y / k;
        hips.position -= root.up * p.drop * k; B("Spine").rotation = Quaternion.AngleAxis(p.twist, root.up) * Quaternion.AngleAxis(p.lean, root.right) * B("Spine").rotation; head.rotation = Quaternion.Slerp(look, head.rotation, .15f);
        var shield = all.FirstOrDefault(t => t.name.EndsWith("Shield")); var guard = shield ? shield.rotation : default;
        if (who != "Wizard")                               // a robe hides the legs, so they stay put
        {
        Bend(B("RightUpperLeg"), B("RightLowerLeg"), feet[0], At(p.footR + V(0, ankle, 0)), root.TransformDirection(V(.35f, 0, 1))); Bend(B("LeftUpperLeg"), B("LeftLowerLeg"), feet[1], At(p.footL + V(0, ankle, 0)), root.TransformDirection(V(-.15f, 0, 1)));
        feet[0].rotation = Quaternion.AngleAxis(32, root.up) * flat[0]; feet[1].rotation = Quaternion.AngleAxis(-8, root.up) * flat[1];
        }
        Bend(B("RightUpperArm"), B("RightLowerArm"), hand, At(p.right), root.TransformDirection(V(.55f, -.6f, -.6f))); Bend(B("LeftUpperArm"), B("LeftLowerArm"), B("LeftHand"), At(p.left), root.TransformDirection(V(-.6f, -.7f, -.4f)));
        if (shield) { var turn = Quaternion.AngleAxis(50, root.up); shield.rotation = turn * guard; shield.position = Vector3.Lerp(B("LeftLowerArm").position, B("LeftHand").position, .75f) + turn * root.TransformDirection(V(-.95f, 0, .31f)) * .175f * k; }          // upright, facing the attack
        hand.rotation = Quaternion.FromToRotation(hand.rotation * grip, root.TransformDirection(p.weapon)) * hand.rotation;
    }

    // Two bones reach for a point, with the joint pushed toward "pole".
    static void Bend(Transform a, Transform b, Transform c, Vector3 to, Vector3 pole)
    {
        float u = (b.position - a.position).magnitude, l = (c.position - b.position).magnitude; var way = to - a.position; float d = Mathf.Clamp(way.magnitude, Mathf.Abs(u - l) + .01f, u + l - .003f); way.Normalize();
        float cos = Mathf.Clamp((u * u + d * d - l * l) / (2 * u * d), -1, 1); var side = Vector3.ProjectOnPlane(pole, way).normalized; var joint = a.position + way * (u * cos) + side * (u * Mathf.Sqrt(1 - cos * cos)); var end = a.position + way * d;
        a.rotation = Quaternion.FromToRotation(b.position - a.position, joint - a.position) * a.rotation; b.rotation = Quaternion.FromToRotation(c.position - b.position, end - b.position) * b.rotation;
    }
}
