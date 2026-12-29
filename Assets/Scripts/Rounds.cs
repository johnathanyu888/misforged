using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Rounds : MonoBehaviour
{
    public const int Last = 8, AtOnce = 4; public int Attackers => round <= 2 ? 1 : round <= 6 ? 2 : 3; float Pace => Mathf.Lerp(2.6f, 1.2f, (round - 1) / 7f); public const float Full = 6;
    public int round = 1; public bool Fighting { get; private set; } public float health = Full; public readonly List<Enemy> Alive = new();
    public event System.Action<int> Began, Won; public event System.Action Lost, Rose; public event System.Action<string, Vector3> Dropped; public event System.Action<Enemy> Came, Swung; public event System.Action<float> Wounded; public event System.Action<Enemy, int> Cast;

    Game game; Player player; readonly Queue<(string who, float grown)> coming = new(); readonly HashSet<Enemy> turns = new(); float next, hurtAt = -99, over; int arrived, champion = -1; static readonly int[] Marks = { 9, 1, 8, 6, 3, 4, 9, 7, 13 };

    static readonly string[] Lists = { "",
        "Skeleton Skeleton Skeleton Skeleton",
        "Goblin Skeleton Goblin Skeleton Goblin Knight",
        "Skeleton Goblin Wizard Goblin Skeleton Skeleton",
        "HauntedArmor Goblin Skeleton HauntedArmor Wizard Knight Skeleton",
        "Bandit HauntedArmor Bandit Knight Goblin Wizard Bandit Knight",
        "Bandit Knight Wizard HauntedArmor Bandit Wizard Knight Skeleton",
        "Knight Wizard Goblin Knight Wizard Knight Goblin Wizard Knight",
        "Dragon" };
    public static readonly Vector3[][] Ways = { new Vector3[] { new(3, 0, 24), new(1, 0, 13), new(.5f, 0, 6.5f) }, new Vector3[] { new(0, -.4f, -21), new(0, -.2f, -12.5f), new(0, 0, -7) } };

    public static Rounds Make(Game game, Player player) { var r = new GameObject("Rounds").AddComponent<Rounds>(); r.game = game; r.player = player; return r; }

    public static string Metal(int round) => round < 4 ? "Iron" : round < 7 ? "Steel" : "Skysteel";
    public static string Crystal(int round) => round < 6 ? "Cloudy" : "Clear";

    public void Begin()
    {
        if (Fighting) return; Fighting = true; health = Full; arrived = 0; coming.Clear(); turns.Clear();
        if (round <= Last) { foreach (var w in Lists[round].Split(' ')) coming.Enqueue((w, 1)); champion = round is > 1 and < Last ? coming.Count - 1 : -1; }
        else { var all = new[] { "Skeleton", "Goblin", "Bandit", "HauntedArmor", "Knight", "Wizard" }; int n = Mathf.Min(6 + round - Last, 16); for (int i = 0; i < n; i++) coming.Enqueue((all[Random.Range(0, all.Length)], Random.Range(.94f, 1 + Mathf.Min(.15f, (round - Last) * .02f)))); if (round % 5 == 0) coming.Enqueue(("Dragon", 1)); champion = n - 1; }
        total = coming.Count; next = 1.2f; Began?.Invoke(round);
    }

    void Update()
    {
        Alive.RemoveAll(e => !e || !e.Alive); if (over > 0 && (over -= Time.deltaTime) <= 0) { Reset(); Rose?.Invoke(); }
        if (health > 0 && Time.time > hurtAt + (Fighting ? 5 : 2)) health = Mathf.Min(Full, health + Time.deltaTime * (Fighting ? .12f : 1)); if (!Fighting) return;
        next -= Time.deltaTime; int room = arrived == 0 ? 1 : round == 1 ? 2 : round <= 3 ? 3 : AtOnce;
        if (coming.Count > 0 && next <= 0 && Alive.Count < room) { var (who, grown) = coming.Dequeue(); int mine = arrived; var came = Send(who, mine == champion ? grown * 1.12f : grown, arrived++ % 2); if (came && mine == champion) came.Crown(Marks[round % Marks.Length]); next = Pace; }
        if (coming.Count == 0 && Alive.Count == 0 && !game.Dragon) { Fighting = false; int done = round++; Won?.Invoke(done); }
    }

    public Enemy Send(string who, float grown, int way)
    {
        if (who == "Dragon") { game.SendDragon(); return null; } var p = Ways[way].Select(v => v + new Vector3(Random.Range(-.6f, .6f), 0, 0)).ToArray();
        var e = Enemy.Make(game.Foe(who), who, game.hot, player, this, p, grown); e.Fell += Fell; Alive.Add(e); Came?.Invoke(e); return e;
    }
    public Enemy Send(string who, float grown, Vector3[] path) { var e = Enemy.Make(game.Foe(who), who, game.hot, player, this, path, grown); e.Fell += Fell; Alive.Add(e); Came?.Invoke(e); return e; }
    int total; public int Left => coming.Count + Alive.Count; public float Unbeaten => total > 0 ? Mathf.Clamp01(Left / (float)total) : 1;
    public Vector3 HurtFrom { get; private set; }
    public string gift;
    void Fell(Enemy e)
    {
        foreach (var o in Alive) if (o && o != e && o.Alive) o.SawFall();
        string what = gift ?? e.kind.drop switch { "Metal" => Metal(round), "Crystal" => Crystal(round), "Oak" when round >= 7 => "Moonwood", var d => d }; gift = null; Dropped?.Invoke(what, e.Spot + Vector3.up * .8f);
    }

    public bool Turn(Enemy e) { turns.RemoveWhere(t => !t || !t.Alive); if (turns.Contains(e)) return true; if (turns.Count >= Attackers) return false; turns.Add(e); return true; }
    public float Post(Enemy e, float flank)
    {
        int i = Alive.IndexOf(e), side = i % 2 == 0 ? 1 : -1; if (Alive.Count < 2) return 0; return Mathf.Clamp(side * (((i + 1) / 2) * 36 + flank * .6f), -100, 100);
    }
    public void Done(Enemy e) => turns.Remove(e);
    public void Swing(Enemy e) => Swung?.Invoke(e);
    public void Bolt(Enemy e, int side) => Cast?.Invoke(e, side);

    public void Hurt(float much, Vector3 at, Vector3 way)
    { if (Pad.Emulator) much *= .5f;
        if (health <= 0 || Time.time < hurtAt + .4f) return; if (Game.Now && Game.Now.ward && Game.Now.ward.Blocks(at, way)) { hurtAt = Time.time; return; } hurtAt = Time.time; HurtFrom = -way; if (!Fighting) much = Mathf.Min(much, Mathf.Max(0, health - Full * .5f)); health -= much; Wounded?.Invoke(much); Effects.Now?.Burst(at, new(2.2f, .35f, .2f), 10, 1.2f, .006f, 0);
        if (health <= 0 && Fighting) { Fighting = false; coming.Clear(); over = 3.2f; Lost?.Invoke(); }
    }
    public void Jump(int n) { Fighting = false; coming.Clear(); over = 0; Reset(); foreach (var s in Spell.Flying.ToArray()) Destroy(s.gameObject); round = n; }
    void Reset() { foreach (var e in Alive.ToArray()) if (e) Destroy(e.gameObject); Alive.Clear(); turns.Clear(); game.EndDragon(); health = Full; }
}
