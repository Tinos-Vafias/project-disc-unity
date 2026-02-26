using UnityEngine;
using UnityEngine.UI;
public class powerMeter : MonoBehaviour
{
    public discSpawn spawn;
    public GameObject meter;
    public Slider slider;
    public float speed = 1f;

    private bool increasing = true;
    private bool isOscillating = true; // Controls whether the slider is moving
    private float powerm; 
    void Update()
    {
        // Toggle movement on space or left click
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            isOscillating = !isOscillating;
            powerm = GetSliderValue();
            Debug.Log(powerm);
            spawn.SpawnDisc();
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
    public float GetSliderValue()
    {
        float val = slider != null ? slider.value : 0f;
        meter.SetActive(false);
        return val;
    }
}
