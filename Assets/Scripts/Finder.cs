using System.Linq;
using UnityEngine;

public class Finder : MonoBehaviour
{
    Game game; Player player; Transform beam, ring; Words label, ore, wood; float away, told = -99, look; bool hip, lit; int taught; Vector3 oreAt, woodAt; bool ores, woods;
    public bool Shown => beam.gameObject.activeSelf; public Vector3 At => beam.position;
    public static Finder Make(Game g)
    {
        var f = new GameObject("Finder").AddComponent<Finder>(); f.transform.SetParent(g.transform); f.game = g; f.player = g.player; Transform Shape(PrimitiveType what, string called) { var o = GameObject.CreatePrimitive(what); Destroy(o.GetComponent<Collider>()); o.name = called; o.transform.SetParent(f.transform); var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = g.hot; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.SetActive(false); return o.transform; }
        f.beam = Shape(PrimitiveType.Cylinder, "Beam"); f.ring = Shape(PrimitiveType.Cylinder, "Glow on the floor"); Words Label(string text, float em) { var w = Words.Make(f.transform, default, em, Style.Prompt, 1.2f); w.Said = text; w.gameObject.SetActive(false); return w; } f.label = Label("Your sword", .10f); f.ore = Label("Ore", .075f); f.wood = Label("Wood", .075f); return f;
    }
    void Face(Words w, Vector3 at, bool on) { if (w.gameObject.activeSelf != on) w.gameObject.SetActive(on); if (!on) return; w.transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - player.Head)); }
    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; var s = player.sword; bool lies = s.Thrown && !s.Flying && !player.paused; away = lies ? away + dt : 0; bool on = away > .7f; if (beam.gameObject.activeSelf != on) { beam.gameObject.SetActive(on); ring.gameObject.SetActive(on); }
        if (on)
        {
            var at = s.Middle; float beat = .5f + .5f * Mathf.Sin(Time.time * 4), far = Mathf.Clamp(Vector3.Distance(at, player.Head) * .003f, .006f, .03f); beam.SetPositionAndRotation(at + Vector3.up * 1.0f, Quaternion.identity); beam.localScale = new(far, .85f, far); ring.position = new(at.x, .012f, at.z); ring.localScale = new(.05f + .03f * beat, .002f, .05f + .03f * beat);
            var to = (at - player.Head).normalized; if (Vector3.Angle(player.Aiming, to) > 30 && Random.value < dt * 34) { var from = player.Head + player.Aiming * .7f; Effects.Now?.Spark(from + Random.insideUnitSphere * .02f, Vector3.ProjectOnPlane(to, player.Aiming).normalized * 1.2f, new(3, 1.9f, .6f), .5f, .007f); }
            if (Time.time > told + 14 && !game.tutor.Running) { told = Time.time; Hint.Say(player.Hands ? "Follow the light to your sword. Or stretch your open hand toward it to call it back" : $"Point at your sword and hold {Binds.Name(Act.Hurl)} to call it back", 5); }
        }
        Face(label, s.Middle + Vector3.up * Mathf.Clamp(Vector3.Distance(s.Middle, player.Head) * .22f, .35f, 1.2f), on);
        bool side = !player.Armed && !s.Thrown && player.Hands && !player.Arm.held; if (side && !hip && taught < 3 && !game.tutor.Running && Time.timeSinceLevelLoad > 4) { taught++; Hint.Say($"Your sword is at your {(player.lefty ? "right" : "left")} hip. Reach down and close your hand to draw it", 4.5f); } hip = side; bool near = side && player.Arm.tracked && !player.Arm.Fist && player.NearHip; if (near != lit) { lit = near; s.Light(near ? game.haloMat : null); }
        if ((look -= dt) < 0) { look = .3f; bool room = game.smithy.Inside && game.tutor.Aim != Goal.Stone && !game.rounds.Fighting && !player.paused; (ores, oreAt) = Heap(Stuff.MetalNames, room); (woods, woodAt) = Heap(Stuff.WoodNames, room); if (ores && woods && (oreAt - woodAt).magnitude < .45f) woodAt += Vector3.ProjectOnPlane(woodAt - oreAt, Vector3.up).normalized * .25f; } Face(ore, oreAt, ores); Face(wood, woodAt, woods);
    }
    (bool, Vector3) Heap(string[] kinds, bool room)
    {
        if (!room) return default; var all = Item.All.Where(i => i.by == null && i.called == null && !i.guided && System.Array.IndexOf(kinds, i.kind) >= 0 && (i.transform.position - Forge.Pile).magnitude < 2.2f).ToArray(); if (all.Length == 0) return default; var mid = Vector3.zero; foreach (var i in all) mid += i.transform.position / all.Length; mid.y = .42f; return (Vector3.Distance(mid, player.Head) < 4.5f, mid);
    }
}
