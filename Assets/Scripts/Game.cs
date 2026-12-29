using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Game : MonoBehaviour
{
    public Mesh sword, walls; public Material swordMat, gauntletMat, skin, hot, streak, propsRaw, bladeMat, slabMat, spellMat, timberMat, moonMat, ghostMat, pageMat, riftMat, tearMat, edgeMat, haloMat, woundMat, vialMat, auraMat, surgeMat, voidMat, clearMat, essenceMat, graceMat, shadeMat, smeltMat, lettersMat, gaugeMat; public TMPro.TMP_FontAsset fontBig, fontSmall; public GameObject gauntlet; public GameObject[] foes; public Mesh[] props;
    public const string Version = "0.2.6";
    public static Game Now { get; private set; } public Player player; public Rounds rounds; public Forge forge; public Cuttable dummy; public Magic magic; public Tutor tutor; public Menu menu; public Smithy smithy; public Guide guide; public Board board; public Dragon Boss { get; private set; } public bool Dragon => Boss; public World world { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin() { if (FindFirstObjectByType<World>()) Instantiate(Resources.Load<Game>("Game")).name = "Game"; }

    public GameObject Foe(string who) => foes.First(f => f.name == who);
    public Mesh Prop(string name) => props.First(p => p.name == name);
    public Material Look(string prop) => prop.StartsWith("Ore") || prop.StartsWith("Ingot") || prop.StartsWith("Wood") || prop.StartsWith("Crystal") ? propsRaw : swordMat;

    void Awake()
    {
        Now = this; Hittable.All.Clear(); Item.All.Clear(); Time.fixedDeltaTime = 1 / 90f; Time.timeScale = 1; world = FindFirstObjectByType<World>();
        var floor = new GameObject("Floor").AddComponent<BoxCollider>(); floor.transform.SetParent(transform); floor.size = new(60, 1, 60); floor.center = new(0, -.5f, 0);
        var solid = new GameObject("Walls") { layer = Sword.Stops }.AddComponent<MeshCollider>(); solid.transform.SetParent(transform); solid.sharedMesh = walls;
        var p = player = FindFirstObjectByType<PlayerBody>().gameObject.AddComponent<Player>(); p.sword = Sword.Make(sword, swordMat); p.right = new Hand(false, Gauntlet.Make(gauntlet, gauntletMat, skin, false)); p.left = new Hand(true, Gauntlet.Make(gauntlet, gauntletMat, skin, true)); Effects.Make(transform, streak, p.sword, p);
        var scene = FindObjectsByType<MeshFilter>(FindObjectsSortMode.None); GameObject Find(string n) => scene.First(m => m.name == n).gameObject; dummy = Dummy(Find("TrainingDummy"), hot);
        rounds = Rounds.Make(this, p); rounds.transform.SetParent(transform); if (GameObject.Find("Bell") is { } bell) Destroy(bell); rounds.Dropped += (what, at) => Drop(what, at);
        forge = p.forge = Forge.Make(this, p, new[] { "ForgingSlab", "ForgingBox", "MoltenPool", "SwordRack" }.ToDictionary(n => n, Find)); forge.transform.SetParent(transform); magic = p.magic = Magic.Make(p, rounds); magic.transform.SetParent(transform); rounds.Won += n => forge.Gather(n); world.Woken(rounds.round - 1); rounds.Lost += forge.Shatter; p.sword.Broke += () => { Effects.Now?.Burst(p.sword.transform.TransformPoint(p.sword.tip * .5f), new(2.6f, 2.2f, 1.6f), 60, 3, .008f, .4f); Hint.Say("Your sword broke. Its metal is back at the forge."); forge.Shatter(); };
        p.sword.Snapped += at => { Sounds.Now?.Play("break", at); Hint.Say("Your blade snapped! Fight on with the stump, or reforge it.", 4, Style.Crit); forge.Kept(); };
        rounds.Swung += e => { var to = Vector3.ProjectOnPlane(e.transform.position - p.Head, Vector3.up); if (Save.Now.settings.subtitles && Vector3.Angle(to, Vector3.ProjectOnPlane(p.Aiming, Vector3.up)) > 80) Hint.Say("Behind you!", 1.2f, Style.Crit); };
        rounds.Began += n => Hint.Say(n == Rounds.Last ? "The Dragon" : n > Rounds.Last ? "Endless" : "Round " + Words.Count(n), 2.6f, Style.Banner); rounds.Lost += () => magic.Cancel(); rounds.Lost += () => Hint.Say("You fell", 2.8f, Style.Banner); rounds.Won += n => { world.Woken(n, true); Hint.Say(n == Rounds.Last ? "Dragonslayer" : "Round won", 3, Style.Banner); if (n < World.Wakes.Length) Hint.Say(World.Wakes[n] + ".", 4); };
        Sounds.Make(this); Shadows.Make(transform, shadeMat, this); Comfort.Make(this); guide = Guide.Make(this); tutor = Tutor.Make(this); menu = Menu.Make(this); smithy = Smithy.Make(this); board = Board.Make(this); Finder.Make(this); fists = Fists.Make(this); grapple = Grapple.Make(this); cleave = Cleave.Make(this); flow = Combo.Make(this); Bar.Make(this); vitals = Vitals.Make(this); gauges = Gauges.Make(this); ward = Ward.Make(this); crescent = Crescent.Make(this); p.rune = Rune.Make(p);
    }
    [System.NonSerialized] public Vitals vitals; [System.NonSerialized] public Ward ward; [System.NonSerialized] public Crescent crescent; [System.NonSerialized] public Gauges gauges; [System.NonSerialized] public Fists fists; [System.NonSerialized] public Grapple grapple; [System.NonSerialized] public Cleave cleave; [System.NonSerialized] public Combo flow;
    void Start()
    {
        player.Ready_(); var s = Save.Now; rounds.round = s.round; world.Woken(s.round - 1); foreach (int k in s.known) magic.known.Add(k); foreach (var d in s.swords) if (d.Build()) forge.rack.Add(d); if (s.held >= 0 && s.held < s.swords.Count && forge.rack.Contains(s.swords[s.held])) player.Wield(s.swords[s.held]); forge.Hang(); Apply();
        rounds.Won += _ => Keep(); forge.Changed += Keep; magic.Found += _ => Keep(); if (Save.On && tutor.Fresh) tutor.Begin(); else if (!player.Hands && (!Application.isMobilePlatform || Pad.Emulator) && UnityEngine.InputSystem.InputSystem.GetDevice<UnityEngine.InputSystem.XR.XRHMD>() == null) Hint.Say($"W A S D walk, hold the left button and drag to slash, {Binds.Name(Act.Stab)} stab, {Binds.Name(Act.Grab)} grab\n1 2 3 4 make magic, {Binds.Name(Act.Throw)} throw it, {Binds.Name(Act.Wave)} wave, {Binds.Name(Act.Smear)} onto the sword, M menu", 9);
    }
    void Keep() { var s = Save.Now; s.round = rounds.round; s.known = magic.known.ToList(); s.swords = forge.rack.ToList(); s.held = forge.rack.IndexOf(player.sword.Data); Save.Write(); }
    void OnApplicationPause(bool away) { if (away && magic) Keep(); }
    void OnApplicationQuit() { if (magic) Keep(); }
    public void Apply() { var s = Save.Now.settings; if (player.lefty != s.lefty) { player.left.armed = player.right.armed = false; player.lefty = s.lefty; } player.jogs = s.jogs || s.leans; player.leans = s.leans; player.bounce = s.bounce; player.higher = s.height; if (Effects.Now) { Effects.Now.flashes = s.flashes; } Sounds.Now?.Louder(); }
    public void Jump(int n)
    {
        tutor.Skip(); rounds.Jump(n); smithy.Return(true); world.Woken(n - 1); if (player.sword.Data == null) Plain(); var at = new Vector3(5, .6f, 3.5f); foreach (var i in Item.All.Where(i => i.by == null && !i.on).ToArray()) if (i.tool) i.Home(); else { i.gameObject.SetActive(false); Destroy(i.gameObject); } forge.Stock(); if (n > 1) for (int k = 0; k < 3; k++) Drop(Rounds.Metal(n - 1), at + Vector3.up * k * .15f); if (n > 2) Drop(n > 7 ? "Moonwood" : n > 5 ? "Yew" : "Oak", at + Vector3.up * .6f); if (n > 3) Drop(Rounds.Crystal(n - 1), at + Vector3.up * .8f); Keep();
    }
    void OnDestroy() { if (Now == this) Now = null; }

    public Item Drop(string what, Vector3 at)
    {
        string mesh = what switch { "Pine" or "Oak" or "Yew" or "Moonwood" => "Wood" + what, "Cloudy" or "Clear" or "Bright" => "Crystal" + what, _ => "Ore" + what }; bool still = !forge, log = mesh.StartsWith("Wood"); if (still) at.y = .1f; var g = new GameObject(what); g.transform.SetPositionAndRotation(at, log ? Quaternion.Euler(0, Random.Range(0, 360), 90) : Random.rotationUniform); g.AddComponent<MeshFilter>().sharedMesh = Prop(mesh); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Look(mesh); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var i = g.AddComponent<Item>(); i.kind = what; i.home = at; i.Loosen(still ? Vector3.zero : Vector3.up * 1.5f + Random.insideUnitSphere * .6f, still ? Vector3.zero : Random.insideUnitSphere * 4); return i;
    }

    public void Plain() { var d = SwordData.Plain(0); d.name = "Old sword"; player.sword.Wear(d, this); }
    public void SendDragon() { Boss = global::Dragon.Make(Foe("Dragon"), hot, player, rounds, new(0, 0, Tuning.DragonHome)); var d = Boss; d.Fell += () => Drop("Bright", d.Heart); Sounds.Now?.Beast(d); }
    public void EndDragon() { if (Boss) Destroy(Boss.gameObject); Boss = null; }

    public static Cuttable Dummy(GameObject g, Material hot)
    {
        g.SetActive(false); var c = g.AddComponent<Cuttable>(); c.hot = hot; c.limbs = new[] {
            new Cuttable.Limb { name = "Right arm", a = new(.22f, 1.36f, 0), b = new(.5f, 1.36f, 0), r = .075f }, new Cuttable.Limb { name = "Left arm", a = new(-.22f, 1.36f, 0), b = new(-.5f, 1.36f, 0), r = .075f }, new Cuttable.Limb { name = "Head", a = new(0, 1.50f, 0), b = new(0, 1.72f, 0), r = .12f },
            new Cuttable.Limb { name = "Body", a = new(0, .72f, 0), b = new(0, 1.30f, 0), r = .40f, tough = true } };
        var body = new GameObject("Body") { layer = Sword.Stops }.AddComponent<CapsuleCollider>(); body.transform.SetParent(g.transform, false); body.center = new(0, 1, 0); body.height = .85f; body.radius = .09f;
        var post = g.AddComponent<CapsuleCollider>(); post.center = new(0, .8f, 0); post.height = 1.3f; post.radius = .2f;
        g.SetActive(true); return c;
    }
}
