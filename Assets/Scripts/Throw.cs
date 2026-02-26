using System;
using UnityEngine;
using UnityEngine.Serialization;

public class Throw : MonoBehaviour
{
    //Initializing variables
    private int _speedStat;
    private int _glideStat;
    private int _turnStat;
    private int _fadeStat;
    private bool _canLaunch;
    private bool _addFade;
    public bool _isFlying;
    private bool _isleftRight;
    private int _leftRight = 1;
    private float _turnImpulse = 2.75f;
    private float _fadeImpulse = 2.75f;
    private float _turnTilt;
    private float _fadeTilt;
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
            _timeSinceLaunch += Time.deltaTime;
            if (rigidbody.linearVelocity.magnitude < 0.1f && _timeSinceLaunch > 0.2f)
            {
                _isFlying = false;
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
            playerObject.transform.position = new Vector3(disc.transform.position.x, disc.transform.position.y + 3.5f, disc.transform.position.z);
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
        

         //Adding flying mechanics over from the blueprint
         if (_addFade && _isFlying && !_hasCollided)
         {
             //Debug.Log(rigidbody.linearVelocity);
             Vector3 horizontalVelocity = new Vector3(rigidbody.linearVelocity.x, 0f, rigidbody.linearVelocity.z);
             float horizontalSpeed = horizontalVelocity.magnitude;
             
             Vector3 right = Vector3.ProjectOnPlane(disc.transform.right, Vector3.up).normalized;

             if (horizontalSpeed >= 94.5f) // Adjusted threshold
             {
                 if (horizontalSpeed < 0.1f) 
                     return;
                 if (right.sqrMagnitude > 0.001f)
                 {
                     Debug.Log("Adding Turn " + horizontalSpeed);
                     Vector3 finalTurnImpulse = -right * (_turnImpulse * _leftRight);
                     rigidbody.AddForce(finalTurnImpulse, ForceMode.Force);
                 }
             
             }
             else if (horizontalSpeed <= 93.5f)
             {
                 if (horizontalSpeed < 0.1f) 
                     return;
                 Debug.Log("Applying Fade " + horizontalSpeed);
                 Vector3 finalFadeImpulse = right * (_fadeImpulse * _leftRight); // opposite direction
                 rigidbody.AddForce(finalFadeImpulse, ForceMode.Force);
                 
             }
        }
    }
    
    public void Launch()
    {
        Debug.Log("Launching");
        hasLaunched = true;
        
        rigidbody.isKinematic = false; // Enable physics
        
        Vector3 forward = playerObject.transform.forward; // Get character's forward direction

        // Add later - Modify this initial impulse in tandem with speed and glide stats
        Vector3 impulse = forward.normalized * 100f + Vector3.up * 20f; // forward + upward impulse
        //In the original blueprint, there also seems to be one impulse for teh intial speed, 
        // and one for the glide - experiment with these
        
        rigidbody.AddForce(impulse, ForceMode.Impulse);
        
        _canLaunch = false;
        _addFade = true;
        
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
