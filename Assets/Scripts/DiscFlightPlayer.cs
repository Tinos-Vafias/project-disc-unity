using System.Collections.Generic;
using UnityEngine;

public enum ShotType { Drive, Putt }

// A grouped set of the six huckit throw inputs, so Drive and Putt can each be tuned
// independently in the Inspector without a pile of loose parallel fields.
[System.Serializable]
public class ThrowPreset
{
    [Range(1f, 100f)] public float speedMph = 50f;
    [Range(1f, 100f)] public float spinRevPerSec = 27f;
    [Tooltip("+1 = clockwise spin (right-hand backhand / left-hand forehand). -1 = counter-clockwise (right-hand forehand / left-hand backhand).")]
    public int spinDir = 1;
    [Range(-10f, 90f)] public float launchAngleDeg = 10f;
    [Range(-10f, 20f)] public float noseAngleDeg = 4f;
    [Range(-180f, 180f)] public float rollAngleDeg = 8f;
}

// Runs a full HuckitSimulator flight the moment a disc is thrown, then plays that
// precomputed path back against the disc's Rigidbody every physics step. This replaces
// the old fixed-threshold turn/fade force hack in Throw.cs.
//
// Sits on the same GameObject as Throw. Add it in the Inspector and assign `rigidbody`
// the same way Throw's own `rigidbody` field is assigned.
public class DiscFlightPlayer : MonoBehaviour
{
    [Header("Rigidbody")]
    public Rigidbody rigidbody; // assign the same Rigidbody used by Throw.cs

    [Header("Disc")]
    [Tooltip("When checked, the four Custom Disc Stats below are used instead of Disc Type - " +
             "see SyntheticDiscBuilder.cs for how Speed/Glide/Turn/Fade approximate real curves.")]
    public bool useCustomStats = false;
    public DiscType discType = DiscType.Aviar; // used when Use Custom Stats is unchecked
    [Range(130f, 200f)] public float massGrams = 175f;

    [Header("Custom disc stats (PDGA-style; used when Use Custom Stats is checked)")]
    [Tooltip("1 (putter) to 15 (fast distance driver)")]
    [Range(1f, 15f)] public float customSpeed = 5f;
    [Tooltip("1 (minimal float) to 7 (very floaty)")]
    [Range(1f, 7f)] public float customGlide = 4f;
    [Tooltip("+1 (resists turning) to -5 (turns hard right for a RHBH throw)")]
    [Range(-5f, 1f)] public float customTurn = 0f;
    [Tooltip("0 (no hook back) to 5 (hooks back hard left for a RHBH throw)")]
    [Range(0f, 5f)] public float customFade = 2f;

    [Header("Shot type")]
    [Tooltip("Selects which preset below BeginFlight() reads from. Call SetShotType(...) " +
             "from a UI button or the power meter to switch before throwing.")]
    public ShotType shotType = ShotType.Drive;

    [Header("Drive throw parameters (defaults match the HuckIt notebook's own defaults)")]
    public ThrowPreset driveThrow = new ThrowPreset
    {
        speedMph = 50f,
        spinRevPerSec = 27f,
        spinDir = 1,
        launchAngleDeg = 10f,
        noseAngleDeg = 4f,
        rollAngleDeg = 8f
    };

    [Header("Putt throw parameters (less power, flat release - see design note in SetShotType)")]
    public ThrowPreset puttThrow = new ThrowPreset
    {
        speedMph = 20f,
        spinRevPerSec = 11f,
        spinDir = 1,
        launchAngleDeg = 6f,
        noseAngleDeg = 1f,
        rollAngleDeg = 0f
    };

    [Header("Scale")]
    [Tooltip("huckit computes in meters. This project's Unity units are feet (GameInfo displays " +
             "distance directly from Unity units), so the default here converts meters -> feet. " +
             "Change this if your scene's scale convention is different.")]
    public float metersToSceneUnits = 3.28084f;

    private List<FlightSample> _samples;
    private float _elapsed;
    private bool _isPlaying;
    private bool _hasCollided;
    private int _searchIndex;

    private Vector3 _origin;
    private Vector3 _forwardDir;
    private Vector3 _leftDir;
    private Vector3 _lastWorldVel;

    public bool IsFlying => _isPlaying;

    // Call this (from a UI button, or the power meter once it's wired in) before Launch()
    // to pick which preset BeginFlight() reads from.
    //
    // Design note on what actually makes a putt feel like a putt, verified against the
    // simulator rather than guessed: lower speed+spin alone isn't enough on its own - the
    // single biggest lever for reducing curve turned out to be rollAngleDeg (hyzer/anhyzer).
    // At identical putt speed/spin, roll=8deg (a drive-style release) drifted about 3x
    // further sideways than roll=0deg. So the putt preset leans on a flat (near-zero) roll
    // angle first, with lower speed/spin on top of that to also shorten the distance.
    public void SetShotType(ShotType type)
    {
        shotType = type;
    }

    // forwardDirection: the horizontal direction of the throw (e.g. playerObject.transform.forward).
    // originPosition: where the disc leaves the thrower's hand (e.g. the disc's transform.position at launch).
    public void BeginFlight(Vector3 forwardDirection, Vector3 originPosition)
    {
        var disc = useCustomStats
            ? SyntheticDiscBuilder.Build("Custom", customSpeed, customGlide, customTurn, customFade)
            : DiscAeroProfileFactory.Create(discType);

        ThrowPreset preset = shotType == ShotType.Putt ? puttThrow : driveThrow;
        var throwP = new ThrowParams
        {
            speed = preset.speedMph * 0.44704f,
            spin = preset.spinRevPerSec * 2f * Mathf.PI,
            spinDir = preset.spinDir,
            launchAngle = preset.launchAngleDeg * Mathf.Deg2Rad,
            noseAngle = preset.noseAngleDeg * Mathf.Deg2Rad,
            rollAngle = preset.rollAngleDeg * Mathf.Deg2Rad,
            launchHeight = 1.5f
        };
        float massKg = massGrams / 1000f;

        _samples = HuckitSimulator.Simulate(disc, throwP, massKg);
        _elapsed = 0f;
        _searchIndex = 1;
        _hasCollided = false;
        _isPlaying = _samples != null && _samples.Count > 1;

        _origin = originPosition;
        Vector3 fwd = forwardDirection;
        fwd.y = 0f;
        _forwardDir = fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward;
        _leftDir = Vector3.Cross(_forwardDir, Vector3.up).normalized;

        if (rigidbody != null)
        {
            rigidbody.isKinematic = true;
        }

        ApplySample(_samples[0]);
    }

    void FixedUpdate()
    {
        if (!_isPlaying) return;

        if (_hasCollided)
        {
            EndFlight();
            return;
        }

        _elapsed += Time.fixedDeltaTime;

        FlightSample last = _samples[_samples.Count - 1];
        if (_elapsed >= last.time)
        {
            ApplySample(last);
            EndFlight();
            return;
        }

        ApplySample(Interpolate(_elapsed));
    }

    private FlightSample Interpolate(float time)
    {
        // _samples are evenly spaced (dt=0.01s) and time only moves forward each call,
        // so resuming the scan from the last index found is enough - no need to search from 0.
        int i = _searchIndex;
        while (i < _samples.Count - 1 && _samples[i].time < time) i++;
        _searchIndex = i;

        FlightSample a = _samples[i - 1];
        FlightSample b = _samples[i];
        float span = b.time - a.time;
        float t = span > 1e-6f ? (time - a.time) / span : 0f;

        return new FlightSample
        {
            time = time,
            pos = Vector3.Lerp(a.pos, b.pos, t),
            vel = Vector3.Lerp(a.vel, b.vel, t),
            ori = Vector3.Lerp(a.ori, b.ori, t)
        };
    }

    private void ApplySample(FlightSample s)
    {
        // Position/velocity: a plain change of basis (huckit x=forward,y=left,z=up -> world).
        // This is just re-expressing a vector in a different basis, so it's safe regardless
        // of engine handedness - it's what actually makes the flight path (and therefore the
        // turn/fade direction) correct.
        Vector3 worldOffset = (s.pos.x * _forwardDir + s.pos.y * _leftDir + s.pos.z * Vector3.up) * metersToSceneUnits;
        Vector3 worldVel = (s.vel.x * _forwardDir + s.vel.y * _leftDir + s.vel.z * Vector3.up) * metersToSceneUnits;
        _lastWorldVel = worldVel;

        if (rigidbody != null)
        {
            rigidbody.MovePosition(_origin + worldOffset);
            // NOTE: we used to also set rigidbody.linearVelocity here to keep it in sync
            // during the kinematic phase. As of Unity 2022.1, that's not just disallowed
            // (logs "Setting linear velocity of a kinematic body is not supported") - the
            // write is silently discarded even if you ignore the error, so a kinematic
            // Rigidbody's velocity just reads as 0 the whole time regardless. The actual
            // handoff of _lastWorldVel happens once in EndFlight(), right after the body
            // stops being kinematic, where setting velocity is fully supported again.
        }

        // Visual tilt only - cosmetic. Reuses the already-verified T_dg transform to get the
        // disc's nose and spin-axis directions in huckit space, then converts them with the
        // same safe basis change used above. If the disc looks like it's banking the wrong way,
        // this is the one spot to flip (e.g. swap the sign of noseAxisH.y or spinAxisH.y) -
        // it does not affect the flight path itself, which is computed independently above.
        Vector3 noseAxisH = AeroMath.Apply(AeroMath.T_dg(s.ori), new Vector3(1, 0, 0));
        Vector3 spinAxisH = AeroMath.Apply(AeroMath.T_dg(s.ori), new Vector3(0, 0, 1));
        Vector3 noseWorld = noseAxisH.x * _forwardDir + noseAxisH.y * _leftDir + noseAxisH.z * Vector3.up;
        Vector3 spinWorld = spinAxisH.x * _forwardDir + spinAxisH.y * _leftDir + spinAxisH.z * Vector3.up;

        if (rigidbody != null && noseWorld.sqrMagnitude > 1e-8f)
        {
            rigidbody.MoveRotation(Quaternion.LookRotation(noseWorld, spinWorld));
        }
    }

    private void EndFlight()
    {
        _isPlaying = false;
        if (rigidbody != null)
        {
            rigidbody.isKinematic = false;
            // Only supported once isKinematic is false - order matters here.
            rigidbody.linearVelocity = _lastWorldVel;
        }
    }

    private void OnCollisionEnter(Collision other)
    {
        _hasCollided = true;
    }
}