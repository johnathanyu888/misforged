using UnityEngine;

public class Combo : MonoBehaviour
{
    const float Keeps = 4; static readonly int[] Steps = { 4, 8, 14 }; static readonly string[] Names = { "", "Flowing", "Relentless", "Blademaster" }; Game game; float left, struck = -9; public int Count { get; private set; } public int Tier { get; private set; } public float Power => 1 + .15f * Tier;
    public static Combo Make(Game g)
    {
        var c = new GameObject("Combo").AddComponent<Combo>(); c.transform.SetParent(g.transform); c.game = g; g.player.sword.Struck += (hit, at, _) => { if (hit is Hit.Cut or Hit.Gash or Hit.Stab) c.Add(at); }; g.fists.Landed += (hit, at, _) => { if (hit != Hit.Clang) c.Add(at); }; g.rounds.Wounded += _ => c.Drop(); g.rounds.Began += _ => c.Drop(); return c;
    }
    void Add(Vector3 at)
    {
        if (!game.rounds.Fighting || Time.time < struck + .18f) return; struck = Time.time; Count++; left = Keeps; int t = 0; foreach (int s in Steps) if (Count >= s) t++; if (t <= Tier) return; Tier = t; Words.Pop(Names[t], at + Vector3.up * .25f, Style.Crit); Sounds.Now?.Play("combo", at, .8f, .9f + .12f * t); Effects.Now?.Burst(at, new(3, 1.6f, .4f), 24 + 14 * t, 2.4f, .006f, .3f);
    }
    void Drop() { Count = Tier = 0; }
    void Update()
    {
        if (Count > 0 && (left -= Time.deltaTime) < 0) Drop(); var s = game.player.sword; if (Tier == 0 || !s.Held || Effects.Now is not { } fx) return;
        for (float k = Time.deltaTime * (10 + 16 * Tier); k > Random.value; k--) fx.Spark(s.transform.TransformPoint(Vector3.Lerp(s.hilt, s.tip, Random.value)) + Random.insideUnitSphere * .012f, Vector3.up * Random.Range(.2f, .7f) + Random.insideUnitSphere * .2f, Color.Lerp(new Color(3, .9f, .15f), new Color(3.2f, 2.4f, 1.2f), Tier / 3f * Random.value), Random.Range(.25f, .6f), Random.Range(.002f, .004f));
    }
}
