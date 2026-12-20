using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    [Header("Sliders")]
    [SerializeField] Slider masterSlider;   
    [SerializeField] Slider bgmSlider;     
    [SerializeField] Slider sfxSlider;     

    [Header("Value Texts")]
    [SerializeField] TMP_Text masterValueText;  
    [SerializeField] TMP_Text bgmValueText;    
    [SerializeField] TMP_Text sfxValueText;

    void Start()
    {
        masterSlider.onValueChanged.AddListener(OnMasterChanged);
        bgmSlider.onValueChanged.AddListener(OnBGMChanged);
        sfxSlider.onValueChanged.AddListener(OnSFXChanged);
    }
    void OnEnable()
    {
        masterSlider.value = SoundManager.Instance.MasterVolume;
        bgmSlider.value    = SoundManager.Instance.BGMVolume;
        sfxSlider.value    = SoundManager.Instance.SFXVolume;

        masterValueText.text = $"{masterSlider.value * 100:0}%";
        bgmValueText.text    = $"{bgmSlider.value * 100:0}%";
        sfxValueText.text    = $"{sfxSlider.value * 100:0}%";
    }

    void OnMasterChanged(float v)
    {
        SoundManager.Instance.SetMasterVolume(v);
        masterValueText.text = $"{v * 100:0}%";
    }
    void OnBGMChanged(float v)
    {
        SoundManager.Instance.SetBGMVolume(v);
        bgmValueText.text = $"{v * 100:0}%";
    }
    void OnSFXChanged(float v)
    {
        SoundManager.Instance.SetSFXVolume(v);
        sfxValueText.text = $"{v * 100:0}%";
    }
}
