using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using Unity.Mathematics;

public class AbilityBubbleUI : UI_Base
{
    enum Buttons
    {
        PurchaseBtn
    }

    enum Images
    {
        IsHasBtn
    }

    enum Texts
    {
        DescText,
        PriceText
    }

    bool init;

    [SerializeField] private Sprite[] sprites;

    private int abilityIndex = -1;
    private bool isAdditional = false;

    public override void Init()
    {
        if (!init)
        {
            FirstSetting();
            init = true;
        }
    }

    public void FirstSetting()
    {
        Bind<Button>(typeof(Buttons));
        Bind<Image>(typeof(Images));
        Bind<TextMeshProUGUI>(typeof(Texts));

        this.SetListener(GameObserverType.Game.OnAbilityChanged, () =>
        {
            UpdateUI();
        });
    }

    public void Setting(int abilityIndex, bool isAdditional = false)
    {
        this.abilityIndex = abilityIndex;
        this.isAdditional = isAdditional;

        Ability ability;
        if (isAdditional)
        {
            ability = Managers.Ability.GetAdditionalAbility(abilityIndex);
        }
        else
        {
            ability = Managers.Ability.GetAbility(abilityIndex);
        }

        GetTextMesh(Texts.DescText).text = ability.GetAbilityDesc();
        GetTextMesh(Texts.PriceText).text = ability.cost.ToString();

        // 구매 버튼 이벤트 등록 (항상 등록)
        GetButton(Buttons.PurchaseBtn).AddButtonEvent(() =>
        {
            // 랭크 체크
            var playerTier = Managers.LocalData.PlayerHighestTier;
            if (!IsTierHigherOrEqual((Define.Tier)playerTier, ability.needTier))
            {
                Managers.UI.ShowNotificationPopup("not_reach_rank", 2);
                return;
            }

            // 잼 체크
            if (Managers.LocalData.PlayerGemCount < ability.cost)
            {
                Managers.UI.ShowNotificationPopup("not_enough_gem", 2);
                return;
            }

            // 구매 실행
            if (isAdditional)
            {
                Managers.Ability.PurchaseAdditionalAbility(abilityIndex);
            }
            else
            {
                Managers.Ability.PurchaseAbility(abilityIndex);
            }
        });

        // 구매 가능 여부에 따라 버튼 스프라이트 변경
        if (isAdditional ? !Managers.Ability.CanPurchaseAdditionalAbility(abilityIndex) : !Managers.Ability.CanPurchaseAbility(abilityIndex))
        {
            GetButton(Buttons.PurchaseBtn).image.sprite = sprites[1];
        }
        else
        {
            GetButton(Buttons.PurchaseBtn).image.sprite = sprites[0];
        }

        if (isAdditional ? Managers.Ability.HasAdditionalAbility(abilityIndex) : Managers.Ability.HasAbility(abilityIndex))
        {
            GetImage(Images.IsHasBtn).gameObject.SetActive(true);
        }
        else
        {
            GetImage(Images.IsHasBtn).gameObject.SetActive(false);
        }
    }

    public void UpdateUI()
    {
        Setting(abilityIndex, isAdditional);
    }

    private bool IsTierHigherOrEqual(Define.Tier current, Define.Tier required)
    {
        return (int)current >= (int)required;
    }
}
