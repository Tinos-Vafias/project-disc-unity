using UnityEngine;

public enum DiscClass { Putter, Midrange, Driver }

// One asset per disc mold/plastic the player can own. Lives in the Project window as a
// .asset file (right-click > Create > Discs > Disc Definition), not in a scene - the same
// asset can be referenced from the player's bag, a shop, a future CSV import, etc.
[CreateAssetMenu(fileName = "New Disc", menuName = "Discs/Disc Definition")]
public class DiscDefinition : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Stable key - use this for save data, not the asset name (which can change).")]
    public string discId;
    public string displayName;
    public DiscClass discClass = DiscClass.Midrange;

    [Header("Flight stats")]
    [Tooltip("If checked, Custom Speed/Glide/Turn/Fade below drive the flight (via SyntheticDiscBuilder). " +
             "If unchecked, Disc Type below picks one of the real wind-tunnel profiles in DiscPresetData.")]
    public bool useCustomStats = false;
    public DiscType discType = DiscType.Aviar;
    [Range(1f, 15f)] public float customSpeed = 5f;
    [Range(1f, 7f)] public float customGlide = 4f;
    [Range(-5f, 1f)] public float customTurn = 0f;
    [Range(0f, 5f)] public float customFade = 2f;
    [Range(130f, 200f)] public float massGrams = 175f;

    [Header("Look")]
    public Material plasticMaterial;   // swapped onto the spawned disc's MeshRenderer
    public Sprite bagIcon;             // shown on the disc's button in DiscBagUI
}