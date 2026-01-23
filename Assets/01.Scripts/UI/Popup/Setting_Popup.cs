using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static Define;

public class Setting_Popup : UI_Popup
{
    enum Buttons
    {
        BG,
        VolumeBtn,
        LanguageBtn,
        WindowModeBtn
    }

    enum Dropdowns
    {
        ResolutionDropdown
    }

    enum Images
    {
        TouchGuard,
        WindowModeCheck
    }

    enum Texts
    {
        OnText,
        OffText
    }


    private readonly Vector2Int[] resolutions = new Vector2Int[]
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440),
        new Vector2Int(3840, 2160)
    };

    private int currentResolutionIndex = 1; // 기본 1920x1080
    private bool isFullScreen = true;

    public override void Init()
    {
        base.Init();

        OpenAnimation(() =>
        {
            GetImage(Images.TouchGuard).gameObject.SetActive(false);
        });

        GetButton(Buttons.VolumeBtn).GetComponent<Image>().sprite = Managers.LocalData.Volume ? Managers.Resource.Load<Sprite>("UI/On_Btn") : Managers.Resource.Load<Sprite>("UI/Off_Btn");
        GetTextMesh(Texts.OnText).gameObject.SetActive(Managers.LocalData.Volume);
        GetTextMesh(Texts.OffText).gameObject.SetActive(!Managers.LocalData.Volume);

        // 현재 설정 불러오기
        LoadCurrentSettings();
        SetupResolutionDropdown();
        UpdateWindowModeCheck();
    }

    public override void FirstSetting()
    {
        base.FirstSetting();

        Bind<Button>(typeof(Buttons));
        Bind<Image>(typeof(Images));
        Bind<TextMeshProUGUI>(typeof(Texts));
        Bind<TMP_Dropdown>(typeof(Dropdowns));

        GetButton(Buttons.BG).AddButtonEvent(() =>
        {
            GetImage(Images.TouchGuard).gameObject.SetActive(true);
            ClosePop(gameObject.FindRecursive("Panel").transform);
        }, false);

        GetButton(Buttons.VolumeBtn).AddButtonEvent(() =>
        {
            Managers.LocalData.Volume = !Managers.LocalData.Volume;

            GetButton(Buttons.VolumeBtn).GetComponent<Image>().sprite = Managers.LocalData.Volume ? Managers.Resource.Load<Sprite>("UI/On_Btn") : Managers.Resource.Load<Sprite>("UI/Off_Btn");

            GetTextMesh(Texts.OnText).gameObject.SetActive(Managers.LocalData.Volume);
            GetTextMesh(Texts.OffText).gameObject.SetActive(!Managers.LocalData.Volume);
        });

        GetButton(Buttons.LanguageBtn).AddButtonEvent(() =>
        {
            Managers.UI.ShowPopupUI<Language_Popup>();
        });

        Get<TMP_Dropdown>(Dropdowns.ResolutionDropdown).onValueChanged.AddListener((index) =>
        {
            currentResolutionIndex = index;
            ApplyResolution();
        });

        GetButton(Buttons.WindowModeBtn).AddButtonEvent(() =>
        {
            isFullScreen = !isFullScreen;
            Screen.fullScreen = isFullScreen;
            UpdateWindowModeCheck();
        });
    }

    private void LoadCurrentSettings()
    {
        isFullScreen = Screen.fullScreen;
        
        // 현재 해상도와 가장 가까운 인덱스 찾기
        Vector2Int currentRes = new Vector2Int(Screen.width, Screen.height);
        for (int i = 0; i < resolutions.Length; i++)
        {
            if (resolutions[i] == currentRes)
            {
                currentResolutionIndex = i;
                break;
            }
        }
    }

    private void SetupResolutionDropdown()
    {
        var dropdown = Get<TMP_Dropdown>(Dropdowns.ResolutionDropdown);
        dropdown.ClearOptions();

        List<string> options = new List<string>();
        foreach (var res in resolutions)
        {
            options.Add($"{res.x} x {res.y}");
        }

        dropdown.AddOptions(options);
        dropdown.value = currentResolutionIndex;
        dropdown.RefreshShownValue();
    }

    private void ApplyResolution()
    {
        Vector2Int resolution = resolutions[currentResolutionIndex];
        Screen.SetResolution(resolution.x, resolution.y, isFullScreen);
    }

    private void UpdateWindowModeCheck()
    {
        GetImage(Images.WindowModeCheck).gameObject.SetActive(isFullScreen);
    }
}
