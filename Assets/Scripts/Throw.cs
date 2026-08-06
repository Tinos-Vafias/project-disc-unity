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
    public Camera discCamera;
    public Camera sceneCamera;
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
        GameObject sceneCamObj = GameObject.FindWithTag("MainCamera");
        if (sceneCamObj != null)
        {
            Debug.Log("Camera Found!");
            sceneCamera = sceneCamObj.GetComponent<Camera>();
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
            SwitchCamera(false);
            _hasSwitchedBack = true; // ensure switch only happens once
            Debug.Log("Switching camera");
            //Change slighty to make it look appealing lol
            if (playerObject != null)
            {
                playerObject.transform.position = new Vector3(disc.transform.position.x, disc.transform.position.y + 3.5f, disc.transform.position.z);
            }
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
        discFlightPlayer.BeginFlight(throwDirection, transform.position);

        _canLaunch = false;

        SwitchCamera(true);
    }

    void SwitchCamera(bool changeCamera)
    {
        if (changeCamera)
        {
            discCamera.enabled = true;
            sceneCamera.enabled = false;
            Debug.Log("Switched to disc camera.");
        }
        else
        {
            discCamera.enabled = false;
            sceneCamera.enabled = true;
            Debug.Log("Switched to scene camera.");
        }
    }

    private void OnCollisionEnter(Collision other)
    {
        Debug.Log("Collision");
        _hasCollided = true;
    }
}