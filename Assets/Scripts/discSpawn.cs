using UnityEngine;
using UnityEngine.UI;
public class discSpawn : MonoBehaviour
{
    public GameObject powerMeter;
    public powerMeter power;
    public GameObject disc;
    private GameObject playerObject;
    private Throw throwScript;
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
    
    
    public void SpawnDisc()
    {
        GameObject spawnedDisc = Instantiate(disc, playerObject.transform.position, Quaternion.identity);
        Throw throwScript = spawnedDisc.GetComponentInChildren<Throw>();
        if (throwScript != null)
        {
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
