using System.Collections;
using UnityEngine;

public class DiscRespawn : MonoBehaviour
{
    [Header("Respawn Settings")]
    public Transform spawnLocation;        // Where the disc respawns
    public float respawnDelay = 5f;        // Time to wait before respawning

    private Coroutine respawnCoroutine;    // Handle for the coroutine
    private bool hasTriggeredOutOfBounds = false;

    private void Start()
    {
        // Optional: If no spawn point is assigned, use current location
        if (spawnLocation == null)
        {
            GameObject fallbackSpawn = new GameObject("DiscSpawnLocation");
            fallbackSpawn.transform.position = transform.position;
            spawnLocation = fallbackSpawn.transform;
        }
    }


    /// Called by the Bounds when the disc exits the play area.
    /// Starts a respawn countdown if not already running
    public void OutOfBounds()
    {
        if (hasTriggeredOutOfBounds)
            return;

        hasTriggeredOutOfBounds = true;
        respawnCoroutine = StartCoroutine(RespawnAfterDelay());
        Debug.Log("Disc went out of bounds. Respawn countdown started.");
    }


    /// Called by the Bounds when the disc comes back in bounds.
    /// Cancels the respawn if it hasn't occurred yet.

    public void InBounds()
    {
        if (respawnCoroutine != null)
        {
            StopCoroutine(respawnCoroutine);
            respawnCoroutine = null;
            Debug.Log("Disc returned in bounds. Respawn cancelled.");
        }

        hasTriggeredOutOfBounds = false;
    }


    /// Waits for a delay and then resets the disc to its spawn location.

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelay);
        Respawn();
    }


    /// Teleports the disc to the spawn location.
    private void Respawn()
    {
        transform.position = spawnLocation.position;
        hasTriggeredOutOfBounds = false;
        Debug.Log("Disc has respawned.");
    }
}
