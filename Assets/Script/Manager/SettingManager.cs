using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using System.Collections.Generic;

public struct resolutionData
{
    public int width;
    public int height;
}

public class SettingManager : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;
    //사운드
    float masterVolume;
    float SFXVolume;
    float BGMVolume;

    //화면
    int fullScreen;
    public TMP_Dropdown resDropdown;//텍스트 매시 프로 기능
    public Resolution[] resolutions;

    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider SFXSlider;

    
    private void Start()
    {
        //해상도 옵션 설정
        resolutions = Screen.resolutions;
        resDropdown.ClearOptions();

        List<string> options = new List<string>();
        int currentResIndex = 0;
        for (int i = 0; i < resolutions.Length; i++)
        {
            // "1920 x 1080" 형식의 문자열 생성
            string option = resolutions[i].width + " x " + resolutions[i].height;
            options.Add(option);

            // 현재 적용된 해상도 찾기
            if (resolutions[i].width == Screen.currentResolution.width &&
                resolutions[i].height == Screen.currentResolution.height)
            {
                currentResIndex = i;
            }
        }
        resDropdown.AddOptions(options);
        resDropdown.value = currentResIndex;
        resDropdown.RefreshShownValue();
    }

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
    public void SetResolution(int index)
    {
        Resolution res = resolutions[index];
        // 가로, 세로, 전체화면 모드(FullScreenMode) 설정
        switch(fullScreen)
        {
            case 0:
                Screen.SetResolution(res.width, res.height, FullScreenMode.ExclusiveFullScreen);
                Debug.Log("전체 화면 모드로 전환");
                break;
            case 1:
                Screen.SetResolution(res.width, res.height, FullScreenMode.FullScreenWindow);
                Debug.Log("테두리 없는 창 모드로 전환");
                break;
            case 2:
                Screen.SetResolution(res.width, res.height, FullScreenMode.Windowed);
                Debug.Log("창 모드로 전환");
                break;
        }
    }

}
