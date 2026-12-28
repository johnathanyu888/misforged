using System.Collections.Generic;
using UnityEngine;

public class Tear : Hittable
{
    public System.Action Cut; Material mat; float open, age; bool shut; static readonly int Open = Shader.PropertyToID("_Open"), Home = Shader.PropertyToID("_Home"); const float Tall = 2.0f;
    public static Tear Make(Vector3 at, Vector3 from, bool home, System.Action cut)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "Tear"; Destroy(g.GetComponent<Collider>()); g.transform.SetPositionAndRotation(new(at.x, 1.25f, at.z), Quaternion.LookRotation(Vector3.ProjectOnPlane(at - from, Vector3.up))); g.transform.localScale = new(.95f, Tall, 1); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sharedMaterial = new Material(Game.Now.tearMat); var t = g.AddComponent<Tear>(); t.mat = r.sharedMaterial; t.mat.SetFloat(Home, home ? 1 : 0); t.mat.SetFloat(Open, 0); t.Cut = cut; Sounds.Now?.Play("rift", g.transform.position); Effects.Now?.Burst(g.transform.position, new(3, 1.6f, .5f), 34, 1.8f, .005f, .3f); return t;
    }
    public override Hit Strike(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt, Sword by = null)
    {
        if (shut || age < .5f || !by) return Hit.None; var p = transform.position; float d = PlayerBody.Closest(hilt1, tip1, p - Vector3.up * .8f, p + Vector3.up * .8f, out _), v = (tip1 - tip0).magnitude / dt; if (d > .30f || v < 2.2f) return Hit.None; shut = true; Effects.Now?.Burst(p, new(3, 1.6f, .5f), 60, 3, .007f, .4f); Sounds.Now?.Play("rift", p); Cut?.Invoke(); return Hit.None;
    }
    public void Shut() { shut = true; Cut = null; }
    void Update()
    {
        float dt = Time.deltaTime; age += dt; open = Mathf.MoveTowards(open, shut ? 0 : .46f + .05f * Mathf.Sin(age * 2.1f), dt * (shut ? 3 : .8f)); mat.SetFloat(Open, open); if (shut && open <= 0) { Destroy(gameObject); return; }
        if (!shut && Random.value < dt * 16) Effects.Now?.Spark(transform.TransformPoint(Random.Range(-.25f, .25f), Random.Range(-.4f, .4f), 0), Vector3.up * Random.Range(.2f, .7f) + Random.insideUnitSphere * .3f, new(3, 1.4f, .35f), .8f, .004f);
    }
    void OnDestroy() => Destroy(mat);
}

public class Smithy : MonoBehaviour
{
    static readonly Vector3 A = new(7.3f, 0, 2.7f), B = new(7.9f, 0, -3.2f); public static readonly Vector3 Stand = new(5.75f, 0, 2.0f), Door = new(3.9f, 0, .4f), Yard = new(0, 0, -1.5f); const float In = 4.3f, Out = 4.8f; public const float Delay = 5;
    Game game; Player player; Rounds rounds; Tear tear; LineRenderer edge; Transform[] lights; float left = -1, won = -1, still, bright; int told; Vector3 stood; public bool Ready { get; private set; } public bool Inside { get; private set; } public float Left => left; public Tear Way => tear;

    public static Smithy Make(Game g)
    {
        var s = new GameObject("Smithy").AddComponent<Smithy>(); s.transform.SetParent(g.transform); s.game = g; s.player = g.player; s.rounds = g.rounds; g.rounds.Began += _ => { s.left = -1; s.Ready = false; s.Close(); }; g.rounds.Won += _ => { s.Ready = false; s.won = 0; }; g.rounds.Rose += () => s.Return(false);
        s.edge = new GameObject("Edge of the smithy").AddComponent<LineRenderer>(); s.edge.transform.SetParent(s.transform); s.edge.transform.rotation = Quaternion.Euler(90, 0, 0); s.edge.alignment = LineAlignment.TransformZ; s.edge.sharedMaterial = g.hot; s.edge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var line = new List<Vector3>(); for (int i = 0; i <= 90; i++) { float a = (80 + i * 2.2f) * Mathf.Deg2Rad; var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var p = (way.z > 0 ? A : B) + way * Out; if (new Vector2(p.x, p.z).magnitude < 8.9f) line.Add(p + Vector3.up * .012f); } s.edge.positionCount = line.Count; s.edge.SetPositions(line.ToArray());
        s.lights = new Transform[16]; for (int i = 0; i < 16; i++) { var l = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(l.GetComponent<Collider>()); l.name = "Way light"; l.transform.SetParent(s.transform); var r = l.GetComponent<MeshRenderer>(); r.sharedMaterial = g.hot; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.SetActive(false); s.lights[i] = l.transform; } return s;
    }
    public static float From(Vector3 p) { p.y = 0; return PlayerBody.Closest(p, p, A, B, out _); }
    System.Collections.IEnumerator Start() { yield return null; if (Save.On && !game.tutor.Running) Return(true); }
    void Close() { if (tear) tear.Shut(); tear = null; }
    public void Return(bool ready) { Close(); left = won = -1; player.Travel(Stand, game.forge.top.position); Ready = true; Inside = true; if (!ready) Hint.Say("Your sword shattered. Its metal is back at the forge.", 5); }
    public void Arm() { Ready = true; Inside = From(player.Head) < In; if (!Inside) Count(); }
    void Count() { if (left < 0 && !rounds.Fighting && Ready) { left = Delay; told = 0; Close(); } }
    public void Go() { Ready = true; Close(); Leave(); }
    void Leave() { tear = null; player.Travel(Yard, Yard + Vector3.forward); Inside = false; Count(); }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; bool held = game.tutor.Holding; float d = From(player.Head); bool was = Inside; Inside = Inside ? d < Out : d < In; bool idle = !rounds.Fighting && rounds.health > 0;
        float glow = held || !idle || !Ready ? 0 : left > 0 ? 1 : Mathf.InverseLerp(4.5f, 1.2f, Out - d); bright = Mathf.MoveTowards(bright, glow, dt * 2); edge.enabled = bright > .01f; edge.widthMultiplier = .012f + .03f * bright; edge.startColor = edge.endColor = new Color(1, .72f, .34f);
        if (won >= 0 && idle) { won += dt; if (won > 3.2f && !tear && !Inside) { Hint.Say("Cut this rift to return to the smithy, or follow the lights.", 6); var to = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; tear = Tear.Make(player.Head + to * 1.35f, player.Head, true, () => Return(true)); won = -1; } }
        Lights(idle && !Ready && !Inside); if (!idle || held) { left = -1; return; }
        if (Inside && !was || Inside && !Ready) { if (left > 0) Hint.Say("Safe in the smithy. Leave when you are ready.", 3); if (!Ready && tear) Close(); left = won = -1; Ready = true; }
        if (!Inside && Ready) Count(); if (left > 0) { left -= dt; int n = Mathf.CeilToInt(left); if (n != told && n > 0) { told = n; Hint.Say("Raid in " + Words.Count(n), 1.4f, Style.Banner); Sounds.Now?.Play("thump", game.player.Head, 1, .7f); } if (left <= 0) { left = -1; rounds.Begin(); } return; }
        if (!Inside || !Ready) return; bool free = player.Armed && !player.Off.held; still = free && Vector3.ProjectOnPlane(player.Head - stood, Vector3.up).magnitude < .35f ? still + dt : 0; if (still == 0) stood = player.Head; if (player.jogs) { if (tear) Close(); return; }
        if (free && still > 3 && !tear) { var to = Vector3.ProjectOnPlane(Yard - player.Head, Vector3.up).normalized; tear = Tear.Make(player.Head + to * 1.25f, player.Head, false, Leave); Hint.Say("Cut the rift when you are ready to fight.", 5); } else if (tear && (!free || (tear.transform.position - player.Head).magnitude > 2.4f)) Close();
    }
    void Lights(bool on)
    {
        var from = new Vector3(player.Head.x, .05f, player.Head.z); var to = Door + Vector3.up * .05f; float far = (to - from).magnitude; for (int i = 0; i < lights.Length; i++) { float at = 1.1f + i * .55f; bool show = on && at < far; if (lights[i].gameObject.activeSelf != show) lights[i].gameObject.SetActive(show); if (!show) continue; var p = Vector3.Lerp(from, to, at / far); float wave = Mathf.Pow(.5f + .5f * Mathf.Sin(Time.time * 5 - i * .8f), 3); lights[i].position = p + Vector3.up * (.05f * wave); lights[i].localScale = Vector3.one * (.022f + .040f * wave); }
    }
}
