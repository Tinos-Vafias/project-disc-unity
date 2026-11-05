using UnityEngine;

// Sits on the ThrowCanvas Bag button and is the target of its OnClick().
//
// The bag panel itself is inactive whenever it is closed, so it makes a poor OnClick target:
// this component is always active, and forwards the press to the panel. It also means the
// button keeps working if the panel is renamed, restyled, or swapped for a different one -
// bagPanel resolves itself when left unassigned.
public class DiscBagOpener : MonoBehaviour
{
    public DiscBagUI bagPanel;

    public void Toggle()
    {
        if (Resolve()) bagPanel.Toggle();
    }

    public void Open()
    {
        if (Resolve()) bagPanel.Open();
    }

    public void Close()
    {
        if (Resolve()) bagPanel.Close();
    }

    private bool Resolve()
    {
        // FindObjectsInactive.Include matters here: a closed panel is an inactive
        // GameObject, which the default search would skip.
        if (bagPanel == null)
        {
            bagPanel = FindFirstObjectByType<DiscBagUI>(FindObjectsInactive.Include);
        }

        if (bagPanel == null)
        {
            Debug.LogWarning("DiscBagOpener: no DiscBagUI in the scene - the Bag button does nothing.", this);
            return false;
        }

        return true;
    }
}
