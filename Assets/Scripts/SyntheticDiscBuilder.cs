using UnityEngine;

// Builds an approximate DiscAeroProfile from PDGA-style Speed/Glide/Turn/Fade numbers,
// for discs beyond the four the notebook shipped real wind-tunnel curves for.
//
// IMPORTANT: there is no official mapping from these four numbers to real lift/drag/
// pitching-moment curves - huckit.py never uses them at all. What follows is a
// hand-tuned approximation, informed by (but not a precise fit to) the shape of the
// four real curves in DiscPresetData:
//
//   - Speed lowers the baseline drag coefficient (Wraith, speed 11, measurably lower
//     Cd than Aviar, speed 2, across the normal flight range).
//   - Glide raises the lift-curve slope/baseline (more lift for a given angle of
//     attack -> better lift-to-drag ratio -> flatter, longer glide).
//   - Turn shifts the angle of attack at which the pitching-moment curve crosses from
//     negative to positive. This one IS well supported by the real data: Aviar and Roc
//     both rate turn=0 and both cross zero around 8-9 degrees; Wraith rates turn=-1 and
//     crosses around 3-4 degrees - a lower crossover means the disc starts generating a
//     turn-inducing moment earlier in the flight, at more typical cruising angles.
//   - Fade scales how steeply the moment curve climbs once past that crossover, which
//     increases roll torque once the disc has slowed and its nose has pitched up. This
//     one is the least validated of the four: Roc and Wraith share a fade rating of 3
//     but Roc is a much smaller, slower-thrown disc, and their real Cm curves don't
//     line up as neatly as Speed/Glide/Turn do against the reference data. Treat the
//     fade constants below as the first thing to retune if a custom disc's finish
//     doesn't feel right.
//
// Every constant below is a plain float at the top of its Eval function, specifically
// so they're easy to find and retune from playtesting.
public static class SyntheticDiscBuilder
{
    // Shared angle-of-attack grid for all synthetic discs: dense from -9 to +30 degrees
    // (the normal flight range), sparse toward the extremes. Independent of the
    // notebook's own tables since this one didn't need to match transcribed data.
    public static readonly float[] AoaRange =
    {
        -1.5707963267948966f, -1.3962634015954636f, -1.2217304763960306f, -1.0471975511965976f, -0.8726646259971648f, -0.6981317007977318f, -0.5235987755982988f, -0.2617993877991494f,
        -0.17453292519943295f, -0.15707963267948966f, -0.13962634015954636f, -0.12217304763960307f, -0.10471975511965977f, -0.08726646259971647f, -0.06981317007977318f, -0.05235987755982988f,
        -0.03490658503988659f, -0.017453292519943295f, 0.0f, 0.017453292519943295f, 0.03490658503988659f, 0.05235987755982988f, 0.06981317007977318f, 0.08726646259971647f,
        0.10471975511965977f, 0.12217304763960307f, 0.13962634015954636f, 0.15707963267948966f, 0.17453292519943295f, 0.19198621771937624f, 0.20943951023931953f, 0.22689280275926285f,
        0.24434609527920614f, 0.2617993877991494f, 0.2792526803190927f, 0.29670597283903605f, 0.3141592653589793f, 0.3316125578789226f, 0.3490658503988659f, 0.3665191429188092f,
        0.3839724354387525f, 0.40142572795869574f, 0.41887902047863906f, 0.4363323129985824f, 0.4537856055185257f, 0.47123889803846897f, 0.4886921905584123f, 0.5061454830783556f,
        0.5235987755982988f, 0.6108652381980153f, 0.6981317007977318f, 0.8726646259971648f, 1.0471975511965976f, 1.3089969389957472f, 1.5707963267948966f
    };

    // speed: PDGA 1-15, glide: PDGA 1-7, turn: PDGA +1..-5, fade: PDGA 0-5.
    public static DiscAeroProfile Build(string name, float speed, float glide, float turn, float fade)
    {
        float s01 = Mathf.Clamp01((speed - 1f) / 14f);
        float g01 = Mathf.Clamp01((glide - 1f) / 6f);
        float t01 = Mathf.Clamp01((1f - turn) / 6f); // turn=+1 (overstable) -> 0, turn=-5 (understable) -> 1
        float f01 = Mathf.Clamp01(fade / 5f);

        int n = AoaRange.Length;
        float[] cl = new float[n];
        float[] cd = new float[n];
        float[] cm = new float[n];

        for (int i = 0; i < n; i++)
        {
            cl[i] = EvalCl(AoaRange[i], g01);
            cd[i] = EvalCd(AoaRange[i], s01, g01);
            cm[i] = EvalCm(AoaRange[i], t01, f01);
        }

        float jz = Mathf.Lerp(8.5e-3f, 7.5e-3f, s01);  // matches the ~2:1 jz:jxy ratio seen across all three real molds
        float jxy = jz * 0.5f;

        return new DiscAeroProfile
        {
            name = name,
            aoaRange = AoaRange,
            cl = cl,
            cd = cd,
            cm = cm,
            jxy = jxy,
            jz = jz,
            diam = 0.211f // real golf discs cluster tightly around 21-22cm regardless of speed class
        };
    }

    private static float EvalCd(float alphaRad, float speed01, float glide01)
    {
        float alphaDeg = alphaRad * Mathf.Rad2Deg;
        // Glide gets a small secondary say here too: L/D efficiency comes from both more
        // lift and less drag, and leaning a little on drag keeps a floaty disc from mostly
        // just ballooning upward (more lift alone changes the AoA trajectory enough that
        // it doesn't reliably translate into more horizontal distance).
        float cdMin = Mathf.Lerp(0.11f, 0.05f, speed01) - Mathf.Lerp(0f, 0.015f, glide01);
        const float alpha0Deg = -2f;
        const float k = 0.00055f; // per deg^2
        float cd = cdMin + k * (alphaDeg - alpha0Deg) * (alphaDeg - alpha0Deg);
        return Mathf.Clamp(cd, 0.02f, 1.3f);
    }

    private static float EvalCl(float alphaRad, float glide01)
    {
        float cl0 = Mathf.Lerp(0.08f, 0.14f, glide01);
        float clAlphaPerRad = Mathf.Lerp(2.2f, 2.8f, glide01);
        float k = clAlphaPerRad * 0.5f;
        // Cl0*cos(a) + K*sin(2a): matches the baseline+slope at a=0, then smoothly
        // peaks in the 30-45 degree range and returns to ~0 by +/-90 degrees, instead
        // of the sharp spike-and-crash the sparsely-sampled real Aviar/Roc/Wraith
        // tables show at those extreme angles.
        return cl0 * Mathf.Cos(alphaRad) + k * Mathf.Sin(2f * alphaRad);
    }

    private static float EvalCm(float alphaRad, float turn01, float fade01)
    {
        float alphaDeg = alphaRad * Mathf.Rad2Deg;
        // Calibrated against the two real data points available: Aviar and Roc both rate
        // turn=0 and both cross zero around 8.5 degrees in their real Cm curves; Wraith
        // rates turn=-1 and crosses around 3.5-4 degrees. Fit a line through those two
        // anchors (turn=0 -> ~8.5deg, turn=-1 -> ~3.75deg) and let it extrapolate outward.
        float crossoverDeg = Mathf.Lerp(13.25f, -15.25f, turn01);
        float slopePerDeg = Mathf.Lerp(0.003f, 0.006f, fade01);
        float cm = slopePerDeg * (alphaDeg - crossoverDeg);
        return Mathf.Clamp(cm, -0.2f, 0.35f);
    }
}