using System.Collections.Generic;
using UnityEngine;

public class Sounds : MonoBehaviour
{
    public static Sounds Now { get; private set; } readonly Dictionary<string, AudioClip[]> clips = new(); readonly AudioSource[] pool = new AudioSource[20]; readonly Dictionary<string, float> last = new(); int turn; AudioSource music; public readonly HashSet<string> asked = new();

    public static Sounds Make(Game g)
    {
        var s = Now = new GameObject("Sounds").AddComponent<Sounds>(); s.transform.SetParent(g.transform); for (int i = 0; i < s.pool.Length; i++) { var a = s.pool[i] = new GameObject("Sound").AddComponent<AudioSource>(); a.transform.SetParent(s.transform); a.spatialBlend = 1; a.minDistance = 1.2f; a.maxDistance = 40; a.playOnAwake = false; } s.music = s.gameObject.AddComponent<AudioSource>(); s.music.loop = true; s.Music("forge");
        g.player.sword.Struck += (hit, at, way) => s.Play(hit switch { Hit.Cut => "cut", Hit.Gash => "gash", Hit.Clang => "clang", _ => "bash" }, at, Mathf.Clamp(way.magnitude / 8, .3f, 1)); g.player.sword.Broke += () => s.Play("break", g.player.Head);
        g.forge.Did += (what, at, much) => s.Play(what, at, Mathf.Clamp(much, .35f, 1)); g.magic.Did += (what, at, much) => s.Play("magic-" + what, at); g.bell.Rung += f => s.Play("bell", g.bell.transform.position + Vector3.up, Mathf.Lerp(.5f, 1, f));
        g.rounds.Began += n => { s.Play(n == Rounds.Last ? "stinger-dragon" : "stinger-fight", g.player.Head); s.Music(n == Rounds.Last ? "dragon" : "fight"); }; g.rounds.Won += _ => { s.Play("won", g.player.Head); s.Music("forge"); }; g.rounds.Lost += () => { s.Play("lost", g.player.Head); s.Music("forge"); }; g.rounds.Swung += e => s.Play("swing", e.Chest); g.rounds.Wounded += _ => s.Play("hurt", g.player.Head); g.rounds.Came += e => { s.Play("come-" + e.kind.drop, e.Chest); e.Fell += x => s.Play("fall", x.Chest); }; return s;
    }
    AudioClip[] Find(string name) { if (clips.TryGetValue(name, out var c)) return c; var all = new List<AudioClip>(); var one = Resources.Load<AudioClip>("Sounds/" + name); if (one) all.Add(one); for (int i = 1; i < 6 && Resources.Load<AudioClip>("Sounds/" + name + i) is { } more; i++) all.Add(more); return clips[name] = all.ToArray(); }
    public void Play(string name, Vector3 at, float loud = 1)
    {
        asked.Add(name); var c = Find(name); if (c.Length == 0 || last.TryGetValue(name, out float t) && Time.unscaledTime < t + .06f) return; last[name] = Time.unscaledTime; var a = pool[turn++ % pool.Length]; a.transform.position = at; a.clip = c[Random.Range(0, c.Length)]; a.volume = loud * Save.Now.settings.sound; a.pitch = Random.Range(.94f, 1.06f); a.Play();
    }
    public void Music(string name) { asked.Add("music-" + name); var c = Find("music-" + name); music.volume = Save.Now.settings.music * .5f; if (c.Length == 0) { music.Stop(); return; } if (music.clip == c[0] && music.isPlaying) return; music.clip = c[0]; music.Play(); }
    public void Louder() => music.volume = Save.Now.settings.music * .5f;
}
