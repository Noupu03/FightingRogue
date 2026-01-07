using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

public class SettingManager : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;

    float MasterVolume;
    float SFXVolume;
    float BGMVolume;

    //풀스크린
    int[] fullScreen;

    //해상도
    int[] resolution;

    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider SFXSlider;

    //화면 비율


    public void SetMasterVolume()
    {
        float volume = masterSlider.value;
        // 슬라이더 값이 0일 때 -80dB가 되도록 처리
        if (volume <= 0.0001f) audioMixer.SetFloat("Master_Vol", -80f);
        else audioMixer.SetFloat("Master_Vol", Mathf.Log10(volume) * 20);
    }
    public void SetBGMVolume()
    {
        float volume = bgmSlider.value;
        if (volume <= 0.0001f) audioMixer.SetFloat("BGM_Vol", -80f);
        else audioMixer.SetFloat("BGM_Vol", Mathf.Log10(volume) * 20);
    }
    public void SetSFXVolume()
    {
        float volume = bgmSlider.value;
        if (volume <= 0.0001f) audioMixer.SetFloat("BGM_Vol", -80f);
        else audioMixer.SetFloat("BGM_Vol", Mathf.Log10(volume) * 20);
    }
}
