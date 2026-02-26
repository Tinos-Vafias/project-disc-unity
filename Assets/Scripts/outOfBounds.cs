using UnityEngine;

public class outOfBounds : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log("BoundsManager active.");
    }

    public void HandleInBounds(Collider other)
    {
        if (other.CompareTag("Disc"))
        {
            DiscRespawn disc = other.GetComponent<DiscRespawn>();
            if (disc != null)
            {
                disc.InBounds();
            }
        }
    }

    public void HandleOutOfBounds(Collider other)
    {
        if (other.CompareTag("Disc"))
        {
            DiscRespawn disc = other.GetComponent<DiscRespawn>();
            if (disc != null)
            {
                disc.OutOfBounds();
            }
        }
    }
}
