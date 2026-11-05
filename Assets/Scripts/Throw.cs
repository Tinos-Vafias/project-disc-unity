using System;
using UnityEngine;
using UnityEngine.Serialization;

public class Throw : MonoBehaviour
{
    //Initializing variables
    private bool _canLaunch;
    public bool _isFlying;
    private bool _changeCamera;
    private bool _hasCollided;

    private bool hasLaunched = false;

    public Rigidbody rigidbody;

    // Owns the scene/apex throw cameras and switching between them. Resolved in Awake()
    // the same way discFlightPlayer is, and lives in the scene (see ThrowCamera).
    public ThrowCamera throwCamera;
    public bool _hasSwitchedBack;
    public float _timeSinceLaunch = 0f;
    public GameObject playerObject; // Assign in the Inspector
    private GameObject disc;
    public Canvas throwUI;
    private GameInfo gameInfo;

    // Runs the huckit aerodynamic simulation and plays the resulting flight path back
    // against `rigidbody`. Assign the same GameObject/Rigidbody as Throw's own `rigidbody`.
    public DiscFlightPlayer discFlightPlayer;

    void Awake()
    {
        _hasCollided = false;

        // FindFirstObjectByType rather than the FindObjectOfType used below: it's the
        // non-deprecated call in Unity 6, and FindObjectsInactive.Include means we still
        // find it if its GameObject was left inactive in the scene.
        if (throwCamera == null)
        {
            throwCamera = FindFirstObjectByType<ThrowCamera>(FindObjectsInactive.Include);
        }
        if (throwCamera == null)
        {
            Debug.LogWarning("No ThrowCamera in the scene - camera switching won't happen " +
                             "for this throw. Add a ThrowCamera component to the scene.");
        }

        playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            Debug.Log("Player Found!");
        }

        disc = gameObject;

        // The prefab that discSpawn instantiates doesn't always have this wired in the
        // Inspector, so resolve it here instead of blowing up in Launch().
        if (discFlightPlayer == null)
        {
            discFlightPlayer = GetComponent<DiscFlightPlayer>() ?? GetComponentInChildren<DiscFlightPlayer>();
        }
        if (discFlightPlayer == null)
        {
            Debug.LogWarning("No DiscFlightPlayer assigned on " + name +
                             " - adding one with default flight settings. Add it to the disc prefab to tune it.");
            discFlightPlayer = gameObject.AddComponent<DiscFlightPlayer>();
        }
        if (discFlightPlayer.rigidbody == null)
        {
            discFlightPlayer.rigidbody = rigidbody != null ? rigidbody : GetComponent<Rigidbody>();
        }
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // if (rigidbody != null)
        // {
        //     rigidbody.isKinematic = true; // Disable physics on start
        // }
        //
        throwUI = FindObjectOfType<Canvas>();
        if (throwUI == null)
        {
            Debug.LogWarning("No Canvas found in the scene!");
        }
        
        gameInfo = FindObjectOfType<GameInfo>();
    }

    // Update is called once per frame
    void Update()
    {

        if (_isFlying)
        {
            // While discFlightPlayer is actively playing back the simulated flight, the
            // Rigidbody is kinematic, and Unity always reports a kinematic body's
            // linearVelocity as 0 (it isn't tracked, and can't be set - see
            // DiscFlightPlayer.ApplySample). Checking velocity before that hand-off would
            // read 0 from frame one and end the throw ~0.2s after launch. Only start this
            // "has it settled" check once discFlightPlayer has switched back to normal
            // physics and the velocity it reports is actually real.
            bool readyToCheckVelocity = discFlightPlayer == null || !discFlightPlayer.IsFlying;
            if (readyToCheckVelocity)
            {
                _timeSinceLaunch += Time.deltaTime;
                if (rigidbody.linearVelocity.magnitude < 0.1f && _timeSinceLaunch > 0.2f)
                {
                    _isFlying = false;
                }
            }
        }
        

        //Putting this condition block on top b/c player needs to be modified
        // before updating the UI (DUH!)
        if (!_isFlying && !_hasSwitchedBack && hasLaunched)
        {
            _hasSwitchedBack = true; // ensure switch only happens once
            Debug.Log("Switching camera");
            //Change slighty to make it look appealing lol
            if (playerObject != null)
            {
                playerObject.transform.position = new Vector3(disc.transform.position.x, disc.transform.position.y + 3.5f, disc.transform.position.z);
            }

            // After the move, not before: EndThrow() puts the scene camera back behind the
            // player, so it has to read the lie the player just walked to rather than the
            // one they threw from.
            throwCamera?.EndThrow();
            
            Destroy(disc);
        }
        
        // UI Enable/Disable logic
        if (_isFlying && throwUI.enabled)
        {
            throwUI.enabled = false;
        }
        else if (!_isFlying && !throwUI.enabled)
        {
            
            if (gameInfo != null)
            {
                Goal goal = gameInfo.tempGoal.GetComponent<Goal>();
                if (goal != null)
                {
                    float feet = goal.GetDistance();
                    gameInfo.UpdateFeet(feet); 
                }

                gameInfo.IncrementThrow();     
                gameInfo.RefreshUI();             
            }
            throwUI.enabled = true;
        }

        // Flight physics (aerodynamic lift/drag/turn/fade) now live entirely in
        // DiscFlightPlayer, which was started from Launch() below and drives
        // `rigidbody` itself every FixedUpdate. Nothing else needed here.
    }
    
    public void Launch()
    {
        Debug.Log("Launching");
        hasLaunched = true;

        // DiscFlightPlayer runs the full huckit flight simulation and plays it back
        // against `rigidbody` (including switching it to/from kinematic as needed),
        // replacing the old fixed impulse + threshold-based turn/fade force.
        // Fall back to the disc's own facing if no "Player"-tagged object exists.
        Vector3 throwDirection = playerObject != null ? playerObject.transform.forward : transform.forward;
        Vector3 launchOrigin = playerObject.transform.position;
        discFlightPlayer.BeginFlight(throwDirection, launchOrigin);

        _canLaunch = false;

        // Stage the apex camera against the flight this throw just simulated, and start
        // tracking the disc from the scene camera.
        Vector3 apexPosition = discFlightPlayer.GetApexWorldPosition();
        throwCamera?.BeginThrow(transform, launchOrigin, throwDirection, apexPosition);
    }

    private void OnCollisionEnter(Collision other)
    {
        Debug.Log("Collision");
        _hasCollided = true;
    }
}