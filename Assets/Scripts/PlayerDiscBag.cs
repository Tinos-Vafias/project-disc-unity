using System.Collections.Generic;
using UnityEngine;

// The discs the player owns, plus which one is currently in hand. Read by discSpawn at
// spawn time and displayed/changed by DiscBagUI.
public class PlayerDiscBag : MonoBehaviour
{
    public List<DiscDefinition> ownedDiscs = new List<DiscDefinition>();

    public int selectedIndex = 0;

    public DiscDefinition selectedDisc =>
        (ownedDiscs.Count > 0 && selectedIndex >= 0 && selectedIndex < ownedDiscs.Count)
        ? ownedDiscs[selectedIndex]
        : null;

    public void Select(DiscDefinition disc)
    {
        if (disc == null) return;

        int i = ownedDiscs.IndexOf(disc);
        if (i >= 0)
        {
            selectedIndex = i;
        }
    }
}
