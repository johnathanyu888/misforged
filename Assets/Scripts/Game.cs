using System.Linq;
using UnityEngine;

/// Starts the game on top of whatever world scene is open. It is made from Resources/Game (built by GameBuilder), never placed by hand, because Build World remakes the scene from nothing.
public class Game : MonoBehaviour
{
    public Mesh sword; public Material swordMat, gauntletMat, hot; public GameObject gauntlet;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin() { if (FindFirstObjectByType<World>()) Instantiate(Resources.Load<Game>("Game")).name = "Game"; }

    void Awake()
    {
        Time.fixedDeltaTime = 1 / 90f;                                                // fast swords need fine steps
        var floor = new GameObject("Floor").AddComponent<BoxCollider>(); floor.transform.SetParent(transform); floor.size = new(60, 1, 60); floor.center = new(0, -.5f, 0);
        var p = FindFirstObjectByType<PlayerBody>().gameObject.AddComponent<Player>(); p.sword = Sword.Make(sword, swordMat); p.right = Gauntlet.Make(gauntlet, gauntletMat, false); p.left = Gauntlet.Make(gauntlet, gauntletMat, true);
        Dummy(FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).First(m => m.name == "TrainingDummy").gameObject, hot);
    }

    public static Cuttable Dummy(GameObject g, Material hot)
    {
        g.SetActive(false); var c = g.AddComponent<Cuttable>(); c.hot = hot; c.limbs = new[] {
            new Cuttable.Limb { name = "Right arm", a = new(.22f, 1.36f, 0), b = new(.5f, 1.36f, 0), r = .075f }, new Cuttable.Limb { name = "Left arm", a = new(-.22f, 1.36f, 0), b = new(-.5f, 1.36f, 0), r = .075f }, new Cuttable.Limb { name = "Head", a = new(0, 1.50f, 0), b = new(0, 1.72f, 0), r = .12f } };
        g.SetActive(true); return c;
    }
}
