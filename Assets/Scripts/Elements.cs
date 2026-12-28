using UnityEngine;

public static class Elements
{
    public const int Fire = 1, Wind = 2, Water = 4, Stone = 8;
    public class Row { public string name; public Vector4 kind; public Color core, edge; public float hurt, slow, hold, blind, freeze, burn, push; public int jumps; }
    static Row R(string n, Vector4 k, Color core, Color edge, float hurt, float push) => new() { name = n, kind = k, core = core, edge = edge, hurt = hurt, push = push };
    static Color C(float r, float g, float b) => new(r, g, b, 1);
    public static readonly Row[] All = Fill();
    static Row[] Fill()
    {
        var a = new Row[16]; a[0] = R("Nothing", Vector4.zero, Color.black, Color.black, 0, 0);
        a[1] = R("Fire", new(1, 0, 0, 0), C(1, .82f, .42f), C(1, .42f, .08f), .9f, 1); a[1].burn = 2.5f;
        a[2] = R("Wind", new(0, 1, 0, 0), C(.75f, 1, .92f), C(.25f, .55f, .52f), .5f, 5);
        a[4] = R("Water", new(0, 1, 0, 0), C(.45f, .8f, 1), C(.04f, .22f, .55f), .7f, 3.5f); a[4].slow = 2;
        a[8] = R("Stone", new(0, 0, 1, 0), C(1, .52f, .14f), C(.60f, .54f, .48f), 1.3f, 3);
        a[3] = R("Lightning", new(0, 0, 0, 1), C(.85f, .95f, 1), C(.25f, .45f, 1), 1.2f, 1); a[3].jumps = 3;
        a[6] = R("Ice", new(0, .35f, .65f, 0), C(.75f, .95f, 1), C(.25f, .55f, .85f), .7f, 1); a[6].freeze = 3.5f;
        a[9] = R("Lava", new(.25f, 0, .75f, 0), C(1, .55f, .08f), C(.20f, .06f, .03f), 1.3f, 1.5f); a[9].burn = 4;
        a[5] = R("Steam", new(0, 1, 0, 0), C(.95f, .97f, 1), C(.48f, .52f, .58f), .4f, 2); a[5].blind = 5;
        a[10] = R("Sand", new(0, .8f, .2f, 0), C(1, .85f, .5f), C(.55f, .40f, .20f), .6f, 2); a[10].slow = 6;
        a[12] = R("Vines", new(0, .4f, .6f, 0), C(.55f, 1, .30f), C(.10f, .30f, .08f), .6f, 0); a[12].hold = 5;
        a[7] = R("Storm", new(0, .5f, 0, .5f), C(.8f, .9f, 1), C(.16f, .20f, .42f), 1.1f, 2); a[7].jumps = 4; a[7].slow = 2;
        a[13] = R("Obsidian", new(0, 0, 1, 0), C(.95f, .35f, .85f), C(.05f, .04f, .08f), 2.2f, 1.5f);
        a[11] = R("Meteor", new(.5f, 0, .5f, 0), C(1, .7f, .2f), C(.30f, .09f, .03f), 2.8f, 6); a[11].burn = 3;
        a[14] = R("Avalanche", new(0, .3f, .7f, 0), C(.95f, .98f, 1), C(.55f, .65f, .78f), 1.6f, 9); a[14].freeze = 1.5f;
        a[15] = R("Star", new(.5f, 0, 0, .5f), C(1, .97f, .85f), C(1, .75f, .35f), 4.5f, 7); a[15].burn = 3; a[15].jumps = 2; return a;
    }
    public static readonly string[] Ails = { "", "Burning", "Unbalanced", "Shocked", "Soaked", "Blinded", "Frozen", "Storm-struck", "Weighed down", "Burning", "Sandblind", "Burning", "Rooted", "Bleeding", "Frozen", "Starstruck" };
    public static readonly int[] Singles = { Fire, Wind, Water, Stone }; public static readonly float[][] Hands = { new[] { .5f, .5f, .5f, .5f, .5f }, new[] { .6f, .05f, .9f, .9f, .9f }, new[] { .6f, .1f, .1f, .9f, .9f }, null, new[] { .7f, .05f, .05f, .08f, .9f }, null, null, null, new[] { .95f, .04f, .04f, .05f, .06f } }; public static readonly float[] Fist = { .8f, .95f, .95f, .95f, .95f };
    public static int Sign(float[] c, bool tucked)
    {
        float up = 0, shut = 1; int n = 0; for (int i = 1; i < 5; i++) if (c[i] < .33f) { if (n != i - 1) return 0; n = i; up = Mathf.Max(up, c[i]); } else shut = Mathf.Min(shut, c[i]);
        if (n == 0 || n < 4 && (shut < .44f || shut - up < .22f) || n == 4 && !tucked) return 0; return Singles[n - 1];
    }
}
