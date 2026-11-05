using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public class powerMeter : MonoBehaviour
{
    public discSpawn spawn;
    public GameObject meter;
    public Slider slider;
    public float speed = 1f;

    private bool increasing = true;
    private bool isOscillating = true; // Controls whether the slider is moving

    private void OnEnable()
    {
        // discSpawn.GetPower() re-activates this object before every throw. Without this
        // reset, isOscillating is left false from the previous throw (see Update below) and
        // the slider just sits still the next time the meter is shown.
        isOscillating = true;
        increasing = true;
        if (slider != null)
        {
            slider.value = slider.minValue;
        }
    }

    void Update()
    {
        // Lock in the power and throw on space or left click. A click that lands on a UI
        // element is that element's (opening the bag, picking a disc, pausing) - without
        // this check the same press would also lock power in and throw the disc.
        bool clickedThrow = Input.GetMouseButtonDown(0) && !IsPointerOverUI();
        if (Input.GetKeyDown(KeyCode.Space) || clickedThrow)
        {
            isOscillating = false;
            float normalizedPower = GetNormalizedPower();
            Debug.Log("Power: " + normalizedPower);
            spawn.SpawnDisc(normalizedPower);
        }

        if (!isOscillating || slider == null)
            return;

        float delta = speed * Time.deltaTime;

        if (increasing)
        {
            slider.value += delta;
            if (slider.value >= slider.maxValue)
            {
                slider.value = slider.maxValue;
                increasing = false;
            }
        }
        else
        {
            slider.value -= delta;
            if (slider.value <= slider.minValue)
            {
                slider.value = slider.minValue;
                increasing = true;
            }
        }
    }

    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    /// Raw slider value, unchanged - kept in case anything else still reads it directly.
    public float GetSliderValue()
    {
        float val = slider != null ? slider.value : 0f;
        meter.SetActive(false);
        return val;
    }

    /// 0-1 fraction of where the slider sits between min and max - this is what
    /// DiscFlightPlayer.SetPower() actually wants, regardless of the slider's own numeric range.
    public float GetNormalizedPower()
    {
        float t = slider != null ? Mathf.InverseLerp(slider.minValue, slider.maxValue, slider.value) : 1f;
        meter.SetActive(false);
        return t;
    }
}