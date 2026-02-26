using UnityEngine;

public class boundsTrigger : MonoBehaviour
{
    public enum TriggerType { Enter, Exit }
    public TriggerType triggerType;

    private outOfBounds boundsManager;

    void Start()
    {
        boundsManager = GetComponentInParent<outOfBounds>();
        if (boundsManager == null)
        {
            Debug.LogError("BoundsTriggerRelay: No BoundsManager found in parent!");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggerType == TriggerType.Enter)
        {
            Debug.Log("In bounds hit");
            boundsManager?.HandleInBounds(other);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (triggerType == TriggerType.Exit)
        {
            Debug.Log("Out bounds hit");
            boundsManager?.HandleOutOfBounds(other);
        }
    }
}

