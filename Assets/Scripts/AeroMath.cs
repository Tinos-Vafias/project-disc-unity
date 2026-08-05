using UnityEngine;

// Coordinate-transform and interpolation helpers, ported directly from HuckIt_v1.ipynb.
// These operate entirely in "huckit space" (x = forward, y = left, z = up, all in
// meters/radians) — they never touch Unity world space. See DiscFlightPlayer for the
// one place that converts a huckit-space vector into an actual Unity world position.
public static class AeroMath
{
    // Ground -> Disc. angles = (roll phi, pitch theta, yaw psi), radians.
    public static Matrix4x4 T_gd(Vector3 angles)
    {
        float phi = angles.x, theta = angles.y, psi = angles.z;
        float cphi = Mathf.Cos(phi), sphi = Mathf.Sin(phi);
        float cthe = Mathf.Cos(theta), sthe = Mathf.Sin(theta);
        float cpsi = Mathf.Cos(psi), spsi = Mathf.Sin(psi);

        Matrix4x4 m = Matrix4x4.identity;
        m.SetRow(0, new Vector4(cthe * cpsi, sphi * sthe * cpsi - cphi * spsi, cphi * sthe * cpsi + sphi * spsi, 0));
        m.SetRow(1, new Vector4(cthe * spsi, sphi * sthe * spsi + cphi * cpsi, cphi * sthe * spsi - sphi * cpsi, 0));
        m.SetRow(2, new Vector4(-sthe, sphi * cthe, cphi * cthe, 0));
        return m;
    }

    // Disc -> Ground (transpose of T_gd).
    public static Matrix4x4 T_dg(Vector3 angles)
    {
        float phi = angles.x, theta = angles.y, psi = angles.z;
        float cphi = Mathf.Cos(phi), sphi = Mathf.Sin(phi);
        float cthe = Mathf.Cos(theta), sthe = Mathf.Sin(theta);
        float cpsi = Mathf.Cos(psi), spsi = Mathf.Sin(psi);

        Matrix4x4 m = Matrix4x4.identity;
        m.SetRow(0, new Vector4(cthe * cpsi, cthe * spsi, -sthe, 0));
        m.SetRow(1, new Vector4(sphi * sthe * cpsi - cphi * spsi, sphi * sthe * spsi + cphi * cpsi, sphi * cthe, 0));
        m.SetRow(2, new Vector4(cphi * sthe * cpsi + sphi * spsi, cphi * sthe * spsi - sphi * cpsi, cphi * cthe, 0));
        return m;
    }

    // Disc -> Zero-sideslip. Rotation about z by side-slip angle beta.
    public static Matrix4x4 T_ds(float beta)
    {
        float c = Mathf.Cos(beta), s = Mathf.Sin(beta);
        Matrix4x4 m = Matrix4x4.identity;
        m.SetRow(0, new Vector4(c, -s, 0, 0));
        m.SetRow(1, new Vector4(s, c, 0, 0));
        m.SetRow(2, new Vector4(0, 0, 1, 0));
        return m;
    }

    // Zero-sideslip -> Disc (transpose of T_ds).
    public static Matrix4x4 T_sd(float beta)
    {
        float c = Mathf.Cos(beta), s = Mathf.Sin(beta);
        Matrix4x4 m = Matrix4x4.identity;
        m.SetRow(0, new Vector4(c, s, 0, 0));
        m.SetRow(1, new Vector4(-s, c, 0, 0));
        m.SetRow(2, new Vector4(0, 0, 1, 0));
        return m;
    }

    // Zero-sideslip -> Wind. Rotation about y by angle of attack alpha.
    public static Matrix4x4 T_sw(float alpha)
    {
        float c = Mathf.Cos(alpha), s = Mathf.Sin(alpha);
        Matrix4x4 m = Matrix4x4.identity;
        m.SetRow(0, new Vector4(c, 0, -s, 0));
        m.SetRow(1, new Vector4(0, 1, 0, 0));
        m.SetRow(2, new Vector4(s, 0, c, 0));
        return m;
    }

    // Wind -> Zero-sideslip (transpose of T_sw).
    public static Matrix4x4 T_ws(float alpha)
    {
        float c = Mathf.Cos(alpha), s = Mathf.Sin(alpha);
        Matrix4x4 m = Matrix4x4.identity;
        m.SetRow(0, new Vector4(c, 0, s, 0));
        m.SetRow(1, new Vector4(0, 1, 0, 0));
        m.SetRow(2, new Vector4(-s, 0, c, 0));
        return m;
    }

    public static Vector3 Apply(Matrix4x4 m, Vector3 v) => m.MultiplyVector(v);

    // Mirrors numpy's np.interp: clamps outside range, linear interpolation inside.
    // xp must be sorted ascending (all disc presets are validated to satisfy this).
    public static float Interp(float x, float[] xp, float[] fp)
    {
        int n = xp.Length;
        if (x <= xp[0]) return fp[0];
        if (x >= xp[n - 1]) return fp[n - 1];

        int lo = 0, hi = n - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (xp[mid] <= x) lo = mid; else hi = mid;
        }

        float t = (x - xp[lo]) / (xp[hi] - xp[lo]);
        return fp[lo] + t * (fp[hi] - fp[lo]);
    }
}