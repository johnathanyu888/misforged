using System.Collections.Generic;
using UnityEngine;

public class Sounds : MonoBehaviour
{
    public static Sounds Now { get; private set; } readonly Dictionary<string, AudioClip[]> clips = new(); readonly AudioSource[] pool = new AudioSource[28]; readonly Dictionary<string, float> last = new(); int turn; AudioSource music; public readonly HashSet<string> asked = new();

    public static Sounds Make(Game g)
    {
        var s = Now = new GameObject("Sounds").AddComponent<Sounds>(); s.transform.SetParent(g.transform); for (int i = 0; i < s.pool.Length; i++) { var a = s.pool[i] = new GameObject("Sound").AddComponent<AudioSource>(); a.transform.SetParent(s.transform); a.spatialBlend = 1; a.minDistance = 1.2f; a.maxDistance = 40; a.playOnAwake = false; } s.music = s.gameObject.AddComponent<AudioSource>(); s.music.loop = true; s.Stock(); s.game = g; s.Loop("loop-fire", new(10, 1.3f, 0), .8f, 7); s.Around(g.world.fae.Length > 0 ? g.world.fae[0] : Vector3.down * 99); s.Music("forge");
        g.player.sword.Struck += (hit, at, way) => s.Play(hit switch { Hit.Cut => "cut", Hit.Gash => "gash", Hit.Stab => "stab", Hit.Clang => "clang", _ => "bash" }, at, Mathf.Clamp(way.magnitude / 8, .3f, 1)); g.player.sword.Broke += () => s.Play("break", g.player.Head);
        g.forge.Did += (what, at, much) => s.Play(what, at, Mathf.Clamp(much, .35f, 1)); g.magic.Did += (what, at, much) => s.Spell(what, at, much, g.magic.Told);
        g.rounds.Began += n => { s.Play(n == Rounds.Last ? "stinger-dragon" : "stinger-fight", g.player.Head); s.Music(n == Rounds.Last ? "dragon" : "fight"); }; g.rounds.Won += _ => { s.Play("won", g.player.Head); s.Music("forge"); }; g.rounds.Lost += () => { s.Play("lost", g.player.Head); s.Music("forge"); }; g.rounds.Swung += e => { s.Play("swing", e.Chest); bool behind = Vector3.Angle(e.Chest - g.player.Head, g.player.Aiming) > 80; if (behind || Random.value < .6f) s.Play("say-" + e.kind.name, e.Chest, behind ? 1.5f : .9f); }; g.rounds.Cast += (e, _) => s.Play("say-" + e.kind.name, e.Chest); g.player.sword.Cutting += (e, at) => { if (e.Alive && Time.time > s.cried + .35f) { s.cried = Time.time; s.Play("hurt-" + e.kind.name, e.Chest); } }; g.rounds.Wounded += _ => s.Play("thump", g.player.Head); g.rounds.Came += e => { s.Play("say-" + e.kind.name, e.Chest, 1.2f); e.Cried += what => s.Play(what + "-" + e.kind.name, e.Chest, 1.1f); e.Fell += x => { s.Play("die-" + x.kind.name, x.Chest); s.Play("fall", x.transform.position); }; }; return s;
    }
    Game game; float cried, beat, gone; Vector3 stood; bool armed; readonly Dictionary<Enemy, (Vector3 at, float far)> steps = new(); readonly List<Enemy> dead = new(); readonly List<(AudioSource a, float loud)> loops = new();
    void Stock()
    {
        var all = new Dictionary<string, List<AudioClip>>(); foreach (var c in Resources.LoadAll<AudioClip>("Sounds")) { string n = c.name.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9'); if (!all.TryGetValue(n, out var l)) all[n] = l = new(); l.Add(c); } foreach (var (n, l) in all) clips[n] = l.ToArray();
    }
    void Loop(string name, Vector3 at, float loud, float far) { var c = Find(name); if (c.Length == 0) return; var a = new GameObject(name).AddComponent<AudioSource>(); a.transform.SetParent(transform); a.transform.position = at; a.clip = c[0]; a.loop = true; a.spatialBlend = 1; a.minDistance = 1; a.maxDistance = far; a.rolloffMode = AudioRolloffMode.Linear; a.volume = loud * Save.Now.settings.sound; a.Play(); loops.Add((a, loud)); }
    public void Beast(Dragon d) { Play("say-Dragon", d.Heart, 1.6f); d.Did += (what, at) => Play(what is "die" or "dying" ? "die-Dragon" : what is "stun" or "slice" ? "hurt-Dragon" : "say-Dragon", at, 1.4f); }
    static string Tread(string who) => who is "Knight" or "HauntedArmor" ? "stomp" : who == "Skeleton" ? "rattle" : "tread";
    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0 || !game) return; var p = game.player; var here = p.transform.position; here.y = 0; float by = (here - stood).magnitude; stood = here; if (by > 1) gone = 0; else if ((gone += by) > 1.05f) { gone = 0; Play(Under(here), here + Vector3.up * .05f, .8f); }
        if (p.Armed != armed) { armed = p.Armed; if (!p.sword.Thrown) Play(armed ? "draw" : "sheathe", p.Arm.palm, .7f); }
        foreach (var e in game.rounds.Alive) { if (!e || !e.Alive || e.Now is Enemy.State.Reeling or Enemy.State.Down or Enemy.State.Rising or Enemy.State.Stumbling) continue; var at = e.transform.position; if (!steps.TryGetValue(e, out var s)) s = (at, 0); float far = s.far + Vector3.ProjectOnPlane(at - s.at, Vector3.up).magnitude; if (far > .62f * e.rig.size * e.transform.lossyScale.y) { far = 0; Play(Tread(e.kind.name), at + Vector3.up * .05f, .8f); } steps[e] = (at, far); }
        dead.Clear(); foreach (var e in steps.Keys) if (!e || !e.Alive) dead.Add(e); foreach (var e in dead) steps.Remove(e);
        float low = game.rounds.health / Rounds.Full; if (game.rounds.Fighting && low < .35f && (beat -= dt) < 0) { beat = Mathf.Lerp(.55f, .95f, low / .35f); Play("thump", p.Head, .8f, .55f); }
    }
    AudioClip[] Find(string name) { if (clips.TryGetValue(name, out var c)) return c; var all = new List<AudioClip>(); var one = Resources.Load<AudioClip>("Sounds/" + name); if (one) all.Add(one); for (int i = 1; i < 10 && Resources.Load<AudioClip>("Sounds/" + name + i) is { } more; i++) all.Add(more); return clips[name] = all.ToArray(); }
    static readonly string[][] Voices = { new string[0], new[] { "fire" }, new[] { "wind" }, new[] { "lightning" }, new[] { "water" }, new[] { "fire", "water" }, new[] { "ice" }, new[] { "lightning", "water" }, new[] { "earth" }, new[] { "fire", "earth" }, new[] { "wind", "earth" }, new[] { "fire", "earth" }, new[] { "plant" }, new[] { "earth", "ice" }, new[] { "ice", "earth" }, new[] { "fire", "lightning", "earth" } };
    static float Step(float n) => Mathf.Pow(2, new[] { 0, 2, 4, 7, 9, 12, 14, 16 }[Mathf.Clamp(Mathf.RoundToInt(n) - 1, 0, 7)] / 12f);
    void Spell(string what, Vector3 at, float much, int mix)
    {
        asked.Add("magic-" + what); void El(float loud, float pitch = 1) { foreach (var v in Voices[mix]) Play("el-" + v, at, loud / Mathf.Sqrt(Voices[mix].Length), pitch); }
        switch (what)
        {
            case "sign": El(.38f, 1.2f); Play("link", at, .45f, Step(much)); break;
            case "duo": El(.70f, .9f); Play("grace", at, .45f, .8f); Play("thump", at, .5f, .8f); break;
            case "fist": El(.90f, 1.05f); Play("rise", at, .5f); Play("thump", at, .7f, .8f); break;
            case "blast": El(1, .8f); Play("boom", at, 1, .85f); Play("thump", at, 1, .8f); break;
            case "duo-wave": Play("rush", at, .9f, .65f); break;
            case "ignite": El(.80f); Play("grace", at, .45f, Step(much)); Play("thump", at, .45f, .9f); break;
            case "push": Play("rush", at, .60f, 1.2f); break;
            case "join": El(.55f, 1.1f); Play("grace", at, .55f, Step(much)); Play("thump", at, .70f, .8f); break;
            case "hush": Play("rise", at, .75f); break;
            case "mixed": El(.90f); Play("reveal", at, .85f); Play("boom", at, 1); break;
            case "take": Play("rush", at, .35f, .8f); break;
            case "palm": El(.35f); Play("grace", at, .35f); Play("thump", at, .80f, .7f); break;
            case "launch": El(1, 1.1f); Play("rush", at, .85f, 1.1f); Play("thump", at, .90f, .85f); break;
            case "burst": El(1, .9f); Play("boom", at, 1, 1.1f); Play("thump", at, 1); break;
            case "wave": El(1, .85f); Play("rush", at, .90f, .75f); break;
            case "link": Play("grace", at, .18f, Step(much)); break;
            case "smear": El(.80f); Play("grace", at, .40f, 1.2f); break;
            case "cancel": Play("rise", at, .45f, .8f); Play("rush", at, .40f, .7f); break;
            case "steal": Play("grace", at, .60f, 1.2f); Play("rush", at, .50f); break;
            case "pull": El(.50f); break;
            case "lock": El(.80f); Play("reveal", at, .70f); Play("boom", at, .60f); break;
            case "cast": El(.60f, .8f); break;
        }
    }
    readonly Dictionary<string, int> picked = new(); public static string Of(Item i) => i.kind is "Pine" or "Oak" or "Yew" or "Moonwood" or "Handle" ? "wood" : i.kind is "Cloudy" or "Clear" or "Bright" ? "gem" : i.tool || i.kind is "Sword" or "Guard" or "Blade" ? "metal" : "stone";
    static readonly string[] Reacts = { "ember", "steam", "ember", "molten", "spray", "grit", "sprout" }; float reacted; public void React(int pair, Vector3 at, float lap) { if (Time.time < reacted) return; reacted = Time.time + Random.Range(.28f, .42f); Play("react-" + Reacts[pair], at, .65f + .7f * Mathf.Clamp01(lap)); }
    void Around(Vector3 pool) { this.pool_ = pool; Loop("loop-water", pool + Vector3.up * .8f, .75f, 13); foreach (int s in new[] { -1, 1 }) { Loop("loop-fire", new(4.14f * s, 1.5f, 6.13f), .35f, 5); Loop("loop-fire", new(5.63f * s, 1.5f, -4.16f), .35f, 5); } var c = Find("loop-night"); if (c.Length == 0) return; var a = new GameObject("loop-night").AddComponent<AudioSource>(); a.transform.SetParent(transform); a.clip = c[0]; a.loop = true; a.spatialBlend = 0; a.volume = .5f * Save.Now.settings.sound; a.Play(); loops.Add((a, .5f)); }
    Vector3 pool_ = Vector3.down * 99; string Under(Vector3 at) { var d = at - pool_; if (d.x * d.x / 1.6f + d.z * d.z / 2.6f < 1) return "splash"; return at.z > 13.5f || at.magnitude > 16 && at.z > -8 ? "grass" : "foot"; }
    public event System.Action<string, float, float, Vector3> Heard;
    public void Play(string name, Vector3 at, float loud = 1, float pitch = 1)
    {
        asked.Add(name); var c = Find(name); if (c.Length == 0 || last.TryGetValue(name, out float t) && Time.unscaledTime < t + .06f) return; last[name] = Time.unscaledTime; var a = pool[turn++ % pool.Length]; a.transform.position = at; int pick = c.Length == 1 ? 0 : Random.Range(0, c.Length - 1); if (c.Length > 1 && picked.TryGetValue(name, out int old) && pick >= old) pick++; picked[name] = pick; a.clip = c[pick]; a.volume = loud * .6f * Random.Range(.90f, 1.05f) * Save.Now.settings.sound; a.pitch = pitch * Random.Range(.955f, 1.045f); a.Play(); Heard?.Invoke(a.clip.name, loud, a.pitch, at);
    }
    public void Music(string name) { asked.Add("music-" + name); var c = Find("music-" + name); music.volume = Save.Now.settings.music * .5f; if (c.Length == 0) { music.Stop(); return; } if (music.clip == c[0] && music.isPlaying) return; music.clip = c[0]; music.Play(); }
    public void Louder() { music.volume = Save.Now.settings.music * .5f; foreach (var (a, loud) in loops) a.volume = loud * Save.Now.settings.sound; }
    public string[] Missing { get { var none = new List<string>(); foreach (var n in asked) if (!n.StartsWith("magic-") && Find(n).Length == 0) none.Add(n); return none.ToArray(); } }
}
