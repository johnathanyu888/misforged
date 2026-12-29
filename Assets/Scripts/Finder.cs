using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Wisp
{
    float gone = -1, wait; Vector3 eye, from;
    public void Step(Player player, Vector3 to, Color tint, float dt)
    {
        if (gone < 0) { if ((wait -= dt) > 0 || Vector3.Angle(player.Aiming, to - player.Head) < 30) return; gone = 0; eye = player.Head; from = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized * 1.3f + Vector3.down * .3f; }
        gone += dt / 1.3f; if (gone >= 1) { gone = -1; wait = 1.8f; return; } if (Random.value > dt * 70) return; var way = to - eye; float k = Mathf.SmoothStep(0, 1, gone); Effects.Now?.Spark(eye + Vector3.Slerp(from.normalized, way.normalized, k) * Mathf.Lerp(from.magnitude, way.magnitude, k) + Random.insideUnitSphere * .015f, Random.insideUnitSphere * .04f, tint, .6f, .006f);
    }
}

public class Finder : MonoBehaviour
{
    Game game; Player player; Transform beam, ring; Words label; readonly List<Tag> tags = new(); float away, told = -99, look; bool hip, lit; int taught; readonly Wisp wisp = new();
    class Tag { public Words words; public Vector3 at; public bool on; }
    public IEnumerable<string> Tags => tags.Where(t => t.on).Select(t => t.words.Said);
    public static string Named(string kind) => System.Array.IndexOf(Stuff.MetalNames, kind) >= 0 ? kind + " ore" : System.Array.IndexOf(Stuff.WoodNames, kind) >= 0 ? kind == "Moonwood" ? kind : kind + " wood" : System.Array.IndexOf(Stuff.CrystalNames, kind) >= 0 ? kind + " crystal" : "";
    public bool Shown => beam.gameObject.activeSelf; public Vector3 At => beam.position;
    public static Finder Make(Game g)
    {
        var f = new GameObject("Finder").AddComponent<Finder>(); f.transform.SetParent(g.transform); f.game = g; f.player = g.player; Transform Shape(PrimitiveType what, string called) { var o = GameObject.CreatePrimitive(what); Destroy(o.GetComponent<Collider>()); o.name = called; o.transform.SetParent(f.transform); var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = g.hot; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.SetActive(false); return o.transform; }
        f.beam = Shape(PrimitiveType.Cylinder, "Beam"); f.ring = Shape(PrimitiveType.Cylinder, "Glow on the floor"); Words Label(string text, float em) { var w = Words.Make(f.transform, default, em, Style.Prompt, 1.2f); w.Said = text; w.gameObject.SetActive(false); return w; } f.label = Label("Your sword", .10f); for (int i = 0; i < 7; i++) f.tags.Add(new Tag { words = Label("", .058f) }); return f;
    }
    void Face(Words w, Vector3 at, bool on) { if (w.gameObject.activeSelf != on) w.gameObject.SetActive(on); if (!on) return; w.transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - player.Head)); }
    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; var s = player.sword; bool lies = s.Thrown && !s.Flying && !s.Tossed && !player.paused; away = lies ? away + dt : 0; bool on = away > .7f; if (beam.gameObject.activeSelf != on) { beam.gameObject.SetActive(on); ring.gameObject.SetActive(on); }
        if (on)
        {
            var at = s.Middle; float beat = .5f + .5f * Mathf.Sin(Time.time * 4), far = Mathf.Clamp(Vector3.Distance(at, player.Head) * .003f, .006f, .03f); beam.SetPositionAndRotation(at + Vector3.up * 1.0f, Quaternion.identity); beam.localScale = new(far, .85f, far); ring.position = new(at.x, .012f, at.z); ring.localScale = new(.05f + .03f * beat, .002f, .05f + .03f * beat);
            wisp.Step(player, at, new(3, 1.9f, .6f), dt);
            if (Time.time > told + 14 && !game.tutor.Running) { told = Time.time; Hint.Say(player.Hands ? "Your sword is flying back to your hip. Reach your open hand toward it to call it sooner" : $"Point at your sword and hold {Binds.Name(Act.Hurl)} to call it back", 5); }
        }
        Face(label, s.Middle + Vector3.up * Mathf.Clamp(Vector3.Distance(s.Middle, player.Head) * .22f, .35f, 1.2f), on);
        bool side = !player.Armed && !s.Thrown && player.Hands && !player.Arm.held; if (side && !hip && taught < 3 && !game.tutor.Running && Time.timeSinceLevelLoad > 4) { taught++; Hint.Say($"Your sword is at your {(player.lefty ? "right" : "left")} hip. Reach down and close your hand to draw it", 4.5f); } hip = side; bool near = side && player.Arm.tracked && !player.Arm.Fist && player.NearHip; if (near != lit) { lit = near; s.Light(near ? game.haloMat : null); }
        if ((look -= dt) < 0) { look = .3f; Tell(game.tutor.Aim != Goal.Stone && !game.rounds.Fighting && !player.paused); } foreach (var t in tags) Face(t.words, t.at, t.on);
    }
    void Tell(bool on)
    {
        foreach (var t in tags) t.on = false; if (!on) return; int n = 0;
        foreach (var kind in Item.All.Where(i => i.by == null && i.called == null && !i.guided && Named(i.kind) != "" && (i.transform.position - player.Head).sqrMagnitude < 20).GroupBy(i => i.kind).OrderBy(g => g.Key))
        {
            if (n >= tags.Count) return; var first = kind.OrderBy(i => (i.transform.position - player.Head).sqrMagnitude).First().transform.position; var heap = kind.Where(i => (i.transform.position - first).magnitude < .8f).ToArray(); var at = Vector3.zero; foreach (var i in heap) at += i.transform.position / heap.Length; at.y = Mathf.Max(at.y + .16f, .34f);
            for (int k = 0; k < n; k++) if (Vector3.ProjectOnPlane(tags[k].at - at, Vector3.up).magnitude < .5f && Mathf.Abs(tags[k].at.y - at.y) < .10f) { at.y = tags[k].at.y + .11f; k = -1; } var t = tags[n++]; t.on = true; t.at = at; string says = Named(kind.Key) + (heap.Length > 1 ? $" x{heap.Length}" : ""); if (t.words.Said != says) t.words.Said = says;
        }
    }
}
