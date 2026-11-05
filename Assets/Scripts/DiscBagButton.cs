using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Lives on the row DiscBagUI creates once per owned disc (either an instance of the
// discButtonPrefab you assign, or the row DiscBagUI builds in code when you have not).
// Row layout: a Button with an Image (icon) and a TextMeshProUGUI (name) child.
public class DiscBagButton : MonoBehaviour
{
    public Image icon;
    public TextMeshProUGUI nameLabel;
    public Button button;
    public Image background;  // tinted to show which disc is currently selected

    // Which disc this row stands for, so DiscBagUI can find the selected row again on a
    // refresh without keeping a parallel list.
    public DiscDefinition Disc { get; private set; }

    public void Setup(DiscDefinition disc, Action onPicked)
    {
        Disc = disc;

        if (icon != null)
        {
            icon.sprite = disc.bagIcon;
            // An Image with no sprite draws as a solid white box, which reads as a bug next
            // to the discs that do have art - hide the slot until a bagIcon is assigned.
            icon.enabled = disc.bagIcon != null;
        }

        // displayName is blank on a freshly created Disc Definition asset; fall back to the
        // asset's own file name so a new disc is still identifiable in the bag.
        if (nameLabel != null)
        {
            nameLabel.text = string.IsNullOrWhiteSpace(disc.displayName) ? disc.name : disc.displayName;
        }

        if (button == null) button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPicked());
        }
    }

    public void SetSelected(bool selected, Color normalColor, Color selectedColor)
    {
        if (background != null)
        {
            background.color = selected ? selectedColor : normalColor;
        }
    }
}
