using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SelectQ_Popup : UI_Popup
{
    enum Buttons
    {
        BGExitBtn,
        YesBtn,
        NoBtn,
    }

    enum Images
    {
        TouchGuard
    }

    enum Texts
    {
        Text
    }

    public override void Init()
    {
        base.Init();

        OpenAnimation(() =>
        {
            GetImage(Images.TouchGuard).gameObject.SetActive(false);
        });
    }

    public override void FirstSetting()
    {
        base.FirstSetting();

        Bind<Button>(typeof(Buttons));
        Bind<Image>(typeof(Images));
        Bind<TextMeshProUGUI>(typeof(Texts));

        GetButton(Buttons.BGExitBtn).AddButtonEvent(() =>
        {
            GetImage(Images.TouchGuard).gameObject.SetActive(true);
            ClosePop(gameObject.FindRecursive("Panel").transform);
        }, false);
    }

    public void Setting(System.Action onClickYes, System.Action onClickNo, string textKey)
    {
        GetTextMesh(Texts.Text).text = Managers.Localize.GetText(textKey);
        GetButton(Buttons.YesBtn).AddButtonEvent(() =>
        {
            onClickYes?.Invoke();
            GetImage(Images.TouchGuard).gameObject.SetActive(true);
            ClosePop(gameObject.FindRecursive("Panel").transform);
        });

        GetButton(Buttons.NoBtn).AddButtonEvent(() =>
        {
            onClickNo?.Invoke();
            GetImage(Images.TouchGuard).gameObject.SetActive(true);
            ClosePop(gameObject.FindRecursive("Panel").transform);
        });
    }
}
