using System.Collections.Generic;
using UnityEngine;

// Everything a single throw needs, matching the notebook's input widgets.
public class ThrowParams
{
    public float speed;             // m/s
    public float spin;              // rad/s (magnitude)
    public int spinDir = 1;         // +1 = clockwise (RHBH / LHFH), -1 = counter-clockwise (RHFH / LHBH)
    public float launchAngle;       // radians, relative to horizontal, positive = up
    public float noseAngle;         // radians
    public float rollAngle;         // radians, positive = hyzer, negative = anhyzer
    public float launchHeight = 1.5f; // meters
}

// One sample of the precomputed flight path, in huckit space (x=forward, y=left, z=up; meters/radians).
public struct FlightSample
{
    public float time;
    public Vector3 pos;
    public Vector3 vel;
    public Vector3 ori; // roll, pitch, yaw
}

// Direct port of the `huckit(disc, throw)` function from HuckIt_v1.ipynb. Runs the whole
// flight in one call (same as the notebook) and returns every simulated step; the Unity
// side plays this back over time rather than re-deriving the integrator per-frame.
public static class HuckitSimulator
{
    const float Rho = 1.18f;   // air density, kg/m^3
    const float G = 9.81f;     // gravitational acceleration, m/s^2
    const int MaxSteps = 1000;
    const float Dt = 0.01f;

    public static List<FlightSample> Simulate(DiscAeroProfile disc, ThrowParams throwP, float massKg)
    {
        var samples = new List<FlightSample>(MaxSteps + 1);

        var pos_g = new Vector3[MaxSteps + 1];
        var vel_g = new Vector3[MaxSteps + 1];
        var acl_g = new Vector3[MaxSteps + 1];
        var ori_g = new Vector3[MaxSteps + 1];
        var rot_g = new Vector3[MaxSteps + 1];
        var t = new float[MaxSteps + 1];

        int step = 0;

        ori_g[0] = new Vector3(throwP.rollAngle, throwP.noseAngle, 0f);
        vel_g[0] = new Vector3(throwP.speed * Mathf.Cos(throwP.launchAngle), 0f, throwP.speed * Mathf.Sin(throwP.launchAngle));

        Vector3 launchAngleD = AeroMath.Apply(AeroMath.T_gd(ori_g[0]), new Vector3(0, throwP.launchAngle, 0));
        ori_g[0] = ori_g[0] + launchAngleD;

        pos_g[0] = new Vector3(0, 0, throwP.launchHeight);

        float mass = massKg;
        float diam = disc.diam;
        float ixy = disc.jxy * mass;
        float iz = disc.jz * mass;
        float area = Mathf.PI * (0.5f * diam) * (0.5f * diam);
        float omega = throwP.spin * throwP.spinDir;
        float weight = G * mass;

        while (pos_g[step].z > 0f)
        {
            if (step >= MaxSteps) break;

            int ii = 0;
            while (true)
            {
                Vector3 velD = AeroMath.Apply(AeroMath.T_gd(ori_g[step]), vel_g[step]);
                float beta = -Mathf.Atan2(velD.y, velD.x);
                Vector3 velS = AeroMath.Apply(AeroMath.T_ds(beta), velD);
                float alpha = -Mathf.Atan2(velS.z, velS.x);
                Vector3 velW = AeroMath.Apply(AeroMath.T_sw(alpha), velS);

                Vector3 gravD = AeroMath.Apply(AeroMath.T_gd(ori_g[step]), new Vector3(0, 0, -weight));
                Vector3 gravS = AeroMath.Apply(AeroMath.T_ds(beta), gravD);
                Vector3 gravW = AeroMath.Apply(AeroMath.T_sw(alpha), gravS);

                float drag = 0.5f * Rho * (velW.x * velW.x) * area * disc.GetCd(alpha);
                float lift = 0.5f * Rho * velW.x * velW.x * area * disc.GetCl(alpha);
                float mom = 0.5f * Rho * velW.x * velW.x * area * diam * disc.GetCm(alpha);

                Vector3 aclW = new Vector3(
                    (-drag + gravW.x) / mass,
                    gravW.y / mass,
                    (lift + gravW.z) / mass
                );

                float rollRateS = -mom / (omega * (ixy - iz));
                Vector3 rotS = new Vector3(rollRateS, 0, 0);

                Vector3 aclS = AeroMath.Apply(AeroMath.T_ws(alpha), aclW);
                Vector3 aclD = AeroMath.Apply(AeroMath.T_sd(beta), aclS);
                acl_g[step] = AeroMath.Apply(AeroMath.T_dg(ori_g[step]), aclD);

                Vector3 rotD = AeroMath.Apply(AeroMath.T_sd(beta), rotS);
                rot_g[step] = AeroMath.Apply(AeroMath.T_dg(ori_g[step]), rotD);

                if (step == 0) break;
                if (ii >= 1) break;

                Vector3 avgAclG = (acl_g[step - 1] + acl_g[step]) * 0.5f;
                Vector3 avgRotG = (rot_g[step - 1] + rot_g[step]) * 0.5f;

                vel_g[step] = vel_g[step - 1] + avgAclG * Dt;
                pos_g[step] = pos_g[step - 1] + vel_g[step - 1] * Dt + avgAclG * (0.5f * Dt * Dt);
                ori_g[step] = ori_g[step - 1] + avgRotG * Dt;

                ii++;
            }

            vel_g[step + 1] = vel_g[step] + acl_g[step] * Dt;
            pos_g[step + 1] = pos_g[step] + vel_g[step] * Dt + acl_g[step] * (0.5f * Dt * Dt);
            ori_g[step + 1] = ori_g[step] + rot_g[step] * Dt;
            t[step + 1] = t[step] + Dt;

            samples.Add(new FlightSample { time = t[step], pos = pos_g[step], vel = vel_g[step], ori = ori_g[step] });
            step++;
        }
        samples.Add(new FlightSample { time = t[step], pos = pos_g[step], vel = vel_g[step], ori = ori_g[step] });

        return samples;
    }
}