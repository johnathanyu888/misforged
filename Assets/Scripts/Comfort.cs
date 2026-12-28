using UnityEngine;

[DefaultExecutionOrder(110)]
public class Comfort : MonoBehaviour
{
    static readonly int Tint = Shader.PropertyToID("_Tint"), Hole = Shader.PropertyToID("_Hole"); Player player; Rounds rounds; Material edge, spot; Transform ring; GameObject veil; float dark, red, pulse, mood, stray, called; readonly Away away = new(); Words warn; Vector3 home, warnAt; float homed; bool heard, placed; public bool Astray => away.On; [System.NonSerialized] public Vector3? pretend; public static Comfort Now { get; private set; } static float blink; public static void Blink() => blink = 1; AudioLowPassFilter muffle; static readonly int Mood = Shader.PropertyToID("_MfMood");
    public static Comfort Make(Game g)
    {
        var c = Now = new GameObject("Comfort").AddComponent<Comfort>(); c.transform.SetParent(g.transform); c.player = g.player; c.rounds = g.rounds; c.veil = c.Quad("Edge", c.edge = new Material(g.edgeMat)); var r = c.Quad("Your spot", c.spot = new Material(g.edgeMat)); c.spot.SetFloat("_Ring", 1); c.ring = r.transform; c.ring.localScale = Vector3.one * .9f; c.ring.rotation = Quaternion.Euler(90, 0, 0); r.SetActive(false); g.rounds.Wounded += much => c.pulse = Mathf.Max(c.pulse, Mathf.Lerp(.55f, 1, much / Tuning.HurtFull)); var ear = FindFirstObjectByType<AudioListener>(); if (ear) { c.muffle = ear.gameObject.AddComponent<AudioLowPassFilter>(); c.muffle.enabled = false; } return c;
    }
    GameObject Quad(string name, Material m) { var g = new GameObject(name); g.transform.SetParent(transform); var q = new Mesh { name = name, vertices = new Vector3[] { new(-.5f, -.5f), new(.5f, -.5f), new(.5f, .5f), new(-.5f, .5f) }, uv = new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
    void LateUpdate()
    {
        var cam = Camera.main; if (!cam) return; float dt = Words.Tick; dark = Mathf.MoveTowards(dark, player.Hands && (player.Running || player.Pace > .5f) && Save.Now.settings.darken ? .75f : 0, dt * 2.5f); float low = rounds.Fighting ? Mathf.InverseLerp(.5f, .12f, rounds.health / Rounds.Full) : rounds.health <= 0 ? 1 : 0; red = Mathf.MoveTowards(red, low, dt * 2);
        pulse = Mathf.MoveTowards(pulse, 0, dt / Tuning.HurtFade); float blow = pulse * pulse * (3 - 2 * pulse); mood = Mathf.MoveTowards(mood, rounds.Fighting ? 1 : 0, dt * (rounds.Fighting ? Tuning.MoodIn : Tuning.MoodOut)); Shader.SetGlobalVector(Mood, new(Mathf.SmoothStep(0, 1, mood), Mathf.Max(red * .5f, blow * .6f), 0, 0)); if (muffle) { muffle.enabled = pulse > .01f; muffle.cutoffFrequency = Mathf.Lerp(16000, Tuning.HurtMuffle, Mathf.Sqrt(blow)); } float hurt = Mathf.Max(red * (.72f + .28f * Mathf.Sin(Time.unscaledTime * 5)) * .8f, blow * .85f); blink = Mathf.MoveTowards(blink, 0, dt * 2.2f); bool on = dark > .01f || hurt > .01f || blink > 0 || stray > .01f; veil.SetActive(on); if (on) { float z = .2f, h = 2 * z * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.6f; veil.transform.SetPositionAndRotation(cam.transform.position + cam.transform.forward * z, cam.transform.rotation); veil.transform.localScale = new(h * Mathf.Max(1, cam.aspect), h, 1); edge.SetColor(Tint, hurt > dark ? new(.34f, .003f, .008f, hurt) : new(0, 0, 0, dark)); edge.SetFloat(Hole, hurt > dark ? Mathf.Lerp(.55f, .42f, blow) : .34f); if (stray > dark && stray > hurt) { edge.SetColor(Tint, new(.75f, .34f, .02f, stray * (.62f + .16f * Mathf.Sin(Time.unscaledTime * 6)))); edge.SetFloat(Hole, .46f); } if (blink > 0) { edge.SetColor(Tint, new(0, 0, 0, Mathf.SmoothStep(0, 1, blink * 1.5f))); edge.SetFloat(Hole, -20); } }
        Strays(cam.transform, dt);
    }
    void Recentre(UnityEngine.XR.XRInputSubsystem _) => homed = 0;
    void Strays(Transform cam, float dt)
    {
        bool on = pretend != null || player.Vr && !player.Desk; ring.gameObject.SetActive(on); if (!on) { away.Reset(); Warn(false, default, dt, cam); return; }
        if (!heard && player.Vr) { var all = new System.Collections.Generic.List<UnityEngine.XR.XRInputSubsystem>(); SubsystemManager.GetSubsystems(all); foreach (var s in all) { s.trackingOriginUpdated += Recentre; heard = true; } }
        var rig = cam.parent; var here = pretend ?? Lean.Axis(cam.localPosition, cam.localRotation); if (pretend == null && homed < 1.5f) { homed = here.sqrMagnitude < .0001f ? 0 : homed + dt; home = here; if (homed >= 1.5f && !placed) { placed = true; var g = Game.Now; if (!rounds.Fighting && Smithy.From(player.Head) < 5) { if (g.tutor.Holding) g.tutor.Face(); else player.Travel(Smithy.Stand, g.forge.top.position); } } } var gap = here - home; gap.y = 0; if (pretend == null) { if (gap.magnitude < .06f) home += gap * Mathf.Min(1, dt * .15f); } var at = rig.TransformPoint(pretend != null ? cam.localPosition - gap : new(home.x, here.y, home.z)); if (pretend == null && player.leans && !away.On) at = player.Neutral; at.y = player.transform.position.y + .02f; ring.position = at; float off = gap.magnitude; if (pretend == null && home.y - here.y > .15f) off = Mathf.Min(off, .5f); bool was = away.On; away.Step(off, dt); if (pretend == null) { var moved = here - rest; moved.y = 0; if (moved.magnitude > .2f) { rest = here; calm = 0; } else calm += dt; if (away.On && calm > 4) { home = here; away.Reset(); var g = Game.Now; if (g.tutor.Holding && !player.Off.held && !player.Arm.held && !g.forge.metal.Any) g.tutor.Face(); } }
        spot.SetColor(Tint, Color.Lerp(new(.5f, .7f, 1, .12f), new(1, .5f, .12f, away.On ? .75f + .25f * Mathf.Sin(Time.unscaledTime * 6) : .9f), Mathf.InverseLerp(Away.In, Away.Out, off))); ring.localScale = Vector3.one * (away.On ? 1.05f + .08f * Mathf.Sin(Time.unscaledTime * 6) : .9f);
        if (away.On && (!was || (called -= dt) < 0)) { called = 3; Sounds.Now?.Play("warn", at + Vector3.up, 1); } Warn(away.On, at, dt, cam);
    }
    void Warn(bool on, Vector3 at, float dt, Transform cam)
    {
        stray = Mathf.MoveTowards(stray, on ? 1 : 0, dt * 3); if (warn && warn.Done) { Destroy(warn.gameObject); warn = null; } if (!on) { if (warn) warn.Leave(); return; } if (!warn || warn.Leaving) { if (warn) Destroy(warn.gameObject); warn = Words.Make(transform, default, .075f, Style.Crit, 1.7f); warnAt = Vector3.zero; }
        var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var to = Vector3.ProjectOnPlane(at - cam.position, Vector3.up); float a = Vector3.SignedAngle(f, to, Vector3.up); if (Time.unscaledTime > said) { said = Time.unscaledTime + .8f; warn.Said = "You left your spot\n" + (Mathf.Abs(a) < 45 ? "Step forward" : Mathf.Abs(a) > 135 ? "Step back" : a > 0 ? "Step to your right" : "Step to your left"); } var spotted = cam.position + f * 1.3f + Vector3.up * .12f; warnAt = warnAt == Vector3.zero || (warnAt - spotted).magnitude > 1.5f ? spotted : Vector3.Lerp(warnAt, spotted, 1 - Mathf.Exp(-dt * 7)); warn.transform.SetPositionAndRotation(warnAt, Quaternion.LookRotation(warnAt - cam.position));
        if (Random.value < dt * 30) Effects.Now?.Spark(new Vector3(cam.position.x, at.y + .04f, cam.position.z) + to.normalized * .2f + Random.insideUnitSphere * .03f, to.normalized * 1.3f + Vector3.up * .15f, new(3, 1.3f, .3f), .5f, .007f);
    }
    float said, calm; Vector3 rest;
    void OnDestroy() { if (heard) { var all = new System.Collections.Generic.List<UnityEngine.XR.XRInputSubsystem>(); SubsystemManager.GetSubsystems(all); foreach (var s in all) s.trackingOriginUpdated -= Recentre; } Shader.SetGlobalVector(Mood, Vector4.zero); Destroy(edge); Destroy(spot); }
}

public class Away
{
    public const float In = .30f, Out = .55f; float over; public bool On { get; private set; }
    public bool Step(float off, float dt) { over = off > Out ? over + dt : 0; if (On ? off < In : over > .30f) On = !On; return On; }
    public void Reset() { On = false; over = 0; }
}
