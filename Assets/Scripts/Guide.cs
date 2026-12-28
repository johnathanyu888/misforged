using UnityEngine;

public enum Goal { None, Stone, New, Improve, Crystal }

public class Guide : MonoBehaviour
{
    public struct Cue { public string line, mouse, show; public Vector3 at; public Item item; }
    Game game; Player player; Forge forge; Transform gem, ring; Item lit; float seen; Vector3 at; public Vector3 Spot => at; public bool Shown => gem.gameObject.activeSelf; public const float Enough = 2.5f; const int Blows = 8;

    public static Guide Make(Game g)
    {
        var s = new GameObject("Guide").AddComponent<Guide>(); s.transform.SetParent(g.transform); s.game = g; s.player = g.player; s.forge = g.forge;
        Transform Part(string name, Mesh m) { var o = new GameObject(name); o.transform.SetParent(s.transform); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = g.hot; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.SetActive(false); return o.transform; }
        s.gem = Part("Next", Gem()); s.ring = Part("Next ring", Hoop()); return s;
    }
    static Mesh Gem()
    {
        var p = new Vector3[] { new(0, -.055f, 0), new(.016f, .012f, .016f), new(-.016f, .012f, .016f), new(-.016f, .012f, -.016f), new(.016f, .012f, -.016f), new(0, .032f, 0) }; var c = new Color[6]; for (int i = 0; i < 6; i++) c[i] = Color.Lerp(new(1, .42f, .08f), new(1, .86f, .45f), i == 0 ? 1 : i == 5 ? 0 : .4f); var m = new Mesh { name = "Gem", vertices = p, colors = c, triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1, 5, 2, 1, 5, 3, 2, 5, 4, 3, 5, 1, 4 } }; m.RecalculateNormals(); return m;
    }
    static Mesh Hoop()
    {
        const int n = 32; var p = new Vector3[n * 2]; var c = new Color[n * 2]; var t = new int[n * 12]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); p[i * 2] = d * .94f; p[i * 2 + 1] = d; c[i * 2] = c[i * 2 + 1] = new(1, .6f, .2f); int x = i * 2, y = (i + 1) % n * 2; new[] { x, x + 1, y, y, x + 1, y + 1, x, y, x + 1, y, y + 1, x + 1 }.CopyTo(t, i * 12); } var m = new Mesh { name = "Hoop", vertices = p, colors = c, triangles = t }; m.RecalculateNormals(); return m;
    }

    public void Mark(Cue? cue)
    {
        var i = cue?.item; if (i != lit) { if (lit) { lit.guided = false; lit.Light(null); } lit = i; if (lit) { lit.guided = true; lit.Light(null); } }
        bool on = cue != null && cue.Value.show is not ("slash" or "jog" or "join" or "" or null); if (gem.gameObject.activeSelf != on) { gem.gameObject.SetActive(on); ring.gameObject.SetActive(on); seen = 0; } if (!on) return;
        var to = cue.Value.at; if (seen == 0 || (to - at).magnitude > .5f) { at = to; seen = 0; } at = Vector3.Lerp(at, to, 1 - Mathf.Exp(-Time.deltaTime * 14)); seen += Time.deltaTime; float far = Vector3.Distance(at, player.Head), big = Mathf.Clamp(far * .75f, .8f, 3), pop = Mathf.SmoothStep(0, 1, seen * 4), t = Time.time;
        gem.SetPositionAndRotation(at + Vector3.up * ((.15f + .02f * Mathf.Sin(t * 3.4f)) * Mathf.Sqrt(big)), Quaternion.Euler(0, t * 90, 0)); gem.localScale = Vector3.one * (big * pop); float beat = Mathf.Repeat(t * .8f, 1); ring.position = at + Vector3.up * .012f; ring.localScale = Vector3.one * ((.07f + .06f * beat) * big * pop); ring.gameObject.SetActive(beat < .8f);
        if (Vector3.Angle(player.Aiming, at - player.Head) is var off && off > 28 && Random.value < Time.deltaTime * 24) { var from = player.Head + player.Aiming * .75f; Effects.Now?.Spark(from + Random.insideUnitSphere * .02f, Vector3.ProjectOnPlane(at - from, player.Aiming).normalized * 1.1f, new(2.4f, 1.4f, .5f), .45f, .006f); }
    }

    static bool Metal_(Item i) => System.Array.IndexOf(Stuff.MetalNames, i.kind) >= 0; static bool Wood_(Item i) => System.Array.IndexOf(Stuff.WoodNames, i.kind) >= 0; static bool Crystal_(Item i) => System.Array.IndexOf(Stuff.CrystalNames, i.kind) >= 0;
    Item Held(System.Func<Item, bool> f) => player.Off.held && f(player.Off.held) ? player.Off.held : player.Arm.held && f(player.Arm.held) ? player.Arm.held : null;
    Item Best(System.Func<Item, bool> f, string[] ranks) { Item best = null; float score = -1e9f; foreach (var i in Item.All) { if (i.by != null || i.on || !f(i)) continue; float s = (i.rich > 1 ? 50 : 0) + (ranks != null ? System.Array.IndexOf(ranks, i.kind) * 10 : 0) - (i.transform.position - player.Head).magnitude; if (s > score) { score = s; best = i; } } return best; }
    Vector3 Bench(float x, float z, float y = .05f) => forge.top.TransformPoint(x, y, z); Vector3 Ahead => player.Head + Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized * .5f + Vector3.down * .25f;
    static readonly Vector3 Pile = new(5, .1f, 3.6f), Barrel = new(8.4f, 1.0f, 2.9f), Fire = new(9.35f, 1.15f, 0);
    Cue Say(string line, string mouse, string show, Vector3 at, Item item = null) => new() { line = line, mouse = mouse, show = show, at = at, item = item };
    Cue On(string line, string mouse, Item i, string show = "grab") => Say(line, mouse, show, i.transform.position, i);

    public bool CanImprove => player.sword.Data is { stone: false } d && d.name != "Old sword"; public bool Crystals => Best(Crystal_, null) || Held(Crystal_);

    public Cue Next(Goal goal)
    {
        string grab = Binds.Name(Act.Grab); var f = forge; if (goal is Goal.Improve or Goal.Crystal && !f.blank && !CanImprove && !(f.metal.Any && f.metal.data.rings is { Length: > 0 })) goal = Goal.New;
        if (f.blank && f.heat <= 0 && f.made.rings is not { Length: > 0 }) return Bond(goal, grab); if (f.blank) return Hot(goal, grab); if (f.metal.Any) return f.metal.data.stone ? Knap(grab) : Shape(goal, grab);
        if (goal == Goal.Stone)
        {
            if (Held(i => i.kind == "Stone") is { } mine) return Say("Lay the stone on the table", $"Point at the table with the stone", "drop", Bench(0, 0)); var stone = Best(i => i.kind == "Stone", null); if (!stone) stone = game.forge.Flint(Tutor.Flat_);
            return On("Stretch your open hand out at the flat stone and hold still. When it floats to you, close your hand. Or just pick it up", $"Point at the flat stone and press {grab}", stone);
        }
        if (goal is Goal.Improve or Goal.Crystal && f.Lumps <= 0)
        {
            if (!player.Armed) return Say("Draw your sword: reach to your hip and close your hand", $"Press {Binds.Name(Act.Sheathe)} to draw your sword", "", Ahead); return Say("Hold your sword in the fire until it glows", "Walk to the fire and hold your sword in it", "drop", Fire);
        }
        if (Held(Metal_)) return Say(f.Lumps > 0 ? "Drop this in too" : "Drop it in the box", $"Point at the box and press {grab}", "drop", f.box.transform.position + Vector3.up * .15f); bool pouring = f.box.by != null; var ore = Best(Metal_, Stuff.MetalNames);
        if (f.Lumps < Enough && ore && !pouring) return On(f.Lumps > 0 ? $"Add more metal. {Mathf.RoundToInt(f.Lumps)} of 3 pieces" : ore.rich > 1 ? $"Take the {ore.kind.ToLower()} ore to the forge" : $"Pick up the {ore.kind.ToLower()} ore", $"Point at the {ore.kind.ToLower()} ore and press {grab}", ore);
        if (f.Lumps > 0) return pouring ? Say("Tip it over the table. Move along to make the blade longer", "Look at the table and hold the left button to pour", "tip", Bench(0, 0, .25f)) : player.Armed ? Free() : On("Take the box in both hands", $"Press {grab} on the box", f.box);
        return Say("Ore lies on the floor by the table", "Ore lies on the floor by the table", "grab", Pile);
    }
    Cue Free() => Say("Open your sword hand to put your sword away", $"Press {Binds.Name(Act.Sheathe)} to put your sword away", "", Ahead);
    Cue Knap(string grab)
    {
        bool done = forge.metal.data.Keen >= .7f || forge.metal.data.thisHeat >= 14; if (!done) return player.Armed ? Free() : forge.hammer.by == null ? On("Take the hammer", $"Press {grab} on the hammer", forge.hammer) : Say("Strike along both edges. The chips leave it sharp", "Click along both edges to chip them sharp", "strike", Bench(0, 0));
        return forge.hammer.by != null ? Say("That's sharp. Open your hand to put the hammer down", $"That's sharp. Press {grab} to put the hammer down", "", Ahead) : Say("Pick up your stone blade", $"Press {grab} on the stone blade", "grab", forge.top.TransformPoint(forge.metal.End(-1)));
    }
    Cue Shape(Goal goal, string grab)
    {
        var m = forge.metal; bool rings = m.data.rings is { Length: > 0 }; if (forge.Lumps > .05f && forge.box.by != null) return Say("Keep pouring until the box is empty", "Hold the left button until the box is empty", "tip", Bench(0, 0, .25f)); if (forge.box.by != null) return Say("Put the box down", $"Press {grab} to put the box down", "", Ahead);
        if (goal == Goal.Crystal && !rings || goal == Goal.Crystal && m.data.crystal < 0) { if (Held(Crystal_)) return Say("Push the crystal into the glowing metal", $"Point at the metal with the crystal", "drop", Bench(0, 0)); if (Best(Crystal_, null) is { } c) return On("Take the crystal", $"Press {grab} on the crystal", c); }
        if (m.data.thisHeat >= (rings ? 5 : Blows)) return forge.hammer.by != null ? Say("Good shape. Put the hammer down", $"Good shape. Press {grab} to put the hammer down", "", Ahead) : rings ? Say("Pick it up by the handle", $"Press {grab} on the handle", "grab", forge.top.TransformPoint(m.End(-1))) : forge.tongs.by == null ? On("It's hot. Take the tongs", $"It's hot. Press {grab} on the tongs", forge.tongs) : Say("Loosen your grip to open the tongs. Put them around the metal, then squeeze", "Hold the tongs on the blade to lift it", "grab", Bench(-.3f, 0));
        if (m.heat < .58f && m.data.thisHeat > 2) return Say(rings ? "It's stiff. Pick it up and hold it in the fire" : "It's stiff. Lift it with the tongs and hold it in the fire", "It's stiff. Lift it with the tongs and hold it in the fire", "drop", Fire); if (player.Armed) return Free();
        if (!rings && forge.tongs.by == null && player.Hands) return On("Hold the metal still with the tongs", "", forge.tongs); if (forge.hammer.by == null) return On(rings ? "Take the hammer" : "Take the hammer in your other hand", $"Press {grab} on the hammer", forge.hammer);
        return Say("Hammer the middle to stretch it, and the edges to narrow it", "Click on the metal to hammer it. Hold the right button to hold it still", "strike", Bench(0, 0, .1f));
    }
    Cue Hot(Goal goal, string grab)
    {
        var d = forge.made; bool rings = d.rings is { Length: > 0 }; if (goal == Goal.Crystal && d.crystal < 0) { if (Held(Crystal_)) return On("Push the crystal into the glowing blade", "Point at the glowing blade with the crystal", forge.blank, "drop"); if (Best(Crystal_, null) is { } c) return On("Take the crystal in your free hand", $"Press {grab} on the crystal", c); }
        if (goal == Goal.Improve && rings && d.thisHeat < 5) return Say("Lay it on the table to hammer it", "Point at the table and let it go", "drop", Bench(0, 0)); bool carried = forge.blank.by != null || forge.blank.on && forge.blank.on.by != null;
        return carried ? Say("Push the whole blade under the water", "Point at the barrel and hold there until the blade is cold", "dip", Barrel) : On(rings ? "Pick it up" : "Lift it with the tongs", $"Press {grab} on it", forge.blank);
    }
    Cue Bond(Goal goal, string grab)
    {
        var f = forge; if (goal == Goal.Stone && !f.handle && !f.Clamped) f.Spare(); if (player.Armed) return Free();
        if (f.handle && !f.Guarded)
        {
            if (f.blank.by != null) return Say("Put the blade down for now. The handle needs a crossguard first", $"Press {grab} to put the blade down. The handle needs a crossguard first", "", Ahead); if (f.handle.by == null) return On("Pick up the handle", $"Press {grab} on the handle", f.handle);
            return Held(i => i.kind.StartsWith("Guard")) ? Say("Hold the crossguard against the handle until the bar is full", "They are joining. Wait until the bar is full", "join", Ahead) : On("Pick one of the three crossguards on the table with your other hand", $"Press {grab} on one of the three crossguards", f.guards[0]);
        }
        if (f.handle) { if (f.blank.by == null) return On("Pick up the blade", $"Press {grab} on the blade", f.blank); if (f.handle.by == null) return On("Take the handle in your other hand", $"Press {grab} on the handle", f.handle); return Say("Hold the blade and the handle together until the bar is full", "They are joining. Wait until the bar is full", "join", Ahead); }
        if (f.Clamped) return f.Shaped >= 8 ? Say("That fits your hand. Pick up the handle", $"Press {grab} on the handle to take it", "grab", Bench(.1f, 0)) : f.knife.by != null ? Say("Slide the knife along the wood to slim it", "Click along the wood to carve it", "carve", Bench(0, 0, .08f)) : f.hammer.by != null ? Say("Strike the wood to shape it", "Click on the wood to shape it", "strike", Bench(0, 0, .08f)) : On("Take the knife to carve the handle, or pick the wood up as it is", $"Press {grab} on the knife, or on the wood to take it", f.knife); if (Held(Wood_)) return Say("Lay the wood on the table", "Point at the table with the wood", "drop", Bench(.1f, 0));
        var wood = Best(Wood_, Stuff.WoodNames); return wood ? On($"Take {wood.kind.ToLower()} for the handle. It lies on the floor by the table", $"Press {grab} on the {wood.kind.ToLower()}", wood) : Say("Find some wood for the handle", "Find some wood for the handle", "", Ahead);
    }
}
