using UnityEngine;

[DefaultExecutionOrder(110)]
public class Comfort : MonoBehaviour
{
    static readonly int Tint = Shader.PropertyToID("_Tint"), Hole = Shader.PropertyToID("_Hole"); Player player; Rounds rounds; Material edge, spot; Transform ring; GameObject veil; float dark, red, pulse, mood; AudioLowPassFilter muffle; static readonly int Mood = Shader.PropertyToID("_MfMood");
    public static Comfort Make(Game g)
    {
        var c = new GameObject("Comfort").AddComponent<Comfort>(); c.transform.SetParent(g.transform); c.player = g.player; c.rounds = g.rounds; c.veil = c.Quad("Edge", c.edge = new Material(g.edgeMat)); var r = c.Quad("Your spot", c.spot = new Material(g.edgeMat)); c.spot.SetFloat("_Ring", 1); c.ring = r.transform; c.ring.localScale = Vector3.one * .9f; c.ring.rotation = Quaternion.Euler(90, 0, 0); r.SetActive(false); g.rounds.Wounded += much => c.pulse = Mathf.Max(c.pulse, Mathf.Lerp(.55f, 1, much / Tuning.HurtFull)); var ear = FindFirstObjectByType<AudioListener>(); if (ear) { c.muffle = ear.gameObject.AddComponent<AudioLowPassFilter>(); c.muffle.enabled = false; } return c;
    }
    GameObject Quad(string name, Material m) { var g = new GameObject(name); g.transform.SetParent(transform); var q = new Mesh { name = name, vertices = new Vector3[] { new(-.5f, -.5f), new(.5f, -.5f), new(.5f, .5f), new(-.5f, .5f) }, uv = new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
    void LateUpdate()
    {
        var cam = Camera.main; if (!cam) return; float dt = Words.Tick; dark = Mathf.MoveTowards(dark, player.Vr && player.Running && Save.Now.settings.darken ? .75f : 0, dt * 2.5f); float low = rounds.Fighting ? Mathf.InverseLerp(.5f, .12f, rounds.health / Rounds.Full) : rounds.health <= 0 ? 1 : 0; red = Mathf.MoveTowards(red, low, dt * 2);
        pulse = Mathf.MoveTowards(pulse, 0, dt / Tuning.HurtFade); float blow = pulse * pulse * (3 - 2 * pulse); mood = Mathf.MoveTowards(mood, rounds.Fighting ? 1 : 0, dt * (rounds.Fighting ? Tuning.MoodIn : Tuning.MoodOut)); Shader.SetGlobalVector(Mood, new(Mathf.SmoothStep(0, 1, mood), Mathf.Max(red * .5f, blow * .6f), 0, 0)); if (muffle) { muffle.enabled = pulse > .01f; muffle.cutoffFrequency = Mathf.Lerp(16000, Tuning.HurtMuffle, Mathf.Sqrt(blow)); } float hurt = Mathf.Max(red * (.72f + .28f * Mathf.Sin(Time.unscaledTime * 5)) * .8f, blow * .85f); bool on = dark > .01f || hurt > .01f; veil.SetActive(on); if (on) { float z = .2f, h = 2 * z * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.6f; veil.transform.SetPositionAndRotation(cam.transform.position + cam.transform.forward * z, cam.transform.rotation); veil.transform.localScale = new(h * Mathf.Max(1, cam.aspect), h, 1); edge.SetColor(Tint, hurt > dark ? new(.34f, .003f, .008f, hurt) : new(0, 0, 0, dark)); edge.SetFloat(Hole, hurt > dark ? Mathf.Lerp(.55f, .42f, blow) : .34f); }
        ring.gameObject.SetActive(player.Vr); if (!player.Vr) return; var home = player.transform.position; float off = Vector3.ProjectOnPlane(player.Head - home, Vector3.up).magnitude; ring.position = home + Vector3.up * .02f; spot.SetColor(Tint, Color.Lerp(new(.5f, .7f, 1, .12f), new(1, .55f, .15f, .9f), Mathf.InverseLerp(.25f, .6f, off)));
    }
    void OnDestroy() { Shader.SetGlobalVector(Mood, Vector4.zero); Destroy(edge); Destroy(spot); }
}
