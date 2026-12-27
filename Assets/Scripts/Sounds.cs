using System.Collections.Generic;
using UnityEngine;

public class Sounds : MonoBehaviour
{
    public static Sounds Now { get; private set; } readonly Dictionary<string, AudioClip[]> clips = new(); readonly AudioSource[] pool = new AudioSource[28]; readonly Dictionary<string, float> last = new(); int turn; AudioSource music; public readonly HashSet<string> asked = new();

    public static Sounds Make(Game g)
    {
        var s = Now = new GameObject("Sounds").AddComponent<Sounds>(); s.transform.SetParent(g.transform); for (int i = 0; i < s.pool.Length; i++) { var a = s.pool[i] = new GameObject("Sound").AddComponent<AudioSource>(); a.transform.SetParent(s.transform); a.spatialBlend = 1; a.minDistance = 1.2f; a.maxDistance = 40; a.playOnAwake = false; } s.music = s.gameObject.AddComponent<AudioSource>(); s.music.loop = true; s.Music("forge");
        g.player.sword.Struck += (hit, at, way) => s.Play(hit switch { Hit.Cut => "cut", Hit.Gash => "gash", Hit.Stab => "stab", Hit.Clang => "clang", _ => "bash" }, at, Mathf.Clamp(way.magnitude / 8, .3f, 1)); g.player.sword.Broke += () => s.Play("break", g.player.Head);
        g.forge.Did += (what, at, much) => s.Play(what, at, Mathf.Clamp(much, .35f, 1)); g.magic.Did += (what, at, much) => s.Spell(what, at, much, g.magic.Told); g.bell.Rung += f => s.Play("bell", g.bell.transform.position + Vector3.up, Mathf.Lerp(.5f, 1, f));
        g.rounds.Began += n => { s.Play(n == Rounds.Last ? "stinger-dragon" : "stinger-fight", g.player.Head); s.Music(n == Rounds.Last ? "dragon" : "fight"); }; g.rounds.Won += _ => { s.Play("won", g.player.Head); s.Music("forge"); }; g.rounds.Lost += () => { s.Play("lost", g.player.Head); s.Music("forge"); }; g.rounds.Swung += e => s.Play("swing", e.Chest); g.rounds.Wounded += _ => s.Play("thump", g.player.Head); g.rounds.Came += e => { s.Play("come-" + e.kind.drop, e.Chest); e.Fell += x => s.Play("fall", x.Chest); }; return s;
    }
    AudioClip[] Find(string name) { if (clips.TryGetValue(name, out var c)) return c; var all = new List<AudioClip>(); var one = Resources.Load<AudioClip>("Sounds/" + name); if (one) all.Add(one); for (int i = 1; i < 6 && Resources.Load<AudioClip>("Sounds/" + name + i) is { } more; i++) all.Add(more); return clips[name] = all.ToArray(); }
    static readonly string[][] Voices = { new string[0], new[] { "fire" }, new[] { "wind" }, new[] { "lightning" }, new[] { "water" }, new[] { "fire", "water" }, new[] { "ice" }, new[] { "lightning", "water" }, new[] { "earth" }, new[] { "fire", "earth" }, new[] { "wind", "earth" }, new[] { "fire", "earth" }, new[] { "plant" }, new[] { "earth", "ice" }, new[] { "ice", "earth" }, new[] { "fire", "lightning", "earth" } };
    static float Step(float n) => Mathf.Pow(2, new[] { 0, 2, 4, 7, 9, 12, 14, 16 }[Mathf.Clamp(Mathf.RoundToInt(n) - 1, 0, 7)] / 12f);
    void Spell(string what, Vector3 at, float much, int mix)
    {
        asked.Add("magic-" + what); void El(float loud, float pitch = 1) { foreach (var v in Voices[mix]) Play("el-" + v, at, loud / Mathf.Sqrt(Voices[mix].Length), pitch); }
        switch (what)
        {
            case "sign": Play("grace", at, .30f, 1.35f); break;
            case "ignite": El(.80f); Play("grace", at, .45f, Step(much)); Play("thump", at, .45f, .9f); break;
            case "push": Play("rush", at, .60f, 1.2f); break;
            case "join": El(.55f, 1.1f); Play("grace", at, .55f, Step(much)); Play("thump", at, .70f, .8f); break;
            case "hush": Play("rise", at, .75f); break;
            case "mixed": El(.90f); Play("reveal", at, .85f); Play("boom", at, 1); break;
            case "take": Play("rush", at, .35f, .8f); break;
            case "palm": El(.35f); Play("grace", at, .35f); Play("thump", at, .80f, .7f); break;
            case "launch": El(1, 1.1f); Play("rush", at, .85f, 1.1f); Play("thump", at, .90f, .85f); break;
            case "burst": El(1, .9f); Play("boom", at, 1, 1.1f); Play("thump", at, 1); break;
            case "wave": El(1, .85f); Play("rush", at, .90f, .75f); Play("boom", at, .80f); break;
            case "link": Play("grace", at, .18f, Step(much)); break;
            case "smear": El(.80f); Play("grace", at, .40f, 1.2f); break;
            case "cancel": Play("rise", at, .45f, .8f); Play("rush", at, .40f, .7f); break;
            case "steal": Play("grace", at, .60f, 1.2f); Play("rush", at, .50f); break;
            case "pull": El(.50f); break;
            case "lock": El(.80f); Play("reveal", at, .70f); Play("boom", at, .60f); break;
            case "cast": El(.60f, .8f); break;
        }
    }
    public event System.Action<string, float, float, Vector3> Heard;
    public void Play(string name, Vector3 at, float loud = 1, float pitch = 1)
    {
        asked.Add(name); var c = Find(name); if (c.Length == 0 || last.TryGetValue(name, out float t) && Time.unscaledTime < t + .06f) return; last[name] = Time.unscaledTime; var a = pool[turn++ % pool.Length]; a.transform.position = at; a.clip = c[Random.Range(0, c.Length)]; a.volume = loud * .6f * Save.Now.settings.sound; a.pitch = pitch * Random.Range(.97f, 1.03f); a.Play(); Heard?.Invoke(a.clip.name, loud, a.pitch, at);
    }
    public void Music(string name) { asked.Add("music-" + name); var c = Find("music-" + name); music.volume = Save.Now.settings.music * .5f; if (c.Length == 0) { music.Stop(); return; } if (music.clip == c[0] && music.isPlaying) return; music.clip = c[0]; music.Play(); }
    public void Louder() => music.volume = Save.Now.settings.music * .5f;
}
