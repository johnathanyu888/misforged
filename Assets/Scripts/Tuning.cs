public static class Tuning
{
    public static float CutHurt(string limb) => limb switch { "Head" => 1.9f, "Waist" => 1.35f, "Chest" => 1.1f, "Thigh" => .95f, "Shin" => .8f, _ => .7f };
    public const float RollMost = 60, RollRate = 600;
    public const float SlideKeep = .72f, Rebound = .12f;
    public const float LodgeCut = .060f, LodgeWood = .11f, LodgeFlesh = .105f, LodgeHard = .02f, LodgeSpeed = .10f, FoeStop = .08f, FoeGash = .12f, FoeCut = .16f, FoeStab = .20f, HitPush = .70f, HitRock = 2.1f, StabFrom = 1.8f, StabFull = 1.7f, LodgeStab = .17f;
    public const float GrazeFrom = .25f, GrazeEvery = .55f, GrazeHurt = .06f;
    public const float Topple = 2.1f, CutShove = .62f, CrashFrom = 2.6f, CrashHurt = 1.5f, GrabNear = .085f, GrabCalm = 1.5f, ShoveFrom = 1.5f, ShoveFells = 2.1f, HeaveMost = 7.5f, ForceGrip = .10f, BendCost = .07f, WardCost = .035f, WardHit = .05f, WardHeal = .45f, WardGust = 15, WaveCut = .55f;
    public const float ThrowLeast = 1.1f, ThrowFull = 6.2f, ThrowCurve = 1.6f, ThrowWeak = 1.2f, ThrowMost = 21, LooseMost = 4.2f, SwipeWindow = .12f;
    public const float PourTilt = 74, PourWrist = 34;
    public const float SmeltTime = .6f, HammerFull = 4.2f, HammerPack = .24f, BellGain = 2.1f, BellMost = .55f;
    public const float ArmorPlate = 6.5f, ArmorJoint = 1.2f, ArmorMagic = 2f;
    public const float ParryFrom = .68f, ArcFrom = .18f, SlashLife = .24f, SlashLong = .9f, BleedFor = 1.6f, WoundDrips = 3.5f, StainLife = 16;
    public const float DragonSize = 1.7f, DragonTempo = .90f, DragonHome = 8.2f;
    public const float AimSpine = .10f, AimChest = .18f, AimNeckLow = .22f, AimNeckHigh = .25f, AimHead = .25f, NeckBend = 20, NeckBendStrike = 34, HeadBend = 60, HeadTurn = 520, TurnFrom = 50, TurnUntil = 7;
    public const float BiteEnd = .56f, BiteNear = .30f, PullBuild = .75f, PullTop = 7.5f;
    public const float CoatNear = .17f, CoatLevel = .45f, CoatSide = .5f, CoatSpeed = 1.6f, CoatEnough = .6f, CoatWide = .055f;
    public const float CastSwipe = .55f, CastPalm = .30f, CastAssist = 13, PalmTime = .58f, PushFast = 1.1f, SwipeFast = .36f, AilFor = 4.5f, WaveHurt = 2.4f, WaveShove = 2.4f, CastLight = 2.2f, StumbleMost = 4.6f, ShockNear = 1.9f, ShockFar = 4.6f, ShockPush = 2.6f, ScarLife = 3;
    public const float HurtFull = 2, HurtFade = .9f, HurtMuffle = 700, MoodIn = 1.2f, MoodOut = .4f;
    public const float WearClang = 1, WearGash = .35f, WearBash = .7f, WearCut = .35f, FrailArea = .75e-4f, FrailThick = .0026f; public const int FrailHits = 3;
    public const float Wood = .6f, Flesh = .5f, Bone = 1.0f, Plate = 2.0f, Scale = 1.5f, Stone = 1.8f, Spirit = .2f;
}
