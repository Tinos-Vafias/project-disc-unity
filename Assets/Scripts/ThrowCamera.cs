using UnityEngine;

/// Owns the two throw cameras: sceneCamera (near the tee, active at launch) and apexCamera
/// (placed near the projected peak of the flight, offset to the right), which takes over once
/// the disc is far enough from the player. Mid-flight both just rotate to keep the disc in
/// frame - neither one moves to chase it. Between throws, sceneCamera is held at its rest
/// pose behind the player, so walking to the next lie and turning to aim both carry it along.
/// Throw.cs calls BeginThrow()/EndThrow(); it doesn't touch cameras itself.
public class ThrowCamera : MonoBehaviour
{
    public Camera sceneCamera;
    public Camera apexCamera;
    public float switchDistance = 75f;
    public float apexRightOffset = 10f;
    

    private Transform _discTransform;
    private Vector3 _launchOrigin;
    private bool _switchedToApex;

    // The scene camera's rest pose, recorded once as an offset in the player's local space
    // so restoring it follows the player wherever they end up and whichever way they face.
    // Captured rather than hard-coded: reposition behindCamera in the editor and the shot
    // you set up there is the one restored after every throw, with no numbers to update.
    private Transform _player;
    private Vector3 _behindOffset;
    private Quaternion _behindRotation;
    private bool _hasRestPose;

    void Awake()
    {
        // Fallback only. This used to run unconditionally, which quietly replaced the
        // behindCamera wired up in the Inspector with whatever carries the MainCamera tag -
        // so every camera move below drove that object instead, and behindCamera (the one
        // actually on screen) never moved at all.
        if (sceneCamera == null)
        {
            GameObject sceneCamObj = GameObject.FindWithTag("MainCamera");
            if (sceneCamObj != null)
            {
                Debug.Log("No sceneCamera assigned - falling back to the MainCamera-tagged object.");
                sceneCamera = sceneCamObj.GetComponent<Camera>();
            }
        }
    }

    void Start()
    {
        CaptureRestPose();

        // The scene leaves every camera enabled, and apexCamera shares behindCamera's depth
        // of 0, so which one wins the first frame is otherwise down to render order. Settle
        // it here instead of waiting for the first BeginThrow() to disable the apex camera.
        if (apexCamera != null) apexCamera.enabled = false;
        if (sceneCamera != null) sceneCamera.enabled = true;
    }

    /// Record where the scene camera sits relative to the player before anyone has thrown.
    /// Start() (not Awake) on purpose: it runs after every Awake, so whatever sceneCamera
    /// finally points at is the camera whose rest pose is recorded - and so the one restored.
    private void CaptureRestPose()
    {
        if (sceneCamera == null) return;
        if (!ResolvePlayer()) return;

        // Rotation-only rather than InverseTransformPoint, so a scaled player rig cannot
        // stretch the camera's standoff distance.
        _behindOffset = Quaternion.Inverse(_player.rotation) * (sceneCamera.transform.position - _player.position);
        _behindRotation = Quaternion.Inverse(_player.rotation) * sceneCamera.transform.rotation;
        _hasRestPose = true;
    }

    /// Put the scene camera back to that rest pose, behind wherever the player is standing
    /// now. Only meaningful once the player has been moved to the new lie.
    public void ResetBehindPlayer()
    {
        if (!_hasRestPose || sceneCamera == null) return;
        if (!ResolvePlayer()) return;

        sceneCamera.transform.position = _player.position + _player.rotation * _behindOffset;
        sceneCamera.transform.rotation = _player.rotation * _behindRotation;
    }

    private bool ResolvePlayer()
    {
        if (_player != null) return true;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) _player = playerObj.transform;
        return _player != null;
    }

    void Update()
    {
        // Between throws, keep the scene camera parked in its rest pose relative to the
        // player every frame, so turning to aim swings the camera around with the player
        // instead of leaving it staring down the previous throwing line. throwDisc.cs (on
        // the Player prefab) rotates the player with the left/right arrows, and
        // behindCamera is a root object in the scene rather than a child of the Player, so
        // before this nothing moved it except EndThrow().
        if (_discTransform == null)
        {
            ResetBehindPlayer();
            return;
        }

        if (sceneCamera != null && sceneCamera.enabled)
        {
            sceneCamera.transform.LookAt(_discTransform.position);
        }
        if (apexCamera != null && apexCamera.enabled)
        {
            apexCamera.transform.LookAt(_discTransform.position);
        }

        if (!_switchedToApex && Vector3.Distance(_launchOrigin, _discTransform.position) >= switchDistance)
        {
            _switchedToApex = true;
            if (sceneCamera != null) sceneCamera.enabled = false;
            if (apexCamera != null) apexCamera.enabled = true;
            Debug.Log("Switched to apex camera.");
        }
    }
    
    /// Start tracking a newly launched disc from sceneCamera, and stage apexCamera to the
    /// right of the flight's projected apex for when the disc gets far enough away.
    public void BeginThrow(Transform disc, Vector3 launchOrigin, Vector3 throwDirection, Vector3 apexPosition)
    {

        _discTransform = disc;
        _launchOrigin = launchOrigin;
        _switchedToApex = false;

        if (apexCamera != null)
        {
            Vector3 right = Vector3.Cross(Vector3.up, throwDirection).normalized;
            apexCamera.transform.position = apexPosition + right * apexRightOffset;
            apexCamera.transform.position = Ground();
            apexCamera.transform.LookAt(disc.position);
            apexCamera.enabled = false;
        }
        if (sceneCamera != null)
        {
            sceneCamera.enabled = true;
        }

        Debug.Log("Tracking disc from scene camera.");
    }
    
    /// Stop tracking once the throw has settled; back to the scene camera for the next throw.
    public void EndThrow()
    {
        _discTransform = null;

        if (apexCamera != null) apexCamera.enabled = false;
        if (sceneCamera != null) sceneCamera.enabled = true;

        // _discTransform was nulled above, so Update() has stopped aiming the camera at the
        // disc and this pose is the one that sticks until the next throw.
        ResetBehindPlayer();

        Debug.Log("Switched to scene camera.");
    }

    public Vector3 Ground()
    {
        RaycastHit hit;
        if (Physics.Raycast(apexCamera.transform.position, Vector3.down, out hit))
        {
            float groundHeight = hit.point.y;
            apexCamera.transform.position = new Vector3(apexCamera.transform.position.x, groundHeight + 5.0f, apexCamera.transform.position.z);
        }
        return apexCamera.transform.position;
    }
}
