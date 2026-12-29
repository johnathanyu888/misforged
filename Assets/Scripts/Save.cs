using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class Settings
{
    public bool lefty, room, leans, jogs = true, darken = true, subtitles = true, flashes = true; public int glow; public float height, bounce = 1.5f, sound = 1, music = .6f; public int[] keys = (int[])Binds.Default.Clone();
}

public enum Act { Forward, Back, Left, Right, Grab, Sheathe, Fire, Wind, Water, Stone, Cancel, Throw, Smear, Menu, Hurl, Stab, Combine, Wave, Rune }
public static class Binds
{
    public static readonly string[] Names = { "Walk forward", "Walk back", "Walk left", "Walk right", "Grab, let go", "Put sword away", "Fire", "Wind", "Water", "Stone", "Cancel spell", "Throw spell", "Smear on sword", "Menu", "Throw sword, call it back", "Stab", "Close your fist on the elements", "Elemental wave", "Draw a rune on the blade" };
    public static readonly int[] Default = { (int)Key.W, (int)Key.S, (int)Key.A, (int)Key.D, (int)Key.Space, (int)Key.F, (int)Key.Digit1, (int)Key.Digit2, (int)Key.Digit3, (int)Key.Digit4, (int)Key.Z, (int)Key.G, (int)Key.R, (int)Key.M, (int)Key.T, (int)Key.X, (int)Key.C, (int)Key.V, (int)Key.N };
    public static Key Of(Act a) => (Key)Save.Now.settings.keys[(int)a];
    public static string Name(Act a) => Of(a).ToString().Replace("Digit", ""); static Act pressed; static int pressedAt = -1; static float holds; public static void Press(Act a, float hold = .55f) { pressed = a; pressedAt = Time.frameCount; holds = Time.time + hold; }
    public static bool Held(Act a) => Keyboard.current != null && Keyboard.current[Of(a)].isPressed || pressed == a && Time.time < holds;
    public static bool Down(Act a) => Keyboard.current != null && Keyboard.current[Of(a)].wasPressedThisFrame || pressed == a && Time.frameCount - pressedAt == 1;
    public static void Set(Act a, Key k) { var all = Save.Now.settings.keys; int had = System.Array.IndexOf(all, (int)k); if (had >= 0) all[had] = all[(int)a]; all[(int)a] = (int)k; }
}

public static class Save
{
    [System.Serializable] public class Data { public int version = 5, round = 1, step, held = -1; public List<int> known = new(); public List<SwordData> swords = new(); public Settings settings = new(); }
    static Data now; public static Data Now => now ??= Load(); public static string File_ = null; static string Where => File_ ?? Path.Combine(Application.persistentDataPath, "misforged.json");
    public static bool On = !Application.isBatchMode;

    public static void Forget() => now = null;
    static Data Load()
    {
        if (!On || !File.Exists(Where)) return new Data();
        try { var d = JsonUtility.FromJson<Data>(File.ReadAllText(Where)) ?? new Data(); d.settings ??= new(); if (d.settings.keys == null || d.settings.keys.Length != Binds.Default.Length) d.settings.keys = (int[])Binds.Default.Clone(); d.round = Mathf.Max(1, d.round); if (d.version < 2) { d.version = 2; d.step = d.step > 11 ? 99 : 0; } if (d.version < 3) { d.version = 3; if (d.step < 99) d.step = d.step < 12 ? 0 : d.step - 6; } if (d.version < 4) { d.version = 4; d.step = 0; } if (d.version < 5) { d.version = 5; d.settings.leans = false; d.settings.jogs = true; d.settings.bounce = 1.5f; } d.swords.RemoveAll(s => s == null || s.metal == null || s.metal.Length != SwordData.U * SwordData.V || s.mix == null || s.mix.Length != 4); return d; }
        catch (System.Exception x) { Debug.LogWarning("MISFORGED save could not be read, kept as .bad: " + x.Message); try { File.Copy(Where, Where + ".bad", true); } catch (IOException) { } return new Data(); }
    }
    public static void Write()
    {
        if (!On) return; try { string next = Where + ".new"; File.WriteAllText(next, JsonUtility.ToJson(Now)); if (File.Exists(Where)) File.Replace(next, Where, null); else File.Move(next, Where); } catch (IOException x) { Debug.LogWarning("MISFORGED could not save: " + x.Message); }
    }
}
