using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioSlider : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private string exposedParameterName = "musicVolume";
    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }
    public void SetVolume()
    {
        audioMixer.SetFloat(exposedParameterName, slider.value);
    }
}
