using UnityEngine;
using UnityEngine.UI;
public class discSpawn : MonoBehaviour
{
    public GameObject powerMeter;
    public powerMeter power;
    public GameObject disc;
    private GameObject playerObject;
    private Throw throwScript;

    // Which shot a UI button (or anything else) has selected for the NEXT throw. The disc
    // itself doesn't exist until SpawnDisc() runs, so this has to live here rather than on
    // DiscFlightPlayer directly - a UI Button's OnClick() can only be wired in the Inspector
    // to a scene object that exists at edit time, and discSpawn is the persistent one.
    public ShotType selectedShotType = ShotType.Drive;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            Debug.Log("Player Found!");
        }
       
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void GetPower()
    {
        powerMeter.SetActive(true);
    }

    // Parameterless on purpose - Button.onClick's Inspector dropdown only lets you pick
    // methods that take no arguments (or a handful of built-in types like int/float/bool),
    // not a custom enum like ShotType, so these are what the two buttons actually call.
    public void SelectDriveShot()
    {
        selectedShotType = ShotType.Drive;
    }

    public void SelectPuttShot()
    {
        selectedShotType = ShotType.Putt;
    }

    public void SpawnDisc()
    {
        GameObject spawnedDisc = Instantiate(disc, playerObject.transform.position, Quaternion.identity);
        Throw throwScript = spawnedDisc.GetComponentInChildren<Throw>();
        if (throwScript != null)
        {
            if (throwScript.discFlightPlayer != null)
            {
                throwScript.discFlightPlayer.SetShotType(selectedShotType);
            }
            throwScript.Launch();
            throwScript._isFlying = true;
            throwScript._hasSwitchedBack = false; // reset switch when launching again
            throwScript._timeSinceLaunch = 0f; // reset timer
        }
        else
        {
            Debug.LogError("Throw component not found on spawned disc!");
        }
    }
    
}