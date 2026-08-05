using UnityEngine;

// The aerodynamic profile of a disc "mold" - shape-intrinsic data measured from real
// wind-tunnel/CFD data (see HuckIt_v1.ipynb). This is what huckit.py calls a "Disc".
// Mass is kept separate (see ThrowParams) since the same mold ships at different weights.
public class DiscAeroProfile
{
    public string name;
    public float[] aoaRange; // radians, ascending
    public float[] cl;
    public float[] cd;
    public float[] cm;
    public float jxy;  // normalized roll/pitch moment of inertia (m^2) - multiply by mass for true MMOI
    public float jz;   // normalized spin-axis moment of inertia (m^2)
    public float diam; // meters

    public float GetCl(float alpha) => AeroMath.Interp(alpha, aoaRange, cl);
    public float GetCd(float alpha) => AeroMath.Interp(alpha, aoaRange, cd);
    public float GetCm(float alpha) => AeroMath.Interp(alpha, aoaRange, cm);

    public static DiscAeroProfile Frisbee() => new DiscAeroProfile
    {
        name = "Frisbee",
        aoaRange = DiscPresetData.Frisbee.aoaRange,
        cl = DiscPresetData.Frisbee.cl,
        cd = DiscPresetData.Frisbee.cd,
        cm = DiscPresetData.Frisbee.cm,
        jxy = DiscPresetData.Frisbee.jxy,
        jz = DiscPresetData.Frisbee.jz,
        diam = DiscPresetData.Frisbee.diam
    };

    public static DiscAeroProfile Aviar() => new DiscAeroProfile
    {
        name = "Aviar",
        aoaRange = DiscPresetData.Aviar.aoaRange,
        cl = DiscPresetData.Aviar.cl,
        cd = DiscPresetData.Aviar.cd,
        cm = DiscPresetData.Aviar.cm,
        jxy = DiscPresetData.Aviar.jxy,
        jz = DiscPresetData.Aviar.jz,
        diam = DiscPresetData.Aviar.diam
    };

    public static DiscAeroProfile Roc() => new DiscAeroProfile
    {
        name = "Roc",
        aoaRange = DiscPresetData.Roc.aoaRange,
        cl = DiscPresetData.Roc.cl,
        cd = DiscPresetData.Roc.cd,
        cm = DiscPresetData.Roc.cm,
        jxy = DiscPresetData.Roc.jxy,
        jz = DiscPresetData.Roc.jz,
        diam = DiscPresetData.Roc.diam
    };

    public static DiscAeroProfile Wraith() => new DiscAeroProfile
    {
        name = "Wraith",
        aoaRange = DiscPresetData.Wraith.aoaRange,
        cl = DiscPresetData.Wraith.cl,
        cd = DiscPresetData.Wraith.cd,
        cm = DiscPresetData.Wraith.cm,
        jxy = DiscPresetData.Wraith.jxy,
        jz = DiscPresetData.Wraith.jz,
        diam = DiscPresetData.Wraith.diam
    };
}

public enum DiscType { Frisbee, Aviar, Roc, Wraith }

public static class DiscAeroProfileFactory
{
    public static DiscAeroProfile Create(DiscType type)
    {
        switch (type)
        {
            case DiscType.Frisbee: return DiscAeroProfile.Frisbee();
            case DiscType.Aviar: return DiscAeroProfile.Aviar();
            case DiscType.Roc: return DiscAeroProfile.Roc();
            case DiscType.Wraith: return DiscAeroProfile.Wraith();
            default: return DiscAeroProfile.Aviar();
        }
    }
}