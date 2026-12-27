using UnityEngine;

public partial class Dragon
{
    static readonly int Power = Shader.PropertyToID("_Power"); static readonly State[] Near = { State.Biting, State.Clawing, State.Slamming, State.Breathing, State.Spitting, State.Sweeping, State.Buffeting, State.Scorching }, Far = { State.Spitting, State.Breathing, State.Scorching };
    public DragonBody rig { get; private set; } public bool Landed => slam > 0; public float Gap => rig.Gap(Eye) * Size; public bool Live => Now switch { State.Biting => clock is > .10f and < Tuning.BiteEnd, State.Clawing => clock is > .5f and < .8f, State.Breathing => clock > .25f, State.Slamming => clock is > .36f and < .95f, State.Sweeping => clock is > .5f and < 1.1f, State.Scorching => clock is > .45f and < 1.75f, _ => false };
    MaterialPropertyBlock paint; float glow = .5f, lit = -1, saccadeAt, blinkAt, blink, hurtFor, side = 1, sideFor, spin, dying, snap, sliced, ring = -1, near = 3.6f, waited, shook, gust, pain; int mood, nearTurn, farTurn, beats; bool turns, twice, opened, breathed, broken; Vector3 dart, blast, mark, ringAt, lineFrom, lineTo, hopFrom, hopTo, velocity; readonly Vector3[] tailWas = new Vector3[8]; State last; readonly Collider[] loose = new Collider[24]; State? forced;

    void Awake() { rig = new DragonBody(coat.skin, transform) { floor = ground.y }; rig.Landed = Footfall; paint = new(); blinkAt = 2; rig.Fly(); }
    public void Force(State s) { forced = s; next = Mathf.Min(next, .1f); }

    float Up(float a, float b) => Ease((clock - a) / (b - a));
    float Bell(float a, float b, float c, float d) => Up(a, b) * (1 - Up(c, d));
    float Aside { get { var f = Vector3.ProjectOnPlane(Eye - (transform.position / Size), Vector3.up); return Vector3.SignedAngle(Quaternion.Euler(0, rig.yaw, 0) * Vector3.forward, f, Vector3.up); } }

    void Footfall(int i, Vector3 at, float much)
    {
        for (int k = 0; k < (much > .6f ? 6 : 3); k++) { var q = Random.insideUnitCircle.normalized; Dust(at + new Vector3(q.x, 0, q.y) * .15f, new Vector3(q.x, .3f, q.y) * Random.Range(.5f, 1.1f + much), new Color(.40f, .36f, .34f, 1) * .22f, .8f, .12f); }
        if (much > .3f && Effects.Now) Effects.Now.Stomp(at * Size, much); Tell("step", at);
    }

    void Face(float to, float most, float dt) { float want = Mathf.Clamp(Mathf.DeltaAngle(rig.yaw, to) * 3, -most, most); spin = Mathf.MoveTowards(spin, want, dt * most * 4); rig.yaw += spin * dt; }
    Vector3 Held(Vector3 p) { p.x = Mathf.Clamp(p.x, ground.x - 1.4f, ground.x + 1.4f); p.z = Mathf.Clamp(p.z, ground.z - 3.3f, ground.z + 1.3f); p.y = ground.y; return p; }
    void Travel(Vector3 to, float most, float dt) { to = Held(to); if (pressed) to = rig.place; var d = to - rig.place; d.y = 0; velocity = Vector3.MoveTowards(velocity, Vector3.ClampMagnitude(d * 2.6f, most), dt * (3 + most * 3)); rig.place += velocity * dt; }
    void Stand(Vector3 flat, float far, float most, float dt, float swing = 0) { var eye = Eye; eye.y = ground.y; var back = -flat.normalized; Travel(eye + Quaternion.Euler(0, swing, 0) * back * far, most, dt); }

    bool Watch(Vector3 eye, Vector3 flat, float dt)
    {
        float far = flat.magnitude; if (clock <= dt * 1.5f) Plan(far); if ((sideFor -= dt) < 0) { side = -side; sideFor = Random.Range(1.6f, 2.8f); }
        float swing = side * (mood == 0 ? 17 : 8), reach = then == State.Hopping ? 5.4f : near + .35f; Stand(flat, reach, far < reach - .8f ? 1.7f : 1.15f, dt, swing); float off = Mathf.Abs(Aside); bool strikes = next < .7f && then != State.Sweeping && off > 20; if (off > Tuning.TurnFrom || strikes) turns = true; else if (off < Tuning.TurnUntil) turns = false; if (!(clock < 1.1f && shook > 0)) Face(turns ? Quaternion.LookRotation(flat).eulerAngles.y : rig.yaw, 46, dt);
        if (far < 2.6f && last != State.Hopping && forced == null) { if (nearTurn > 0) nearTurn--; then = last = State.Hopping; next = Mathf.Min(next, .2f); }
        if ((next -= dt) > 0) return false; waited += dt; bool set = Mathf.Abs(Aside) < (then == State.Sweeping ? 180 : 24) && (Mathf.Abs(far - near) < .8f || then is State.Spitting or State.Breathing or State.Scorching or State.Hopping); if (!set && waited < 2.2f && forced == null) return false;
        if (then == State.Sweeping && Mathf.Abs(Aside) > 30) side = -Mathf.Sign(Aside); waited = 0; if (far > near + 1.5f && then is not (State.Spitting or State.Breathing or State.Scorching or State.Hopping)) { if (nearTurn > 0) nearTurn--; last = then = Far[farTurn++ % 3]; near = 6; } if (then == State.Hopping) { Leap(flat); return false; } return true;
    }

    void Plan(float far)
    {
        waited = 0; mood = Random.Range(0, 4); var spot = Held(new Vector3(Eye.x, 0, Eye.z) - Vector3.ProjectOnPlane(Eye - rig.place, Vector3.up).normalized * 3.6f); spot.y = Eye.y; bool close = (Eye - spot).magnitude < 4.6f;
        if (forced != null) then = forced.Value; else if (close && far < 2.5f && last != State.Hopping) then = State.Hopping; else if (close && Mathf.Abs(Aside) > 75 && last != State.Sweeping) then = State.Sweeping;
        else if (!close) { then = Far[farTurn++ % 3]; if (then == last) then = Far[farTurn++ % 3]; }
        else { then = nearTurn < Near.Length ? Near[nearTurn] : Near[Random.Range(0, Near.Length)]; nearTurn++; for (int i = 0; i < 6 && then == last; i++) then = Near[Random.Range(0, Near.Length)]; }
        forced = null; last = then; near = then switch { State.Biting => 3.95f, State.Clawing => 2.72f, State.Slamming => 3.9f, State.Sweeping => 3.9f, State.Buffeting => 4.3f, State.Breathing => 4.4f, State.Scorching => 5, _ => 5.4f }; twice = then == State.Biting && (health < Full * .75f || nearTurn > Near.Length) && Random.value < .6f; ring = -1; opened = false; beats = 0;
    }

    void Leap(Vector3 flat) { Go(State.Hopping); hopFrom = rig.place; hopTo = Held(rig.place - flat.normalized * 2.4f); Tell("hop", hopFrom); }

    void Arrive(float dt)
    {
        float k = Mathf.Clamp01(clock / Down); k = k < .8f ? Mathf.Lerp(0, .86f, 1 - Mathf.Pow(1 - k / .8f, 1.7f)) : Mathf.Lerp(.86f, 1, (k - .8f) * (k - .8f) * 25); Vector3 a = ground + new Vector3(0, 26, 22), b = ground + new Vector3(0, 11, 8), c = ground + new Vector3(0, 6, .6f), d = ground + new Vector3(0, 0, .75f); float j = 1 - k;
        if (clock <= Down) { rig.place = a * (j * j * j) + b * (3 * j * j * k) + c * (3 * j * k * k) + d * (k * k * k); rig.Fly(); return; }
        float slide = Mathf.Clamp01((clock - Down) / .45f); rig.place = ground + new Vector3(0, 0, .75f * (1 - slide) * (1 - slide));
        if (slam == 0)
        {
            slam = 1; rig.sHigh.v = -3.2f; rig.sPitch.v = -90; Tell("land", ground);
            for (int i = 0; i < 34; i++) { var q = Random.insideUnitCircle.normalized; Dust(ground + new Vector3(q.x, .1f, q.y) * 1.5f, new Vector3(q.x, .25f, q.y) * Random.Range(2f, 5f), new Color(.40f, .36f, .34f) * .35f, 1.2f, .25f); }
        }
        if (slide < 1) { for (int i = 0; i < 4; i++) { var h = rig.Home(i); rig.legs[i].at = h; rig.Lift(i, h); } if (Random.value < dt * 60) { var h = rig.Home(Random.Range(0, 4)); Dust(h, new Vector3(Random.Range(-.5f, .5f), .5f, -1.5f), new Color(.40f, .36f, .34f) * .3f, .9f, .2f); } } else if (!rig.Planted(0) && !opened) { opened = true; rig.Land(.3f); }
        if (clock > Down + .55f && !breathed) { breathed = true; Tell("roar", Skull); }
    }

    void More(Vector3 eye, Vector3 flat, float dt, ref Vector3 look, ref float roar)
    {
        switch (Now)
        {
            case State.Slamming:
                roar = clock < .55f ? .8f : .2f; Stand(flat, near - .1f, .5f, dt);
                if (ring < 0 && clock > .52f) { ring = 0; ringAt = (rig.legs[0].at + rig.legs[1].at) / 2; ringAt.y = ground.y + .05f; rig.Step(0, rig.Home(0), .05f, 0); rig.Step(1, rig.Home(1), .05f, 0); rig.sHigh.v -= 2.2f; Tell("slam", ringAt); for (int i = 0; i < 14; i++) Dust(ringAt + Random.insideUnitSphere * .4f, Random.insideUnitSphere * 1.6f + Vector3.up * 1.4f, new Color(.40f, .36f, .34f) * .4f, 1.1f, .3f); Effects.Now?.Burst(ringAt * Size + Vector3.up * .1f, new(3, 1.2f, .3f), 34, 5f, .014f, .8f); }
                if (!bit && clock is > .40f and < .56f) for (int i = 0; i < 2; i++) { var p = rig.Toe(i); Blow(p, p + transform.forward * .5f, p + Vector3.up * .6f, p + transform.forward * .5f + Vector3.up * .3f, .30f, 1.5f, transform.forward); }
                if (ring >= 0 && ring < 2.6f)
                {
                    float was = ring; ring += dt * 6.5f; for (float n = dt * 240; n > 0; n--) { var q = Random.insideUnitCircle.normalized; var at = ringAt + new Vector3(q.x, 0, q.y) * ring; Dust(at, new Vector3(q.x, .5f, q.y) * 1.4f, new Color(.42f, .37f, .34f) * .4f, .5f, .13f); if (Random.value < .4f) Spark(at, new Vector3(q.x * 2.4f, Random.Range(.8f, 2f), q.y * 2.4f), new(3, 1.0f, .18f), .35f, .008f, true); }
                    var to = eye - ringAt; to.y = 0; float d = to.magnitude; if (!bit && d > was - .15f && d < ring + .15f && d < 2.5f && rounds) { bit = true; rounds.Hurt(1, new(eye.x * Size, ground.y + .3f, eye.z * Size), to.normalized); }
                }
                if (clock > 1.75f) Rest(1.5f); break;
            case State.Sweeping:
                {
                    roar = .35f; look = eye; float turn = Quaternion.LookRotation(flat).eulerAngles.y; float gone = Mathf.Repeat(side * Mathf.DeltaAngle(turn, rig.yaw), 360); if (clock > .5f && (gone < 60 || gone > 345)) Face(turn, 60, dt); else { spin = Mathf.MoveTowards(spin, side * (clock < .75f ? 175 : Mathf.Clamp((365 - gone) * 1.3f, 50, 130)), dt * 800); rig.yaw += spin * dt * (pressed ? .3f : Mathf.Lerp(.4f, 1, (flat.magnitude - 2.2f) / 1.2f)); } if (flat.magnitude < 4.8f) Stand(flat, 4.8f, 3, dt); else Travel(rig.place, 1, dt);
                    if (!bit && clock is > .5f and < 1.1f) for (int i = 3; i < 7; i++) if (Blow(tailWas[i], tailWas[i + 1], rig.tail[i], rig.tail[i + 1], .24f - i * .02f, 1.5f, rig.tail[i] - tailWas[i])) break; System.Array.Copy(rig.tail, tailWas, 8);
                    if (clock is > .3f and < 1.2f && Random.value < dt * 50) Dust(new(rig.TailEnd.x, ground.y + .1f, rig.TailEnd.z), Random.insideUnitSphere + Vector3.up * .5f, new Color(.40f, .36f, .34f) * .3f, .8f, .16f); if (clock > 2.4f && Mathf.Abs(Aside) < 30 || clock > 3.6f) Rest(1.5f); break;
                }
            case State.Buffeting:
                roar = .6f; Face(Quaternion.LookRotation(flat).eulerAngles.y, 25, dt); if (beats < 3 && clock > .22f + beats * .5f) { beats++; Gust(flat); } if (gust > 0) { gust -= dt; for (float n = dt * 130 + Random.value; n > 1; n--) { var f = flat.normalized; var at = rig.At(Random.Range(-2.6f, 2.6f), .1f, Random.Range(1f, 3)); Dust(at, f * Random.Range(5f, 9) + Vector3.up * Random.Range(0, .7f), new Color(.42f, .38f, .36f) * .22f, .7f, .22f); } } if (clock > 2.0f) Rest(.7f); break;
            case State.Scorching:
                {
                    roar = clock is > .3f and < 1.8f ? 1 : .2f; if (!opened) { opened = true; blast = flat.normalized; lineFrom = (transform.position / Size) + blast * 2.9f; lineTo = (transform.position / Size) + blast * Mathf.Max(6.8f, flat.magnitude + 1.6f); lineFrom.y = lineTo.y = ground.y + .06f; Tell("scorch", Skull); }
                    float k = Mathf.Clamp01((clock - .45f) / .9f), len = (lineTo - lineFrom).magnitude; var tip = Vector3.Lerp(lineFrom, lineTo, k); look = clock < .4f ? lineFrom : tip; if (clock is > .45f and < 1.7f)
                    {
                        var mouth = rig.Mouth; var way = (tip - mouth).normalized; float run = (tip - mouth).magnitude; if (k < 1) Effects.Now?.Breathe(mouth * Size, way, dt);
                        for (float n = dt * 45 + Random.value; n > 1; n--) { float q = Random.value * k; Spark(Vector3.Lerp(lineFrom, lineTo, q) + Random.insideUnitSphere * .16f, Vector3.up * Random.Range(.8f, 2.4f), new(1.6f, .62f, .14f), .5f, Random.Range(.12f, .26f)); }
                        var from = Vector3.Lerp(lineFrom, lineTo, Mathf.Max(0, k - .35f)); if (!bit && !Walled(mouth, eye)) Blow(from + Vector3.up * .5f, tip + Vector3.up * .5f, from + Vector3.up * .5f, tip + Vector3.up * .5f, .26f, 1.5f, blast);
                    }
                    if (clock > 2.1f) Rest(1.6f); break;
                }
            case State.Hopping:
                {
                    const float ready = .34f, air = .52f; float k = Mathf.Clamp01((clock - ready) / air); Face(Quaternion.LookRotation(flat).eulerAngles.y, 60, dt); if (clock > ready && !opened) { opened = true; Gust(flat); } if (k is > 0 and < 1) { rig.place = Vector3.Lerp(hopFrom, hopTo, k) + Vector3.up * (4 * k * (1 - k) * .75f); rig.Fly(); }
                    else if (k >= 1 && beats == 0) { beats = 1; rig.place = hopTo; velocity = Vector3.zero; for (int i = 0; i < 4; i++) rig.legs[i].at = rig.Home(i); rig.Land(.9f); rig.sHigh.v = -2.4f; } if (clock > ready + air + .4f) Rest(.7f); break;
                }
        }
    }

    bool Blow(Vector3 a0, Vector3 b0, Vector3 a1, Vector3 b1, float r, float much, Vector3 way) { if (bit || !body.Hit(a0 * Size, b0 * Size, a1 * Size, b1 * Size, r * Size, out _, out var at)) return false; bit = true; rounds.Hurt(much, at, way.normalized); return true; }
    bool Walled(Vector3 mouth, Vector3 eye) { mouth *= Size; eye *= Size; foreach (var s in Spell.Flying) if (s && !s.foe && s.shape == 3 && PlayerBody.Closest(mouth, eye, s.transform.position, s.transform.position + Vector3.up * .5f, out _) < 1.4f) return true; return false; }

    void Gust(Vector3 flat)
    {
        gust = .34f; Tell("gust", Core); Tell("wingbeat", Core); var f = flat.normalized; foreach (var s in Spell.Flying) if (s && !s.foe && s.shape != 3 && Vector3.Dot((s.transform.position - transform.position).normalized, f) > .4f) s.speed += f * 9;
        int n = Physics.OverlapSphereNonAlloc(transform.position + f * (4 * Size) + Vector3.up, 3.2f * Size, loose, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var b = loose[i].attachedRigidbody; loose[i] = null; if (b && !b.isKinematic && b != player.sword.Body && !b.GetComponentInParent<Dragon>() && !b.GetComponentInParent<Player>()) b.AddForce((f + Vector3.up * .25f) * 2.4f, ForceMode.VelocityChange); }
        if (player.sword.Held) player.sword.Knock(.35f);
    }

    void Flinch(float much, Vector3 at)
    {
        if (much < .15f || hurtFor > .25f) return; hurtFor = .5f; pain = 1; var from = transform.InverseTransformPoint(at); at /= Size; float k = Mathf.Clamp(much, .5f, 2); var away = (Core - at).normalized; float d = (at - Skull).magnitude;
        if (d < 1.1f) { rig.sHead.v += ((Skull - at).normalized + Vector3.up * .4f) * (3.4f * k); Tell("hurt", at); }
        else if (from.z < -1.8f) { rig.sWhip.v += (from.x > 0 ? -1 : 1) * 260 * k; rig.sLift.v += 60 * k; }
        else if (from.y < 1.2f) { rig.sHigh.v -= .9f * k; rig.sRoll.v -= Mathf.Sign(from.x) * 55 * k; int i = (from.z > 0 ? 0 : 2) + (from.x > 0 ? 0 : 1); if (rig.Planted(i) && Now != State.Stunned) rig.Step(i, rig.Home(i), .3f, .3f); }
        else if (Mathf.Abs(from.x) > .75f) rig.sFold.v += 5 * k; else { rig.sHigh.v -= .55f * k; rig.sRoll.v += Mathf.Sign(from.x) * 40 * k; rig.sLean.v += away.y < .3f ? -.8f * k : 0; rig.sTwist.v += Mathf.Sign(from.x) * 70 * k; }
    }

    void Pose(Vector3 look, float want, float low, float dt)
    {
        var r = rig; if (Now == State.Rearing && clock < .42f) mark = Eye; else if (Now == State.Biting && clock == 0) aim = mark; if (Now is State.Rearing or State.Biting or State.Clawing) { var flat = Vector3.ProjectOnPlane(Eye - r.place, Vector3.up); if (Now == State.Rearing && then == State.Sweeping) { Face(Quaternion.LookRotation(flat).eulerAngles.y + side * 105 * Up(.1f, .9f), 130, dt); Stand(flat, 4.8f, 3, dt); } else { if (Now == State.Rearing || Now == State.Clawing && clock < .1f) Face(Quaternion.LookRotation(flat).eulerAngles.y, 30, dt); Stand(flat, near, Now == State.Rearing ? .7f : .25f, dt); } } else if (Now is State.Breathing or State.Spitting) { var flat = Vector3.ProjectOnPlane(Eye - r.place, Vector3.up); Face(Quaternion.LookRotation(flat).eulerAngles.y, 16, dt); Travel(r.place, 1, dt); }
        hurtFor -= dt; pain = Mathf.MoveTowards(pain, 0, dt * 2.2f); float now = Time.time, rough = 1 - health / Full, sway = Mathf.Sin(now * .53f) * .6f + Mathf.Sin(now * .31f + 1) * .4f; if (Now is not (State.Landing or State.Rearing or State.Clawing or State.Slamming or State.Hopping)) for (int i = 0; i < 4; i++) if (r.legs[i].mode == DragonBody.Mode.Free) r.Step(i, r.Home(i), .34f, .16f);
        if (now > saccadeAt) { saccadeAt = now + Random.Range(.5f, 1.8f); dart = new Vector3(Random.Range(-.45f, .45f), Random.Range(-.25f, .2f), Random.Range(-.3f, .3f)) * (Random.value < .3f ? 2.2f : 1); }
        if (now > blinkAt) { blinkAt = now + (Random.value < .2f ? .28f : Random.Range(1.8f, 4.6f)); blink = .16f; } blink -= dt;
        r.high = -.20f + .03f * Mathf.Sin(now * .7f); r.lean = 0; r.sway = sway * .09f; r.pitch = 0; r.roll = -sway * 2.2f; r.twist = 0; r.quick = 1.25f; r.stiff = 1; r.limp = 0; r.gulp = 0; r.shut = blink > 0 ? Mathf.Sin(blink / .16f * Mathf.PI) * 1.4f : pain * .9f; r.lick = 0; r.fast = 1 + rough * 1.1f; r.spread = 0; r.fold = .93f; r.flare = 0; r.raise = 0; r.beat = 0; r.pace = 1.3f; r.whip = 0; r.lift = 0; r.wag = 9 + rough * 5; r.tense = 1; r.nod = Vector2.zero; r.curl = 0; r.track = Now == State.Watching ? 1 : 0; float ember = .55f + .15f * rough + .08f * Mathf.Sin(now * 1.6f), jaws = open; shook = Mathf.MoveTowards(shook, 0, dt); r.shiver = shook > 0 ? Mathf.Sin(Mathf.Clamp01(shook / .9f) * Mathf.PI) : pain * .22f;
        Vector3 At(float x, float y, float z) => r.At(x, y, z); r.head = At(sway * .35f, 2.72f + .07f * Mathf.Sin(now * .9f), 2.80f); var eye = look; float s = claw == 0 ? 1 : -1;
        switch (Now)
        {
            case State.Landing:
                if (clock < Down) { float dive = 1 - Up(1.0f, 1.9f), brake = Up(1.25f, 1.8f); r.head = At(0, 2.6f - .5f * dive + .7f * brake, 3.3f - .7f * brake); r.pitch = -26 * dive + 26 * brake; r.fold = .55f * dive; r.flare = brake + .35f * (1 - dive); r.beat = 34 * Up(1.3f, 1.7f) + 12 * dive * (1 - Up(.2f, .8f)); r.pace = 2.2f; r.raise = 16 * brake; r.lift = 14 * dive - 16 * brake; r.quick = 2; r.lick = 0; jaws = .15f; eye = At(0, 0, 9); }
                else { float roars = Bell(Down + .5f, Down + .8f, Down + 1.55f, Down + 1.85f), sit = 1 - Up(Down + .1f, Down + .6f); r.high = -.55f * sit - .12f; r.pitch = 16 * roars - 6 * sit; r.head = At(0, 2.5f + 1.5f * roars - .6f * sit, 3.0f - .5f * roars); r.flare = Mathf.Max(roars, sit * .9f); r.fold = .93f * (1 - r.flare); r.raise = 26 * roars; r.quick = 2.2f; r.shiver = roars * .16f; eye = At(0, 2.2f + 1.9f * roars, 9); jaws = roars; r.lick = roars; ember += roars; r.lift = 14 * roars; if (clock > Down + 1.7f && shook <= 0) shook = .9f; }
                break;
            case State.Watching:
                {
                    eye += dart; float k = clock; if (then == State.Biting && mood == 3) { float feint = Bell(.45f, .62f, .68f, 1.0f); r.head = Vector3.Lerp(r.head, At(0, 2.1f, 3.35f), feint); r.lean = .18f * feint; r.quick = 1.25f + 2 * feint; jaws = Mathf.Max(jaws, feint * .7f); }
                    if (mood == 1) { float near = Bell(.25f, .7f, 1.3f, 1.7f); r.head = Vector3.Lerp(r.head, At(sway * .3f, 1.75f + .05f * Mathf.Sin(now * 17), 3.05f), near); r.gulp = near * .25f * (.5f + .5f * Mathf.Sin(now * 17)); r.high -= .10f * near; r.shut = Mathf.Max(r.shut, near * .35f); }
                    if (mood == 2) { float growl = Bell(.2f, .5f, 1.4f, 1.8f); jaws = Mathf.Max(jaws, growl * (.22f + .03f * Mathf.Sin(now * 31))); r.shiver = Mathf.Max(r.shiver, growl * .05f); r.fold = .93f - .22f * growl; r.raise = 9 * growl; r.high -= .08f * growl; ember += .5f * growl; r.wag += 9 * growl; r.tense = 1 + growl; if (k > .3f && k - dt <= .3f) Tell("growl", Skull); }
                    r.lick = mood == 0 ? Bell(.6f, .8f, .95f, 1.15f) : 0; jaws = Mathf.Max(jaws, r.lick * .3f); if (then == State.Hopping) r.lean = -.1f; break;
                }
            case State.Rearing: { float k = Up(0, .7f), hold = Up(.45f, 1); r.quick = 1.9f; Ready(k, hold, s, ref ember); break; }
            case State.Biting:
                {
                    float go = clock < .02f ? 0 : 1 - Up(.52f, 1.05f), tear = Bell(.36f, .42f, .62f, .8f); var flat = (aim - r.place); flat.y = 0; flat = flat.normalized; var to = aim - flat * .86f + Vector3.Cross(Vector3.up, flat) * (s * .10f) - Vector3.up * (.80f / Size) + flat * .15f * Up(.18f, .3f); r.head = clock < 0 ? At(-s * .2f, 3.0f, 2.1f) : Vector3.Lerp(At(0, 2.9f, 2.4f), to, go) + Vector3.Cross(Vector3.up, flat) * (Mathf.Sin(clock * 34) * .20f * tear);
                    r.quick = clock < .5f ? 4.4f : 1.7f; r.lean = clock < .02f ? -.16f : .36f * go; r.high = -.24f - .08f * go; r.pitch = -7 * go; r.fold = .72f; r.raise = 14 * (1 - go); r.nod = new(.5f * Mathf.Sin(clock * 30) * tear, 0); r.wag = 16; r.lift = 8 * go; eye = go > .1f ? to + flat * 1.5f - Vector3.up * .1f : Eye; if (snap == 0 && clock > .27f) { snap = 1; Tell("snap", r.Mouth); } if (clock < .2f) snap = 0;
                    if (twice && clock > .74f) { twice = false; clock = -.60f; bit = false; } if (clock < -.34f) aim = Eye; break;
                }
            case State.Clawing:
                {
                    int i = claw == 0 ? 0 : 1; if (clock > 1.02f) { if (r.legs[i].mode == DragonBody.Mode.Free) r.Step(i, r.Home(i), .26f, .10f); }
                    else
                    {
                        float back = Up(0, .45f), swing = Mathf.Clamp01((clock - .5f) / .26f); swing = swing * swing * (3 - 2 * swing); var hit = aim + Vector3.down * (.42f / Size); var f = hit - r.place; f.y = 0; f = f.normalized; var side = Vector3.Cross(Vector3.up, f) * s; Vector3 a = r.At(s * 1.55f, 2.35f + .30f * back, 1.60f - .30f * back), b = hit + f * .10f + side * .1f, c = hit - side * 1.0f - f * .55f + Vector3.down * .45f; float j = 1 - swing; var on = a * (j * j) + (b * 2 - (a + c) * .5f) * (2 * j * swing) + c * (swing * swing); r.Lift(i, on); r.curl = swing > 0 ? -.4f : .6f; r.sway = -s * .26f; r.roll = s * 7 * (1 - swing) - s * 5 * swing; r.twist = s * 15 * (1 - swing) - s * 22 * swing; r.pitch = 9 - 7 * swing; r.lean = -.06f + .34f * swing;
                    }
                    r.head = At(-s * .55f, 2.95f, 2.45f); r.quick = 2.2f; r.fold = .75f; r.raise = 10; r.high = -.22f; r.whip = -s * 28 * Up(.4f, .75f) + s * 18 * (1 - Up(.3f, .5f)); jaws = Mathf.Max(jaws, .3f); if (snap < 2 && clock > .52f) { snap = 2; Tell("swipe", Paw(claw)); } if (clock < .3f) snap = 0; break;
                }
            case State.Slamming:
                {
                    float up = 1 - Up(.36f, .54f), sit = Bell(.5f, .58f, .9f, 1.5f); for (int i = 0; i < 2; i++) if (ring < 0) { var h = r.Home(i) + r.At(0, 0, .28f) - r.place; r.Lift(i, Vector3.Lerp(h, r.At((i == 0 ? 1 : -1) * .62f, 2.9f, 1.75f), up)); } r.pitch = 33 * up - 9 * sit; r.high = -.30f * up - .52f * sit - .15f; r.lean = -.35f * up + .1f; r.head = At(0, 2.35f + 2.3f * up - .5f * sit, 2.9f - 1.3f * up); r.quick = clock < .7f ? 3.4f : 1.4f; r.flare = .8f * up; r.fold = .93f * (1 - r.flare); r.raise = 34 * up - 14 * sit; r.lift = -12 * up; ember += up; break;
                }
            case State.Sweeping:
                {
                    float go = Up(.35f, .9f), done = Up(1.1f, 1.7f); r.whip = side * (-62 + 125 * go) * (1 - done); r.stiff = done > 0 ? 1.2f : 2.1f; r.lift = (26 + 6 * go) * (1 - done); r.wag = 3 + 6 * done; r.high = -.36f + .12f * done; r.roll = side * 9 * (1 - done); r.twist = side * 20 * (1 - done); r.head = At(side * .8f, 2.35f, 2.6f); r.quick = 2; r.fold = .93f; r.raise = 85; eye = Eye; break;
                }
            case State.Buffeting:
                {
                    float p = (clock - .10f) / .5f, down = clock < 1.62f ? Mathf.Cos(p * 6.283f) : 0, all = 1 - Up(1.5f, 1.9f); r.flare = all; r.fold = .93f * (1 - all); r.raise = (12 + 44 * down) * all; r.pitch = (15 - 5 * down) * all; r.high = -.2f + .09f * down * all; r.head = At(0, 3.3f, 2.5f); r.quick = 1.8f; r.lift = 8; r.spread = .1f; break;
                }
            case State.Breathing:
                {
                    float hold = 1 - Up(1.9f, 2.2f); r.head = At(0, 3.05f + .2f * Mathf.Sin(clock * 3), 2.95f) + (look - r.At(0, look.y, 4)) * .06f; r.quick = 2.6f; r.pitch = 7 * hold; r.lean = .1f; r.gulp = (.75f + .2f * Mathf.Sin(now * 23)) * hold; r.high = -.26f; r.fold = .55f; r.raise = 14 + 3 * Mathf.Sin(now * 5); r.shiver = .07f * hold; r.spread = .12f; ember += 2.2f * hold; r.lift = 8; r.lick = hold * .5f; r.twist = Mathf.Clamp(Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(look - r.place, Vector3.up), Vector3.up), -25, 25) * .7f; break;
                }
            case State.Spitting:
                {
                    float phase = Mathf.Repeat(clock - .35f, .6f), kick = clock > .35f && clock < 2.0f ? Mathf.Exp(-phase * 9) : 0, load = clock < 1.6f ? Mathf.Clamp01((phase - .25f) * 3.2f) : 0; if (clock < .35f) load = Up(0, .3f); r.head = At(0, 3.05f + .2f * load, 2.75f + .55f * kick - .4f * load); r.quick = 4; r.gulp = load; r.pitch = 6 * load - 5 * kick; r.lean = .16f * kick - .08f * load; r.fold = .7f; r.raise = 12 * load; ember += 1.6f * load + .8f * kick; jaws = Mathf.Max(kick, .18f); break;
                }
            case State.Scorching:
                {
                    float hold = 1 - Up(1.75f, 2.1f); r.head = At(0, 1.45f + .35f * Up(.45f, 1.3f), 2.75f); r.quick = 2.4f; r.high = -.42f * hold - .16f; r.pitch = -7 * hold; r.gulp = (.7f + .2f * Mathf.Sin(now * 23)) * hold; ember += 2.2f * hold; r.fold = .6f; r.raise = 20 * hold; r.lift = 16 * hold; r.spread = .18f; r.shiver = .07f * hold; break;
                }
            case State.Hopping:
                {
                    float sink = Bell(0, .28f, .34f, .42f), air = Bell(.34f, .42f, .8f, .9f), fell = Bell(.84f, .92f, 1.05f, 1.3f); r.high = -.55f * sink - .5f * fell - .1f; r.flare = Mathf.Max(air, .4f * sink); r.fold = .93f * (1 - r.flare); r.raise = 48 * sink - 24 * air; r.pitch = 14 * air - 5 * sink; r.head = At(0, 2.9f, 2.6f); r.quick = 2.2f; r.lift = 14 * air; jaws = Mathf.Max(jaws, .4f * air); break;
                }
            case State.Stunned:
                {
                    float fall = Up(.05f, .62f), rise = Up(3.35f, 3.95f), down = fall * (1 - rise), heave = Bell(1.3f, 1.55f, 1.7f, 1.95f) + Bell(2.35f, 2.65f, 2.8f, 3.1f); r.high = -.16f - .98f * down + .20f * heave * down; r.limp = down; r.roll = (6 + 5 * heave * Mathf.Sin(now * 9)) * down; r.pitch = -4 * down + 7 * heave * down; r.lean = .1f * down; r.quick = clock < .7f ? 1.9f : 1.5f; r.head = Vector3.Lerp(At(Mathf.Sin(clock * 9) * .5f, 2.6f, 2.8f), At(.12f, .42f + .5f * heave, 3.15f), fall); r.head = Vector3.Lerp(r.head, At(0, 2.6f, 2.8f), rise); eye = At(.4f, .15f + .5f * heave, 7) * down + look * (1 - down); if (down > .5f) eye = At(.4f, .15f + .5f * heave, 7); r.fold = .93f - .55f * down - .1f * heave; r.raise = -6 * down + 16 * heave; r.wag = 3 + 12 * heave; r.stiff = .75f; r.nod = new(.28f * down, 0); jaws = .22f * down + .4f * heave; r.shut = Mathf.Max(r.shut, .55f * down * (1 - heave)); r.fast = 2.6f; r.lick = .5f * down; ember = Mathf.Lerp(ember, .3f, down); r.spread = .30f * down;
                    if (!opened && clock > .5f) { opened = true; for (int i = 0; i < 16; i++) { var q = Random.insideUnitCircle.normalized; Dust(Core + new Vector3(q.x * .8f, -.6f, q.y * .8f), new Vector3(q.x, .3f, q.y) * 1.8f, new Color(.40f, .36f, .34f) * .35f, 1.1f, .24f); } Tell("fall", Core); } if (clock > 3.9f && shook <= 0) shook = .9f; break;
                }
            case State.Dead:
                {
                    float gone = Mathf.Clamp01(dying / 1.25f), fall = Ease((dying - .75f) / .75f), last = Ease(dying / .3f) * (1 - Ease((dying - .6f) / .4f)); r.high = -.2f - .96f * fall; r.limp = fall; r.roll = side * (7 * Mathf.Sin(dying * 6) * (1 - fall) + 21 * fall); r.pitch = 17 * last - 5 * fall; r.sway = side * (.2f * Mathf.Sin(dying * 4) + .25f * fall); r.head = Vector3.Lerp(At(side * .5f * Mathf.Sin(dying * 7), 2.7f + 1.3f * last, 2.5f), At(side * .5f, .40f, 3.05f), Ease((dying - .8f) / .8f)); eye = At(side, 5 * last + .1f, 7); r.quick = 1.7f; r.flare = .8f * last; r.fold = .55f; r.raise = 30 * last - 9 * fall; r.nod = new(-.5f * side * fall, 0); jaws = last + .35f * fall; r.shut = Ease((dying - 1.5f) / .5f); r.fast = 3 * (1 - gone) + .1f; r.wag = 14 * (1 - fall); r.stiff = .7f; r.whip = 40 * last * side; ember = Mathf.Lerp(1.9f, .05f, Ease((dying - .3f) / 1.6f)); r.lick = fall; r.spread = .35f * fall; break;
                }
        }
        r.head = Shy(r.head); r.look = eye; r.jaw = Mathf.MoveTowards(r.jaw, jaws, dt * (Now == State.Biting ? 14 : 5)); glow = Mathf.Lerp(glow, ember, 1 - Mathf.Exp(-dt * 7)); if (Mathf.Abs(glow - lit) > .015f) { lit = glow; paint.SetFloat(Power, 3 * glow); coat.skin.SetPropertyBlock(paint); }
        if (Now is not (State.Landing or State.Hopping)) r.place.y = Mathf.MoveTowards(r.place.y, ground.y, dt * 5);
        transform.SetPositionAndRotation(r.place * Size, Quaternion.Euler(0, r.yaw, 0));
        r.duck = Eye; r.Walk(dt); r.Solve(dt); posed = false; for (int i = 0; i < 4; i++) { var off = (Shun(head.position, Least) - head.position) / Size; if (off.sqrMagnitude < .0001f) break; r.sHead.x += off; r.sHead.v = Vector3.zero; if (i > 0) { off.y = 0; r.place += off; } r.Solve(.0001f); posed = false; }
    }

    void Ready(float k, float hold, float s, ref float ember)
    {
        var r = rig; Vector3 At(float x, float y, float z) => r.At(x, y, z); float s2 = claw == 0 ? -1 : 1;
        switch (then)
        {
            case State.Biting: r.head = At(0, 2.75f + .55f * k, 2.8f - .85f * k); r.lean = -.24f * k; r.high = -.2f - .12f * k; r.pitch = 5 * k; r.fold = .93f - .25f * k; r.raise = 14 * k; r.wag = 14; break;
            case State.Clawing: { r.head = At(-s2 * .5f * k, 2.95f, 2.5f); int i = s2 > 0 ? 0 : 1; r.sway = -s2 * .26f * k; r.roll = s2 * 7 * hold; r.twist = s2 * 13 * hold; r.pitch = 9 * hold; r.high = -.2f; r.fold = .75f; r.raise = 12 * k; r.whip = s2 * 18 * k; r.curl = .6f; if (clock > .5f) r.Lift(i, Vector3.Lerp(r.Home(i), At(s2 * 1.55f, 2.35f, 1.60f), Up(.5f, 1.05f))); break; }
            case State.Slamming: { r.pitch = 6 * k + 27 * hold; r.high = -.2f - .18f * k - .08f * hold; r.lean = -.2f * k - .15f * hold; r.head = At(0, 2.6f + 2.0f * hold, 2.7f - 1.1f * hold); r.flare = .8f * hold; r.fold = .93f - .93f * hold; r.raise = 34 * hold; r.lift = -12 * hold; if (clock > .42f) for (int i = 0; i < 2; i++) r.Lift(i, Vector3.Lerp(r.Home(i), At((i == 0 ? 1 : -1) * .62f, 2.8f, 1.7f), Up(.42f, 1.05f))); ember += .6f * hold; break; }
            case State.Sweeping: r.whip = -side * 62 * k; r.stiff = 1.5f; r.lift = 9 * k; r.high = -.2f - .16f * k; r.head = At(side * -.2f, 2.5f, 2.6f); r.roll = -side * 6 * k; r.twist = -side * 14 * k; r.wag = 5; r.raise = 10 * k; break;
            case State.Buffeting: r.flare = hold; r.fold = .93f * (1 - hold); r.raise = 56 * k; r.pitch = 11 * k; r.high = -.2f - .1f * k; r.head = At(0, 3.4f, 2.4f); r.spread = .1f * k; break;
            case State.Scorching: r.head = At(0, 2.75f - 1.2f * hold + .4f * k * (1 - hold), 2.7f - .3f * k); r.high = -.2f - .24f * hold; r.pitch = -6 * hold; r.gulp = k; ember += 1.8f * k; r.fold = .75f; r.raise = 16 * k; r.fast = 2; if (Random.value < .4f) Spark(r.Mouth + Random.insideUnitSphere * .25f, Vector3.down * .5f + Random.insideUnitSphere * .4f, new(3, 1, .15f), .4f, .010f, true); break;
            default: r.head = At(0, 2.8f + .75f * k, 2.8f - .75f * k); r.pitch = 9 * k; r.lean = -.16f * k; r.gulp = k * (.8f + .2f * hold); ember += 2 * k; r.fold = .93f - .4f * k; r.raise = 18 * k; r.fast = 2; r.high = -.2f; break;
        }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime * Tuning.DragonTempo; if (dt <= 0) return; if (Now != State.Dead) { Slice(); return; }
        dying += dt; float was = dying - dt; var mouth = rig.Mouth; if (was < .2f && dying >= .2f) { int i = side > 0 ? 0 : 1; for (int k = i; k < 4; k += 2) if (rig.Planted(k)) rig.Step(k, rig.Home(k) + transform.right * side * .35f, .32f, .2f); } if (was < 1.3f && dying >= 1.3f) { Tell("fall", Core); for (int i = 0; i < 22; i++) { var q = Random.insideUnitCircle.normalized; Dust(Core + new Vector3(q.x, -.6f, q.y), new Vector3(q.x, .3f, q.y) * 2.2f, new Color(.40f, .36f, .34f) * .35f, 1.3f, .28f); } }
        if (dying is > 1.2f and < 2.5f && Random.value < dt * 26) Dust(mouth, rig.Face * Random.Range(.3f, 1.1f) + Vector3.up * .3f, new Color(.16f, .14f, .16f) * .5f, 1.6f, .16f); Pose(rig.At(0, .1f, 7), 0, 1, dt); if (dying > 2.7f && !broken) { broken = true; Shatter(); }
    }

    void Slice()
    {
        if (Now != State.Breathing) { sliced = 0; return; } if (sliced > 0 && (sliced -= Time.deltaTime) <= 0) bit = false; var s = player.sword; if (sliced > 0 || bit || clock < .25f || !s.Held || s.Tip < 3.5f) return; var (p, q) = s.Drawn; var m = rig.Mouth * Size; if (PlayerBody.Closest(m, player.Head, p + q * s.hilt, p + q * s.tip, out var on) > .40f || (on - m).magnitude < .5f) return;
        sliced = .55f; bit = true; Did?.Invoke("slice", on); for (int i = 0; i < 26; i++) Effects.Now?.Spark(on, (Vector3.Cross(Vector3.up, on - m).normalized * (i % 2 == 0 ? 1 : -1) + Random.insideUnitSphere * .5f) * Random.Range(2f, 6), new(3, 1.2f, .3f), .5f, .012f, true);
    }
}
