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

    // The player's bag, assigned in the Inspector (it rides on the ThrowCanvas Bag button).
    // bag.selectedDisc is read once, at spawn time, the same way selectedShotType is - the
    // disc GameObject does not exist until SpawnDisc() runs, so there is nothing to push
    // the choice onto earlier. DiscBagUI writes the selection; this only reads it.
    public PlayerDiscBag bag;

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

    // normalizedPower: 0-1, from powerMeter.GetNormalizedPower(). Defaults to 1 (full power)
    // so anything still calling this with no argument throws exactly as before.
    public void SpawnDisc(float normalizedPower = 1f)
    {
        GameObject spawnedDisc = Instantiate(disc, playerObject.transform.position, disc.transform.rotation);
        Throw throwScript = spawnedDisc.GetComponentInChildren<Throw>();
        if (throwScript != null)
        {
            if (throwScript.discFlightPlayer != null)
            {
                // Bag disc first: Launch() below calls BeginFlight(), which reads
                // useCustomStats/discType/customSpeed.../massGrams to build the aero profile
                // for this flight. Applying the definition afterwards would simulate the
                // throw with the previous disc's numbers.
                DiscDefinition selected = bag != null ? bag.selectedDisc : null;
                if (selected != null)
                {
                    ApplyDiscDefinition(spawnedDisc, throwScript, selected);
                }

                throwScript.discFlightPlayer.SetShotType(selectedShotType);
                throwScript.discFlightPlayer.SetPower(normalizedPower);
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
    
    private void ApplyDiscDefinition(GameObject spawnedDisc, Throw throwScript, DiscDefinition def)
    {
        DiscFlightPlayer fp = throwScript.discFlightPlayer;
        if (fp == null) return;

        fp.useCustomStats = def.useCustomStats;
        fp.discType = def.discType;
        fp.customSpeed = def.customSpeed;
        fp.customGlide = def.customGlide;
        fp.customTurn = def.customTurn;
        fp.customFade = def.customFade;
        fp.massGrams = def.massGrams;
 
        if (def.plasticMaterial != null)
        {
            // Searched from spawnedDisc's root rather than throwScript's own GameObject,
            // since Throw can live on a child of the disc root (SpawnDisc() above finds it
            // via GetComponentInChildren) while the renderer might be a sibling elsewhere
            // in the hierarchy.
            MeshRenderer renderer = spawnedDisc.GetComponentInChildren<MeshRenderer>();
            if (renderer != null)
            {
                renderer.material = def.plasticMaterial;
            }
        }
    }
}