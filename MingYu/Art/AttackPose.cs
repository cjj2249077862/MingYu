using Godot;
using static System.MathF;

// All motion is sampled from attack age. Hit stop holds the hips, hands,
// chain and bell together, regardless of the renderer's frame rate.
readonly record struct AttackPose(float Reach, float Angle, float Lift, float Tilt)
{
    public float Push { get; init; }
    public float Raise { get; init; }
    public float Jump { get; init; }
    public float Turn { get; init; }
    public float Twist { get; init; }
    public float Brace { get; init; }
    public float Whip { get; init; }
    public float Tension { get; init; }
    public float Bow { get; init; }
    public float Heat { get; init; }
    public float Vibration { get; init; }
    public float Draw { get; init; }
    public float Punch { get; init; }

    static float Ease(float a, float b, float t) => Mathf.SmoothStep(a, b, t);
    public static AttackPose Swing(Fighter h)
    {
        float age = h.Age, sweep = h.SweepPhase(age);
        float lead = h.SweepAt(age + .034f);
        float wind = Ease(0, .077f, age), rest = Ease(h.Chain == 0 ? .275f : .242f, .365f, age);
        float taut = wind * (1 - rest);
        float arc = Sin(PI * sweep);
        float turn = lead * .33f * taut;
        float angle = Mathf.Lerp(.44f, h.SweepAngle, wind);
        float rise = h.Chain == 0 ? 1.37f - .64f * sweep : .73f + .69f * sweep;
        return new(1.23f + taut * (1.31f + .27f * arc), Mathf.Lerp(angle, h.Hand * .94f, rest),
            .84f + (rise - .84f) * taut, .34f + 1.08f * taut)
        {
            Turn = turn, Twist = -lead * .34f * taut, Push = (.42f + .58f * arc) * taut,
            Whip = h.Hand * taut, Brace = .52f * taut,
            Tension = taut, Bow = -.32f * h.Hand * taut * (arc - .32f)
        };
    }

    static AttackPose Wind(float power, float age)
    {
        float t = Ease(0, .19f, age);
        float pulse = Sin(95 * age) * power * power;
        return new(1.23f + .24f * t, .44f - t * 2.34f, .84f + t * (.77f + 1.16f * power + .04f * pulse), .34f + t)
        {
            Turn = -.36f * t, Twist = .58f * t, Brace = t * (.35f + .65f * power), Raise = t * (.35f + .58f * power),
            Tension = t, Heat = power, Vibration = power * power, Bow = -.17f * t
        };
    }
    public static AttackPose Charge(Fighter h) => Wind(h.ChargePower, h.Age);

    public static AttackPose Slam(Fighter h)
    {
        bool heavy = h.Action == Move.Heavy;
        var start = heavy ? Wind(h.ChargePower, h.Charge) : new AttackPose(1.23f, -.94f, .84f, .34f);
        float age = h.Age, contact = heavy ? Fighter.HeavyTime : Fighter.FinisherTime;
        float apex = contact - (heavy ? .132f : .121f);
        float up = Ease(0, apex, age);
        float fall = Mathf.Clamp((age - apex) / (contact - apex), 0, 1);
        fall *= fall;
        float recover = Ease(contact + .071f, h.Length, age);
        float drive = fall * (1 - recover);
        float air = heavy ? 0 : Sin(PI * Mathf.Clamp((age - .034f) / (contact - .034f), 0, 1));
        float power = heavy ? h.ChargePower : .52f;
        float raise = Mathf.Lerp(start.Raise, 1, up) * (1 - fall);
        float loft = Mathf.Lerp(start.Lift, 3.34f + .48f * power, up);
        float reach = Mathf.Lerp(Mathf.Lerp(start.Reach, .84f, up), 1.64f, fall);
        return new(Mathf.Lerp(reach, 1.23f, recover),
            start.Angle * (1 - Ease(0, contact * .83f, age)) + .44f * recover,
            Mathf.Lerp(loft, .64f, fall) + .20f * recover + .12f * Sin(PI * recover),
            Mathf.Lerp(start.Tilt, 1.58f, up) * (1 - fall) + .34f * recover)
        {
            Jump = .59f * air, Raise = raise, Push = drive,
            Turn = start.Turn * (1 - up), Twist = .36f * raise - .16f * drive,
            Brace = start.Brace * (1 - up) + drive, Tension = 1 - recover,
            Heat = power * (1 - recover), Bow = -.22f * Sin(PI * up) + .31f * Sin(PI * fall)
        };
    }

    public static AttackPose Pull(Fighter h)
    {
        float cast = Ease(0, Fighter.PullTime, h.Age) * (1 - Ease(Fighter.PullTime, h.Length, h.Age));
        float haul = Ease(.085f, .145f, h.Age) * (1 - Ease(.176f, .31f, h.Age));
        return new(Mathf.Lerp(1.23f, h.Pos.DistanceTo(h.Target), cast), .44f * (1 - cast),
            .84f + .64f * Sin(PI * cast), .34f + 1.17f * cast)
        {
            Push = cast, Twist = -.36f * haul, Brace = haul, Tension = haul, Bow = .33f * Sin(PI * cast)
        };
    }

    public static AttackPose Strike(Fighter h)
    {
        bool big = h.Action == Move.Ultimate;
        float contact = big ? Fighter.UltimateTime : Fighter.PunchTime;
        float set = Ease(0, contact - .086f, h.Age);
        float hit = Ease(contact - .088f, contact, h.Age);
        float rest = Ease(contact + .052f, h.Length, h.Age);
        float draw = set * (1 - hit), jab = hit * (1 - rest);
        float held = set * (1 - rest);
        return new(1.23f - .36f * held + .18f * Sin(PI * rest),
            .44f * (1 - held), .84f + .39f * held + .10f * draw,
            .34f * (1 - held) - .16f * draw)
        {
            Push = jab, Draw = draw, Punch = jab, Brace = draw * (big ? 1 : .62f),
            Twist = draw * (big ? .78f : .48f), Tension = held, Heat = held * (big ? 1 : .42f)
        };
    }
}
