using TMPro;
using UnityEngine.UI;
using System;
using UnityEngine;
using System.Linq;
using DG.Tweening.Core.Easing;

public class StructureSlot : UI_Base
{
    enum Images
    {
        DefaultIcon,
        BedIcon1,
        BedIcon2,
        BedIcon3,
        TurretIcon1,
        TurretIcon2,
        AutoTurretIcon1,
        AutoTurretIcon2,
        CoinSlot,
        EnergySlot
    }

    enum Texts
    {
        NameText,
        DescText,
        CoinText,
        EnergyText,
        BtnText
    }

    enum Buttons
    {
        Button,
        RVBtn
    }

    Transform BedIcons, TurretIcons, AutoTurretIcon;

    bool _init = false;

    private StructureData _data;

    [SerializeField] Sprite[] btnSprites;

    private int level = 0;

    bool upgrade = false;

    Define.StructureType rvUpgradeType = Define.StructureType.None;

    public override void Init()
    {
        if (!_init)
        {
            FirstSetting();
        }

        this.SetListener(GameObserverType.Game.OnChangeCoinCount, () =>
        {
            UpdateUI();
        });

        this.SetListener(GameObserverType.Game.OnChangeEnergyCount, () =>
        {
            UpdateUI();
        });
    }

    public void RVUpgradeSetting(StructureData data, Action onPurcahse, int level, Structure thisStructure = null)
    {
        if (data.structureType == Define.StructureType.AutoTurret)
            _data = Managers.Game.GetStructureData(Define.StructureType.GoldenTurret);
        else
            _data = data;
        this.level = level;

        GetTextMesh(Texts.NameText).text = $"[{GetName()}]";
        if (data.structureType == Define.StructureType.AutoTurret)
            GetTextMesh(Texts.DescText).text = Managers.Localize.GetDynamicText("global.str_auto_tower_desc");
        else
        GetTextMesh(Texts.DescText).text = GetDesc();

        SetIcon();

        GetButton(Buttons.RVBtn).gameObject.SetActive(false);

        if (Managers.Game.playerData.rvUpgradeCount.ContainsKey(data.structureType) && Managers.Game.playerData.rvUpgradeCount[data.structureType] <= data.rvUpgradeCount)
        {
            GetButton(Buttons.RVBtn).GetComponent<Image>().sprite = btnSprites[1]; // 비활성화된 버튼 이미지
        }
        else
        {
            GetButton(Buttons.RVBtn).onClick.AddListener(() =>
            {
                // Managers.Ad.ShowRewardAd(() =>
                // {
                //     if (data.structureType == Define.StructureType.AutoTurret)
                //     {
                //         var structure = Managers.Game.BuildStructure(Managers.Game.playerData, data.RVUpgradeTo, Managers.Game.selectedTile);
                //         structure.UpgradeTo(level);

                //         if (thisStructure != null)
                //             thisStructure.DestroyStructure();

                //         onPurcahse?.Invoke();
                //     }
                //     else
                //     {
                //         thisStructure.Upgrade();
                //         onPurcahse?.Invoke();
                //         if (Managers.Game.playerData.rvUpgradeCount.ContainsKey(data.structureType))
                //             Managers.Game.playerData.rvUpgradeCount[data.structureType]++;
                //         else
                //             Managers.Game.playerData.rvUpgradeCount.Add(data.structureType, 1);
                //     }
                // });
            });
        }
    }

    public void Setting(StructureData data, Action onPurcahse, int level, bool upgrade = false, Structure thisStructure = null, Action exitAction = null)
    {
        _data = data;
        this.upgrade = upgrade;
        this.level = level;
        this.rvUpgradeType = data.RVUpgradeTo;

        // RVUpgradeTo가 있는 경우 해당 구조물 데이터로 체크
        StructureData checkData = data;
        if (rvUpgradeType != Define.StructureType.None && upgrade)
        {
            checkData = Managers.Game.GetStructureData(rvUpgradeType);
        }

        if (!checkData.CanUpgrade(Managers.Game.playerData, 0, out string reason))
        {
            if (reason == "MAX_LEVEL")
            {
                GetButton(Buttons.Button).gameObject.SetActive(false);
                this.level = level - 1;
            }
        }

        GetTextMesh(Texts.NameText).text = $"[{GetName()}]";
        GetTextMesh(Texts.DescText).text = GetDesc();
        SetIcon();

        // RVBtn은 더 이상 사용하지 않음
        GetButton(Buttons.RVBtn).gameObject.SetActive(false);

        GetButton(Buttons.Button).onClick.AddListener(() =>
        {
            StructureData purchaseData = _data;
            int purchaseLevel = level;
            
            // RVUpgradeTo가 있는 경우 해당 구조물 데이터와 레벨 0으로 체크
            if (rvUpgradeType != Define.StructureType.None && upgrade)
            {
                purchaseData = Managers.Game.GetStructureData(rvUpgradeType);
                purchaseLevel = 0;
            }

            if (purchaseData.CanPurchase(Managers.Game.playerData, out string reason, purchaseLevel, rvUpgradeType != Define.StructureType.None ? false : upgrade))
            {
                // RVUpgradeTo 구조물로 업그레이드하는 특수 케이스 처리
                if (rvUpgradeType != Define.StructureType.None && upgrade && thisStructure != null)
                {
                    // 비용 차감
                    Managers.Game.playerData.UseResource(purchaseData.upgradeCoin[0], purchaseData.upgradeEnergy.Length > 0 ? purchaseData.upgradeEnergy[0] : 0);
                    
                    // RVUpgradeTo 타입의 새 구조물 생성 (레벨 0으로 시작)
                    var structure = Managers.Game.BuildStructure(Managers.Game.playerData, rvUpgradeType, Managers.Game.selectedTile);
                    
                    // 기존 구조물 제거
                    thisStructure.DestroyStructure();
                    
                    GameObserver.Call(GameObserverType.Game.OnChangeStructure);
                    exitAction?.Invoke();
                }
                else
                {
                    // 일반 업그레이드는 콜백으로 처리
                    onPurcahse?.Invoke();
                }
            }
            return;
        });

        UpdateUI();
    }

    void UpdateUI()
    {
        StructureData displayData = _data;
        int displayLevel = level;
        bool isRvUpgrade = false;
        
        // RVUpgradeTo가 있는 경우 해당 구조물 데이터로 표시
        if (rvUpgradeType != Define.StructureType.None && upgrade)
        {
            displayData = Managers.Game.GetStructureData(rvUpgradeType);
            displayLevel = 0;
            isRvUpgrade = true;
        }

        if (displayData.CanPurchase(Managers.Game.playerData, out string reason, displayLevel, isRvUpgrade ? false : upgrade))
        {
            GetButton(Buttons.Button).GetComponent<Image>().sprite = btnSprites[0]; // 활성화된 버튼 이미지

            switch (reason)
            {
                case "FREE":
                    GetTextMesh(Texts.BtnText).gameObject.SetActive(true);
                    GetTextMesh(Texts.BtnText).text = Managers.Localize.GetText("global.str_free");
                    return;
            }
        }
        else
        {
            GetButton(Buttons.Button).GetComponent<Image>().sprite = btnSprites[1]; // 비활성화된 버튼 이미지

            switch (reason)
            {
                case "MAX":
                    GetTextMesh(Texts.BtnText).gameObject.SetActive(true);
                    GetTextMesh(Texts.BtnText).text = Managers.Localize.GetText("global.str_max");
                    return;

                case "noLamp":
                    GetTextMesh(Texts.BtnText).gameObject.SetActive(true);
                    GetTextMesh(Texts.BtnText).text = Managers.Localize.GetText("global.str_no_lamp");
                    return;

                case "MAX_LEVEL":
                    GetButton(Buttons.Button).gameObject.SetActive(false);
                    return;
            }
        }

        // RVUpgradeTo가 있으면 해당 구조물의 upgradeCoin[0]을 가격으로 표시
        if (isRvUpgrade)
        {
            if (displayData.upgradeCoin.Length > 0 && displayData.upgradeCoin[0] > 0)
            {
                GetImage(Images.CoinSlot).gameObject.SetActive(true);
                GetTextMesh(Texts.CoinText).text = displayData.upgradeCoin[0].ToString();
            }

            if (displayData.upgradeEnergy.Length > 0 && displayData.upgradeEnergy[0] > 0)
            {
                GetImage(Images.EnergySlot).gameObject.SetActive(true);
                GetTextMesh(Texts.EnergyText).text = displayData.upgradeEnergy[0].ToString();
            }
        }
        else
        {
            if (_data.upgradeCoin.Length > 0 && _data.GetPurchaseCoin(level, Managers.Game.playerData) > 0)
            {
                GetImage(Images.CoinSlot).gameObject.SetActive(true);
                GetTextMesh(Texts.CoinText).text = _data.GetPurchaseCoin(level, Managers.Game.playerData).ToString();
            }

            if (_data.upgradeEnergy.Length > 0 && _data.GetPurchaseEnergy(level, Managers.Game.playerData) > 0)
            {
                GetImage(Images.EnergySlot).gameObject.SetActive(true);
                GetTextMesh(Texts.EnergyText).text = _data.GetPurchaseEnergy(level, Managers.Game.playerData).ToString();
            }
        }
    }

    public void FirstSetting()
    {
        _init = true;

        Bind<Image>(typeof(Images));
        Bind<TextMeshProUGUI>(typeof(Texts));
        Bind<Button>(typeof(Buttons));

        BedIcons = gameObject.FindRecursive("BedIcons").transform;
        TurretIcons = gameObject.FindRecursive("TurretIcon").transform;
        AutoTurretIcon = gameObject.FindRecursive("AutoTurretIcon").transform;
    }

    void OnDisable()
    {
        this.RemoveListener(GameObserverType.Game.OnChangeCoinCount);
        this.RemoveListener(GameObserverType.Game.OnChangeEnergyCount);
    }

    public string GetName()
    {
        if (_data.structureType == Define.StructureType.Turret || _data.structureType == Define.StructureType.Bed || _data.structureType == Define.StructureType.Door || _data.structureType == Define.StructureType.Generator)
            return Managers.Localize.GetText(_data.nameKey + "_" + (level + 1));
        else if (_data.structureType == Define.StructureType.CopperOre || _data.structureType == Define.StructureType.SilverOre || _data.structureType == Define.StructureType.GoldOre || _data.structureType == Define.StructureType.DiamondOre)
        {
            var name = _data.nameKey;
            int index = 1;

            switch (_data.structureType)
            {
                case Define.StructureType.SilverOre:
                    index += 1;
                    break;

                case Define.StructureType.GoldOre:
                    index += 2;
                    break;

                case Define.StructureType.DiamondOre:
                    index += 2;
                    break;
            }

            return Managers.Localize.GetText(name + "_" + (level + index));
        }
        else
            return Managers.Localize.GetText(_data.nameKey);
    }

    public string GetDesc()
    {
        string desc = "";
        switch (_data.structureType)
        {
            case Define.StructureType.Turret:
                desc = Managers.Localize.GetDynamicText(_data.descriptionKey, _data.argment1[level].ToString() + "<br>" + Managers.Localize.GetDynamicText("global.str_desc_atk_range", _data.argment2[level].ToString()));
                break;

            case Define.StructureType.Bed:
            case Define.StructureType.Door:
            case Define.StructureType.Generator:
            case Define.StructureType.CopperOre:
            case Define.StructureType.SilverOre:
            case Define.StructureType.GoldOre:
            case Define.StructureType.DiamondOre:
            case Define.StructureType.FlowerPot:
            case Define.StructureType.LushFlowerPot:
            case Define.StructureType.Sheep:
            case Define.StructureType.GoldenFrog:
            case Define.StructureType.SilverMirror:
            case Define.StructureType.GoldenMirror:
                desc = Managers.Localize.GetDynamicText(_data.descriptionKey, _data.argment1[level].ToString());
                break;

            case Define.StructureType.Axe:
            case Define.StructureType.GoldenAxe:
                desc = Managers.Localize.GetDynamicText(_data.descriptionKey, _data.argment1[level].ToString(), _data.argment2[level].ToString());
                break;

            case Define.StructureType.AutoTurret:
                desc = Managers.Localize.GetDynamicText(_data.descriptionKey, _data.argment1[level].ToString()) + "<br>" + Managers.Localize.GetDynamicText("global.str_desc_atk_range", _data.argment2[level].ToString());
                break;
            case Define.StructureType.GoldenTurret:
                desc = Managers.Localize.GetDynamicText(_data.descriptionKey, _data.argment1[level].ToString()) + "<br>" + Managers.Localize.GetDynamicText("global.str_desc_atk_range", _data.argment2[level].ToString());
                break;

            case Define.StructureType.Lamp:
                desc = Managers.Localize.GetText(_data.descriptionKey) + "<br>" + Managers.Localize.GetDynamicText("global.str_owned", Managers.LocalData.PlayerLampCount.ToString());
                break;

            default:
                desc = Managers.Localize.GetText(_data.descriptionKey);
                break;
        }

        if (_data.requireStructures != null && _data.requireStructures.Length > 0 && _data.requireStructures.Length >= level
          && _data.requireStructures[level].type != _data.structureType && _data.requireStructures[level].type != Define.StructureType.None)
        {
            var require = Managers.Game.GetStructureData(_data.requireStructures[level].type);
            var currentRequire = Managers.Game.playerData.GetStructure(_data.requireStructures[level].type);

            bool isMet = currentRequire != null && currentRequire.level >= _data.requireStructures[level].level;

            desc += "\n" + (isMet ? "<color=green>" : "<color=red>") + Managers.Localize.GetDynamicText("global.str_desc_need_object", Managers.Localize.GetText(require.nameKey + "_" + (_data.requireStructures[level].level + 1))) + "</color>";
        }
        return desc;
    }

    public void SetIcon()
    {
        GetImage(Images.DefaultIcon).gameObject.SetActive(false);
        BedIcons.gameObject.SetActive(false);
        TurretIcons.gameObject.SetActive(false);
        AutoTurretIcon.gameObject.SetActive(false);

        if (_data.structureType == Define.StructureType.Turret)
        {
            TurretIcons.gameObject.SetActive(true);
            GetImage(Images.TurretIcon1).sprite = _data.sprite1[level];
            GetImage(Images.TurretIcon1).SetNativeSize();
            GetImage(Images.TurretIcon2).sprite = _data.sprite2[level];
            GetImage(Images.TurretIcon2).SetNativeSize();
        }
        else if (_data.structureType == Define.StructureType.AutoTurret || _data.structureType == Define.StructureType.GoldenTurret)
        {
            AutoTurretIcon.gameObject.SetActive(true);
            GetImage(Images.AutoTurretIcon1).sprite = _data.sprite1[0];
            GetImage(Images.AutoTurretIcon2).sprite = _data.sprite2[0];
        }
        else if (_data.structureType == Define.StructureType.Bed)
        {
            BedIcons.gameObject.SetActive(true);
            GetImage(Images.BedIcon1).sprite = _data.sprite2[level];
            GetImage(Images.BedIcon2).sprite = Managers.Resource.GetCharactorImage((int)Managers.Game.playerCharactor.charactorType + 1);
            GetImage(Images.BedIcon3).sprite = _data.sprite1[level];

            GetImage(Images.BedIcon1).SetNativeSize();
            GetImage(Images.BedIcon2).SetNativeSize();
            GetImage(Images.BedIcon3).SetNativeSize();
        }
        else if (_data.structureType == Define.StructureType.Door)
        {
            GetImage(Images.DefaultIcon).gameObject.SetActive(true);
            GetImage(Images.DefaultIcon).sprite = _data.sprite1[level];
            GetImage(Images.DefaultIcon).SetNativeSize();

            GetImage(Images.DefaultIcon).transform.localScale = Vector3.one * 1.35f;
        }
        else if (_data.structureType == Define.StructureType.Generator)
        {
            GetImage(Images.DefaultIcon).gameObject.SetActive(true);
            GetImage(Images.DefaultIcon).sprite = _data.sprite1[level];
            GetImage(Images.DefaultIcon).SetNativeSize();

            GetImage(Images.DefaultIcon).transform.localScale = Vector3.one * 1.8f;
        }
        else if (_data.structureType == Define.StructureType.Generator || _data.structureType == Define.StructureType.CopperOre || _data.structureType == Define.StructureType.SilverOre || _data.structureType == Define.StructureType.GoldOre)
        {
            GetImage(Images.DefaultIcon).gameObject.SetActive(true);
            GetImage(Images.DefaultIcon).sprite = _data.sprite1[level];
        }
        else
        {
            GetImage(Images.DefaultIcon).gameObject.SetActive(true);
            GetImage(Images.DefaultIcon).sprite = _data.icon;
            GetImage(Images.DefaultIcon).SetNativeSize();

            GetImage(Images.DefaultIcon).transform.localScale = Vector3.one * 1.8f;
        }
    }

    public bool CheckIsReqired()
    {
        bool isMet = true;
        if (_data.requireStructures != null && _data.requireStructures.Length > 0 && _data.requireStructures.Length >= level
          && _data.requireStructures[level].type != _data.structureType)
        {
            var currentRequire = Managers.Game.playerData.GetStructure(_data.requireStructures[level].type);

            isMet = currentRequire != null && currentRequire.level >= _data.requireStructures[level].level;
        }

        return isMet;
    }
}
