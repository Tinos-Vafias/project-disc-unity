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

    [Header("Power meter")]
    [Tooltip("0-1 fraction supplied by the power meter (or anything else) before Launch(). " +
             "1 = full preset power. Set via SetPower(). Defaults to 1 so a throw with no " +
             "power meter wired up at all still behaves exactly as before.")]
    [Range(0f, 1f)] public float powerScale = 1f;
    [Tooltip("Speed/spin fraction applied at powerScale = 0, so the weakest possible throw " +
             "still leaves the hand instead of just dropping straight down. Tune to taste.")]
    [Range(0f, 1f)] public float minPowerFraction = 0.35f;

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

    [Header("Level collision")]
    [Tooltip("Sweep each playback step against the scene's colliders so the disc stops when " +
             "the terrain rises into its path. Needed because HuckitSimulator integrates the " +
             "flight over flat ground at launch height and knows nothing about the level mesh.")]
    public bool collideWithLevel = true;
    [Tooltip("Which layers count as solid for that sweep. Everything by default; narrow it " +
             "to just the level's layer (see LevelCollision.layerName) if props or the " +
             "player ever need to be ignored.")]
    public LayerMask collisionMask = ~0;
    [Tooltip("Sweep thickness in scene units (feet). Roughly the disc's own half-width, so " +
             "it catches a ridge the disc's edge would clip. 0 sweeps an infinitely thin " +
             "line instead, which is faster but can slip through thin geometry corners.")]
    public float sweepRadius = 0.25f;
    [Tooltip("Let the sweep hit a mesh triangle from behind as well as in front. Unity's " +
             "casts ignore back faces by default, so a level exported with its normals " +
             "pointing the wrong way is invisible to them - the disc sails through a hill " +
             "that still collides normally once physics has it. Costs nothing to leave on.")]
    public bool sweepHitsBackfaces = true;
    [Tooltip("Gap left between the disc and the surface it landed on when physics takes " +
             "over, so the solver doesn't start the frame interpenetrating and kick the disc.")]
    public float landingSkinWidth = 0.02f;
    [Tooltip("Fraction of the impact's sideways speed lost on landing. 1 = the disc stops " +
             "dead where it hits; 0 = it keeps all of its skid.")]
    [Range(0f, 1f)] public float landingSlideDamping = 0.55f;
    [Tooltip("How much of the speed straight into the surface comes back out as a bounce. " +
             "Discs barely bounce on grass - keep this low or they hop down the fairway.")]
    [Range(0f, 1f)] public float landingBounce = 0.1f;
    [Tooltip("Switch the Rigidbody to continuous collision detection when physics takes " +
             "over. The disc prefab is set to Discrete, which steps the body forward in one " +
             "jump per frame and so can pass straight through the level's mesh at flight " +
             "speed instead of landing on it - the single most likely reason a disc still " +
             "falls through the ground.")]
    public bool continuousCollisionAfterFlight = true;
    [Tooltip("Log what each throw hit (or that it hit nothing) to the Console. On while " +
             "you're working out why a throw lands where it does; untick when done.")]
    public bool logLandings = true;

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
    private Vector3 _lastWorldPos;
    private bool _warnedAboutEmptyMask;

    // Reused by the per-step sweep so a throw doesn't allocate a hit array every physics
    // step. 8 is plenty: we only ever want the nearest hit out of the batch.
    private readonly RaycastHit[] _sweepHits = new RaycastHit[8];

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

    // Call this (from the power meter) before Launch() to scale how hard the throw is.
    // normalized01: 0 = weakest swing (see minPowerFraction), 1 = full preset power.
    public void SetPower(float normalized01)
    {
        powerScale = Mathf.Clamp01(normalized01);
    }

    // forwardDirection: the horizontal direction of the throw (e.g. playerObject.transform.forward).
    // originPosition: where the disc leaves the thrower's hand (e.g. the disc's transform.position at launch).
    public void BeginFlight(Vector3 forwardDirection, Vector3 originPosition)
    {
        var disc = useCustomStats
            ? SyntheticDiscBuilder.Build("Custom", customSpeed, customGlide, customTurn, customFade)
            : DiscAeroProfileFactory.Create(discType);

        ThrowPreset preset = shotType == ShotType.Putt ? puttThrow : driveThrow;

        // Power meter scales speed and spin together between minPowerFraction (weakest
        // swing) and 1 (full preset power) - a soft flick and a full-power rip both use the
        // same preset shape, just scaled. powerScale defaults to 1, so anything that never
        // calls SetPower() still throws at full power exactly as before.
        float appliedPower = Mathf.Lerp(minPowerFraction, 1f, powerScale);

        var throwP = new ThrowParams
        {
            speed = preset.speedMph * appliedPower * 0.44704f,
            spin = preset.spinRevPerSec * appliedPower * 2f * Mathf.PI,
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

    // Highest point of the simulated flight, in world space. Only meaningful right after
    // BeginFlight() has run, which is when _samples/_origin/_forwardDir/_leftDir are set.
    public Vector3 GetApexWorldPosition()
    {
        if (_samples == null || _samples.Count == 0) return _origin;

        FlightSample apex = _samples[0];
        for (int i = 1; i < _samples.Count; i++)
        {
            if (_samples[i].pos.z > apex.pos.z) apex = _samples[i];
        }

        return _origin + ToWorldVector(apex.pos);
    }

    // huckit -> world basis change (huckit x=forward, y=left, z=up), plus the meters->scene
    // units scale. A plain change of basis, so it is safe regardless of engine handedness,
    // and it is what makes the flight path (and therefore turn/fade direction) come out right.
    private Vector3 ToWorldVector(Vector3 huckitVector)
    {
        return (huckitVector.x * _forwardDir
                + huckitVector.y * _leftDir
                + huckitVector.z * Vector3.up) * metersToSceneUnits;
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
        bool isFinalSample = _elapsed >= last.time;
        FlightSample next = isFinalSample ? last : Interpolate(_elapsed);

        // The simulated path knows nothing about the level: HuckitSimulator integrates until
        // the disc drops back to launch height over flat ground, so terrain rising into the
        // path has to be caught here. It can't be caught by OnCollisionEnter below - during
        // playback the Rigidbody is kinematic, and Unity's collision action matrix reports
        // no collisions and sends no messages between a kinematic Rigidbody and a static
        // collider like the level's MeshCollider. So sweep the step ourselves.
        if (TrySweepStep(next, out RaycastHit hit, out Vector3 stopPosition))
        {
            LandOn(next, hit, stopPosition);
            return;
        }

        ApplySample(next);

        if (isFinalSample)
        {
            // Nothing was in the way for the whole flight, so the disc is wherever the
            // flat-ground simulation put it: at launch height above (or below) the real
            // terrain, with physics about to take over and drop it the rest of the way.
            if (logLandings)
            {
                Debug.Log("Disc flight finished without hitting anything, at " +
                          _lastWorldPos.ToString("0.0") + " (launch height above the " +
                          "throwing position). Physics drops it from here.", this);
                ReportWhatIsBelow();
            }
            EndFlight();
        }
    }

    // Diagnostic for a throw that sailed through the level: casts straight down from where
    // the flight ended, once with back faces ignored (how Unity casts by default) and once
    // with them hit. Front miss + back hit means the level's normals point the wrong way,
    // which is exactly the case casts skip and contacts do not.
    private void ReportWhatIsBelow()
    {
        int mask = ResolveCollisionMask();
        bool backfacesWere = Physics.queriesHitBackfaces;

        Physics.queriesHitBackfaces = false;
        bool frontHit = Physics.Raycast(_lastWorldPos, Vector3.down, out RaycastHit front,
                                        10000f, mask, QueryTriggerInteraction.Ignore);
        Physics.queriesHitBackfaces = true;
        bool backHit = Physics.Raycast(_lastWorldPos, Vector3.down, out RaycastHit back,
                                       10000f, mask, QueryTriggerInteraction.Ignore);
        Physics.queriesHitBackfaces = backfacesWere;

        if (frontHit)
        {
            Debug.Log("  below the disc: '" + front.collider.name + "' at " +
                      front.distance.ToString("0.0") + " units down.", this);
        }
        else if (backHit)
        {
            Debug.LogWarning("  below the disc: '" + back.collider.name + "' at " +
                             back.distance.ToString("0.0") + " units down, but only its " +
                             "BACK face. The level's normals point away from the play area, " +
                             "so casts skip it while contacts still work. Sweep Hits " +
                             "Backfaces works around it; the real fix is to flip the mesh " +
                             "normals in Blender and re-export.", this);
        }
        else
        {
            Debug.LogWarning("  nothing at all below the disc, on any layer - there is no " +
                             "collider under the flight path to land on.", this);
        }
    }

    // A LayerMask field that was never set in the Inspector serializes as 0 ("Nothing"),
    // which casts against no layers at all and so silently reports a clear path through the
    // whole level - the same symptom as having no collider. Since "sweep against nothing" is
    // never a useful setting (collideWithLevel is the off switch), an empty mask is treated
    // as every layer, loudly, once per disc.
    private int ResolveCollisionMask()
    {
        int mask = collisionMask.value;
        if (mask != 0) return mask;

        if (!_warnedAboutEmptyMask)
        {
            _warnedAboutEmptyMask = true;
            Debug.LogWarning("DiscFlightPlayer on " + name + ": Collision Mask was set to " +
                             "Nothing, so the in-flight sweep could not hit the level. " +
                             "Using every layer instead - set the mask on the disc prefab " +
                             "to silence this, or untick Collide With Level to turn the " +
                             "sweep off deliberately.", this);
        }
        return ~0;
    }

    // Casts from where the disc is now to where this step would put it, and reports the
    // nearest thing in the way.
    private bool TrySweepStep(FlightSample next, out RaycastHit hit, out Vector3 stopPosition)
    {
        hit = default;
        stopPosition = Vector3.zero;
        if (!collideWithLevel) return false;

        Vector3 from = _lastWorldPos;
        Vector3 to = _origin + ToWorldVector(next.pos);
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 1e-5f) return false;
        Vector3 direction = delta / distance;

        // QueryTriggerInteraction.Ignore: the volumes in Bound.prefab are triggers, and a
        // kinematic Rigidbody *does* still get OnTriggerEnter, so out-of-bounds detection
        // keeps working on its own - treating a trigger as solid here would wrongly end
        // the flight the moment the disc crossed one.
        int mask = ResolveCollisionMask();
        bool backfacesWere = Physics.queriesHitBackfaces;
        if (sweepHitsBackfaces) Physics.queriesHitBackfaces = true;

        int count = sweepRadius > 0f
            ? Physics.SphereCastNonAlloc(from, sweepRadius, direction, _sweepHits, distance,
                                         mask, QueryTriggerInteraction.Ignore)
            : Physics.RaycastNonAlloc(from, direction, _sweepHits, distance,
                                      mask, QueryTriggerInteraction.Ignore);

        // queriesHitBackfaces is a global, so it goes back the way it was found - anything
        // else in the project that raycasts (ThrowCamera, UI picking) keeps its own behaviour.
        Physics.queriesHitBackfaces = backfacesWere;

        bool found = false;
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit candidate = _sweepHits[i];
            if (candidate.collider == null) continue;

            // The disc's own colliders. Checked two ways because Throw/DiscFlightPlayer can
            // sit on a different GameObject than the collider: by attached Rigidbody first,
            // then by hierarchy for any collider without one.
            if (rigidbody != null && candidate.rigidbody == rigidbody) continue;
            if (candidate.collider.transform.IsChildOf(transform)) continue;

            // distance 0 means the sweep started already overlapping that collider (a throw
            // released inside geometry, or the disc resting against it). Honouring those
            // would end the flight on frame one, so let the disc push out instead.
            if (candidate.distance <= 0f) continue;

            if (candidate.distance < nearest)
            {
                nearest = candidate.distance;
                hit = candidate;
                found = true;
            }
        }

        if (!found) return false;

        // from + direction * distance is already the swept shape's centre at contact, so the
        // radius is accounted for; back off along the surface normal by the skin width.
        stopPosition = from + direction * nearest + hit.normal * landingSkinWidth;
        return true;
    }

    // Ends the flight against whatever the sweep hit, handing the disc to real physics with
    // the impact velocity split into a damped skid along the surface and a small bounce out
    // of it. From here it is an ordinary Rigidbody, so it rolls to a stop, Goal's
    // OnCollisionEnter can fire, and Throw.cs's "velocity under 0.1" check ends the throw.
    private void LandOn(FlightSample s, RaycastHit hit, Vector3 stopPosition)
    {
        if (rigidbody != null)
        {
            // Assigned directly rather than with MovePosition: MovePosition queues the move
            // for the next physics step, which EndFlight's switch out of kinematic would
            // discard. This is a few centimetres, so teleporting is fine.
            rigidbody.position = stopPosition;
        }
        _lastWorldPos = stopPosition;

        Vector3 impactVelocity = ToWorldVector(s.vel);
        Vector3 intoSurface = Vector3.Project(impactVelocity, hit.normal);
        Vector3 alongSurface = impactVelocity - intoSurface;
        _lastWorldVel = alongSurface * (1f - landingSlideDamping) - intoSurface * landingBounce;

        if (logLandings)
        {
            Debug.Log("Disc flight stopped by '" + hit.collider.name + "' at " +
                      hit.point.ToString("0.0") + " after " + _elapsed.ToString("0.00") +
                      "s, handing off at " + _lastWorldVel.magnitude.ToString("0.0") +
                      " units/s.", this);
        }

        EndFlight();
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
        // Position/velocity: see ToWorldVector for why this change of basis is the safe way
        // to get the simulated path into world space.
        Vector3 worldOffset = ToWorldVector(s.pos);
        _lastWorldVel = ToWorldVector(s.vel);
        _lastWorldPos = _origin + worldOffset;

        if (rigidbody != null)
        {
            rigidbody.MovePosition(_lastWorldPos);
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
            Quaternion flightOrientation = Quaternion.LookRotation(noseWorld, spinWorld);
            rigidbody.MoveRotation(flightOrientation * MeshCorrection);
        }
    }

    // disc_mk1's mesh is authored with its flat-face normal along local Z (thin local-Z
    // scale in the prefab) instead of Unity's usual local-Y-up convention that
    // Quaternion.LookRotation assumes. The prefab's own default m_LocalRotation bakes in
    // this exact -90 deg X correction (visually verified at rest in the editor) to fix
    // that - MoveRotation overwrites it every frame, so it has to be re-applied here too.
    // If disc_mk1's mesh is ever re-exported with the normal along Y, remove this.
    private static readonly Quaternion MeshCorrection = Quaternion.Euler(-90f, 0f, 0f);

    private void EndFlight()
    {
        _isPlaying = false;
        if (rigidbody != null)
        {
            rigidbody.isKinematic = false;

            // Discrete detection moves the body in one jump per physics step and only then
            // looks for overlaps, so a disc handed off at flight speed can step clean
            // through the level's mesh without ever registering a contact. Continuous
            // dynamic sweeps the gap instead. Set here rather than on the prefab so the
            // flight playback, which does its own sweeping, still runs cheaply.
            if (continuousCollisionAfterFlight)
            {
                rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            // Only supported once isKinematic is false - order matters here.
            rigidbody.linearVelocity = _lastWorldVel;
        }
    }

    private void OnCollisionEnter(Collision other)
    {
        _hasCollided = true;
    }
}