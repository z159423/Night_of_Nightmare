#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using VInspector;
using System.Linq;
using static Define;
using NavMeshPlus.Components;
using UnityEngine.AI;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

public class GameManager : MonoBehaviour
{
    public GameMode currentGameMode = GameMode.Home;
    public PlayerCharactor playerCharactor;
    private CharactorController charactorController;

    public Map currentMap;
    public NavMeshPlus.Components.NavMeshSurface navMeshSurface;
    public List<Bed> beds = new List<Bed>();
    public CharactorType[] charactorType;
    public List<PlayerableCharactor> charactors = new List<PlayerableCharactor>();

    public PlayerData playerData;
    //ai들 데이터
    public List<PlayerData> aiPlayerDatas = new List<PlayerData>();

    public EnemyType enemyType;
    public Enemy enemy;
    public string enemyName;

    public bool isGameStart = false;
    public Coroutine spawnEnemyCoroutine;

    public Tile selectedTile;

    public Dictionary<StructureType, StructureData> structuredatas = new Dictionary<StructureType, StructureData>();

    Coroutine getReourcesCoroutine;

    public bool isChallengeMode = false;
    public int challengeLevel = 0;

    public bool inGame = false;

    float lossPoint = 0;

    public int playTime = 0;

    public int lastRankPoint = 0;

    private NavMeshDataInstance navMeshInstance;

    public static bool sdkLogin = false;

    public bool goldRvBonus = false;
    public bool energyRvBonus = false;

    public bool enemyGodMode = false;
    public bool playerDoorGodMode = false;

    public const int DemoMaxPlayCount = 3;
    public static bool DemoVersion = true;
    public uint demoPurchaseAppId = 0;


    public List<HomeCharactor> homeCharactors = new List<HomeCharactor>();

    void Awake()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.unityLogger.logEnabled = true;
#else
                Debug.unityLogger.logEnabled = false;
#endif
    }

    void Start()
    {
        StartCoroutine(Timer());
        IEnumerator Timer()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);
                if (isGameStart)
                {
                    playTime++;
                }
                GameObserver.Call(GameObserverType.Game.Timer);
            }
        }
        Application.targetFrameRate = 60;
    }

#if UNITY_EDITOR
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            Managers.LocalData.PlayerGemCount += 100;
        }
    }
#endif

    public void ChangeGameMode(GameMode mode)
    {
        if (currentGameMode == mode)
            return;

        Managers.Camera.ChangeCamera(mode);
        currentGameMode = mode;

        switch (mode)
        {
            case GameMode.Home:
                var scene1 = Managers.UI.ShowSceneUI<UI_GameScene_Home>();
                Managers.Audio.PlaySound("bgm_base");
                scene1.Init();
                break;
            case GameMode.Map:
                var scene2 = Managers.UI.ShowSceneUI<UI_GameScene_Map>();
                Managers.Audio.StopBGM();
                scene2.Init();
                break;
        }
    }

    [Button("OnRankGameStart")]
    public void OnRankGameStart(bool challengeMode = false, int level = 0)
    {
        inGame = true;

        playTime = 0;

        lastRankPoint = Managers.LocalData.PlayerRankingPoint;

        isChallengeMode = challengeMode;
        lossPoint = LoseRankingPoint();

        isGameStart = true;
        challengeLevel = level;

        playerData = new PlayerData((Define.CharactorType)Managers.LocalData.SelectedCharactor);

        int mapCount = Managers.Resource.LoadAll<GameObject>("Maps").Length;

        int mapIndex = Managers.LocalData.PlayerRankingPoint < 100 ? 4 : Random.Range(1, mapCount + 1);
        // int mapIndex = 8;

        currentMap = Managers.Resource.Instantiate("Maps/Map" + mapIndex).GetComponent<Map>();
        currentMap.Setting();

        if (navMeshSurface == null)
        {
            navMeshSurface = Managers.Resource.Instantiate("NavMeshSurface2D").GetComponent<NavMeshPlus.Components.NavMeshSurface>();
        }

        navMeshSurface.BuildNavMeshAsync();

        // navMeshSurface.UpdateNavMesh(Managers.Resource.Load<NavMeshData>("NavMeshSurfaceData/Map" + 1));
        // navMeshInstance = NavMesh.AddNavMeshData(Managers.Resource.Load<NavMeshData>("NavMeshSurfaceData/Map" + 1), transform.position, transform.rotation);

        Managers.Game.ChangeGameMode(GameMode.Map);

        if (Managers.UI._currentScene is UI_GameScene_Map)
            Managers.UI._currentScene.GetComponent<UI_GameScene_Map>().ClearCharactorIcons();

        // 플레이어 캐릭터 생성
        var playerCharactor = Managers.Resource.Instantiate("PlayerCharactor", currentMap.transform);
        SetPos(playerCharactor.transform);
        playerCharactor.GetComponentInChildren<PlayerCharactor>().Setting();

        getReourcesCoroutine = StartCoroutine(GetResources());

        if (charactorType == null || charactorType.Length == 0)
        {
            charactorType = new CharactorType[6]
            {
                CharactorType.Farmer,
                CharactorType.Miner,
                  CharactorType.ReapireMan,
                  CharactorType.Chef,
                  CharactorType.Scientist,
                  CharactorType.Farmer,
            };
        }

        CharactorType[] tempTypes = new CharactorType[5]
        {
            charactorType[0],
            charactorType[2],
            charactorType[3],
            charactorType[4],
            charactorType[5]
        };

        int waitTime = Random.Range(Managers.LocalData.PlayerWinCount > 0 ? 1 : 3, 6);

        // ai 캐릭터 생성
        for (int i = 0; i < 5; i++)
        {
            var aiCharactor = Managers.Resource.Instantiate("AICharactor", currentMap.transform);

            SetPos(aiCharactor.transform);

            aiCharactor.GetComponentInChildren<AiCharactor>().SettingAiCharactor(tempTypes[i]);
            aiCharactor.GetComponentInChildren<AiCharactor>().ActiveAiCharactor(waitTime);
        }

        // 캐릭터 컨트롤러 생성
        if (charactorController == null)
        {
            charactorController = Managers.Resource.Instantiate("ControllerCanvas").GetComponent<CharactorController>();

            charactorController.player = Managers.Game.playerCharactor.GetComponentInParent<UnityEngine.AI.NavMeshAgent>();
            charactorController.playerCharactor = Managers.Game.playerCharactor;

            // Managers.Camera.TurnVinettaEffect(false);
            Managers.Camera.ChangeVinettaIntensity(0.3f);
        }

        // 적생성
        if (enemy == null)
        {
            spawnEnemyCoroutine = StartCoroutine(spawnEnemy());

            IEnumerator spawnEnemy()
            {
                yield return new WaitForSeconds(20f); // 적 생성 딜레이

                if (enemy == null && currentMap.transform != null)
                {
                    SpawnEnemy();
                }
            }
        }

        Managers.Camera.cameras[GameMode.Map].Follow = Managers.Game.playerCharactor.transform;

        // if (Managers.LocalData.PlayerWinCount >= 5)
        // {
        //     Managers.Ad.ShowInterstitialAd();
        // }
        // else if (Managers.LocalData.PlayerWinCount >= 2)
        // {
        //     if (Random.value < 0.5f)
        //     {
        //         Managers.Ad.ShowInterstitialAd();
        //     }
        // }

        if (goldRvBonus)
        {
            Managers.Game.playerData.coin += 100;
            goldRvBonus = false;
        }

        if (energyRvBonus)
        {
            Managers.Game.playerData.energy += 100;
            energyRvBonus = false;
        }

        // 반지름 1.6유닛(160px) 원 안에 랜덤 스폰
    }
    void SetPos(Transform trans)
    {
        Vector3 center = currentMap.charactorSpawnPoint.position;
        float radius = 2f; // 1.6유닛 = 160px (유닛:미터 기준)
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Random.Range(0f, radius);
        float x = Mathf.Cos(angle) * distance;
        float z = Mathf.Sin(angle) * distance;
        Vector3 spawnPos = center + new Vector3(x, z, 0);

        trans.position = spawnPos;
    }

    [Button("SpawnEnemy")]
    void SpawnEnemy()
    {
        var _enemy = Managers.Resource.Instantiate("Enemy", currentMap.transform);

        SetPos(_enemy.transform);

        _enemy.GetComponentInChildren<Enemy>().Setting(enemyType);
        enemy = _enemy.GetComponentInChildren<Enemy>();
    }

    public void GoHome()
    {
        isGameStart = false;

        Managers.Game.ChangeGameMode(GameMode.Home);
        Managers.Camera.ChangeMapCameraMode(CameraManager.MapCameraMode.Player);
        Managers.Camera.cameras[GameMode.Map].Follow = null;

        if (charactorController != null)
        {
            Destroy(charactorController.gameObject);
            charactorController = null;
        }

        // Managers.Camera.TurnVinettaEffect(true);
        Managers.Camera.ChangeVinettaIntensity(0.45f);

        Destroy(currentMap.gameObject);

        beds.Clear();
        charactors.Clear();

        if (spawnEnemyCoroutine != null)
        {
            StopCoroutine(spawnEnemyCoroutine);
            spawnEnemyCoroutine = null;
        }

        if (getReourcesCoroutine != null)
        {
            StopCoroutine(getReourcesCoroutine);
            getReourcesCoroutine = null;
        }
    }

    [Button("GameOver")]
    public void GameOver()
    {
        if (!inGame)
            return;

        Managers.UI.CloseAllPopupUI();

        GoHome();

        var result = Managers.UI.ShowPopupUI<MatchResult_Popup>();

        result.Init();
        result.Setting(false, (int)lossPoint, isChallengeMode);

        isChallengeMode = false;
        inGame = false;

        RegisterDemoPlayIfNeeded();
        Managers.LocalData.PlayerGameCount++;
    }

    [Button("GameWin")]
    public void GameWin()
    {
        if (!inGame)
            return;

        Managers.UI.CloseAllPopupUI();

        Managers.LocalData.PlayerWinCount++;
        Managers.LocalData.PlayerGameCount++;
        TryUnlockWinCountAchievements();

        int point = 0;

        Managers.LocalData.PlayerRankingPoint += (int)lossPoint;

        if (isChallengeMode)
        {
            if (challengeLevel == Managers.LocalData.ChallengeModeLevel)
            {
                if (challengeLevel == 10)
                {
                    Managers.LocalData.SetCharactorOwned(CharactorType.Miner, true);
                }
                Managers.LocalData.ChallengeModeLevel = challengeLevel + 1;
            }
            TryUnlockChallengeAchievements(challengeLevel);
        }
        else
        {
            var pointRange = TierWinGetPoint[GetPlayerCurrentTier()];
            point = Random.Range(pointRange.Item1, pointRange.Item2);

            Managers.LocalData.PlayerRankingPoint += point;
            TryUnlockRankWinAchievement();
            TryUnlockTierAchievements();
        }

        GoHome();

        var result = Managers.UI.ShowPopupUI<MatchResult_Popup>();

        result.Init();
        result.Setting(true, point, isChallengeMode);

        isChallengeMode = false;
        inGame = false;

        RegisterDemoPlayIfNeeded();
    }

    private void RegisterDemoPlayIfNeeded()
    {
        if (!DemoVersion)
            return;

        Managers.LocalData.DemoPlayCount++;
    }

    public bool IsDemoLimitReached()
    {
        return DemoVersion && Managers.LocalData.DemoPlayCount >= DemoMaxPlayCount;
    }

    public void OpenSteamStorePage()
    {
        uint appId = GetDemoStoreAppId();
        if (appId == 0)
        {
            Debug.LogWarning("[GameManager] Demo store app id is not set.");
            return;
        }

#if !DISABLESTEAMWORKS
        if (SteamManager.Initialized)
        {
            SteamFriends.ActivateGameOverlayToStore(new AppId_t(appId), EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
            return;
        }
#endif

        Application.OpenURL($"https://store.steampowered.com/app/{appId}");
    }

    public void OpenSteamWishlistPage()
    {
        uint appId = GetDemoStoreAppId();
        if (appId == 0)
        {
            Debug.LogWarning("[GameManager] Demo store app id is not set.");
            return;
        }

        string url = $"https://store.steampowered.com/app/{appId}/?utm_source=demo_wishlist";

#if !DISABLESTEAMWORKS
        if (SteamManager.Initialized)
        {
            SteamFriends.ActivateGameOverlayToWebPage(url, EActivateGameOverlayToWebPageMode.k_EActivateGameOverlayToWebPageMode_Default);
            return;
        }
#endif

        Application.OpenURL(url);
    }

    private uint GetDemoStoreAppId()
    {
        if (demoPurchaseAppId != 0)
            return demoPurchaseAppId;

#if !DISABLESTEAMWORKS
        return SteamUtils.GetAppID().m_AppId;
#else
        return 0;
#endif
    }

    private void TryUnlockWinCountAchievements()
    {
        int winCount = Managers.LocalData.PlayerWinCount;
        if (winCount >= 10)
            Managers.SteamAchievement.UnlockAchievement("ach_1_win_count_10");
        if (winCount >= 100)
            Managers.SteamAchievement.UnlockAchievement("ach_2_win_count_100");
    }

    private void TryUnlockRankWinAchievement()
    {
        Managers.LocalData.PlayerRankWinCount++;
        if (Managers.LocalData.PlayerRankWinCount == 1)
            Managers.SteamAchievement.UnlockAchievement("ach_3_rank_first_win");
    }

    private void TryUnlockTierAchievements()
    {
        int highestTier = Managers.LocalData.PlayerHighestTier;
        if (highestTier >= (int)Define.Tier.Bronze4)
            Managers.SteamAchievement.UnlockAchievement("ach_4_rank_bronze");
        if (highestTier >= (int)Define.Tier.Silver4)
            Managers.SteamAchievement.UnlockAchievement("ach_5_rank_silver");
        if (highestTier >= (int)Define.Tier.Gold4)
            Managers.SteamAchievement.UnlockAchievement("ach_6_rank_gold");
        if (highestTier >= (int)Define.Tier.Platinum4)
            Managers.SteamAchievement.UnlockAchievement("ach_7_rank_platinum");
        if (highestTier >= (int)Define.Tier.Emerald4)
            Managers.SteamAchievement.UnlockAchievement("ach_8_rank_emerald");
        if (highestTier >= (int)Define.Tier.Diamond4)
            Managers.SteamAchievement.UnlockAchievement("ach_9_rank_diamond");
        if (highestTier >= (int)Define.Tier.Master4)
            Managers.SteamAchievement.UnlockAchievement("ach_10_rank_master");
        if (highestTier >= (int)Define.Tier.GrandMaster)
            Managers.SteamAchievement.UnlockAchievement("ach_11_rank_grand_master");
        if (highestTier >= (int)Define.Tier.Challenger)
            Managers.SteamAchievement.UnlockAchievement("ach_12_rank_challenger");
    }

    private void TryUnlockChallengeAchievements(int level)
    {
        switch (level)
        {
            case 1:
                Managers.SteamAchievement.UnlockAchievement("ach_13_challenge_mode_1_clear");
                break;
            case 5:
                Managers.SteamAchievement.UnlockAchievement("ach_14_challenge_mode_5_clear");
                break;
            case 10:
                Managers.SteamAchievement.UnlockAchievement("ach_15_challenge_mode_10_clear");
                break;
            case 20:
                Managers.SteamAchievement.UnlockAchievement("ach_16_challenge_mode_20_clear");
                break;
        }
    }
    public IEnumerator GetResources()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f);

            foreach (var charactor in charactors)
            {
                charactor.playerData.GetResources();
            }

            GameObserver.Call(GameObserverType.Game.OnChangeCoinCount);
            GameObserver.Call(GameObserverType.Game.OnChangeEnergyCount);
        }
    }

    [Button("AddCoin")]
    public void AddCoin()
    {
        playerData.coin += 1000;
        GameObserver.Call(GameObserverType.Game.OnChangeCoinCount);
    }

    [Button("AddEnergy")]
    public void AddEnergy()
    {
        playerData.energy += 1000;
        GameObserver.Call(GameObserverType.Game.OnChangeEnergyCount);
    }

    public StructureData GetStructureData(StructureType type)
    {
        if (structuredatas.ContainsKey(type))
            return structuredatas[type];

        StructureData data = Managers.Resource.GetStructureData(type);
        structuredatas.Add(type, data);
        return data;
    }

    public void OnPurchaseBoostItem(BoostType type)
    {
        if (GetBoostData(type).price <= Managers.LocalData.PlayerGemCount)
        {
            Managers.LocalData.PlayerGemCount -= GetBoostData(type).price;
            Managers.LocalData.AddBoostItem(type, 1);
        }
    }

    public void OnUserBoostItem(BoostType type)
    {
        Managers.LocalData.AddBoostItem(type, -1);
    }

    public Structure BuildStructure(PlayerData _playerData, StructureType type, Tile tile)
    {
        var structureData = GetStructureData(type);

        if (structureData.CanPurchase(_playerData, out string reason, 0))
        {
            if (reason == "FREE")
            {
                _playerData.AddFreeCount(type);
            }
            else
            {
                _playerData.UseResource(structureData.GetPurchaseCoin(0, _playerData), structureData.GetPurchaseEnergy(0, _playerData));

                if (type == StructureType.Lamp && _playerData == Managers.Game.playerData)
                    Managers.LocalData.PlayerLampCount--;
            }

            var find = Managers.Resource.LoadAll<GameObject>("Structures").First(n => n.GetComponentInChildren<Structure>() != null && n.GetComponentInChildren<Structure>().type == structureData.structureType);
            var structure = Instantiate(find, tile.transform).GetComponentInChildren<Structure>();

            if (_playerData != this.playerData && (type == StructureType.Turret || type == StructureType.Generator || type == StructureType.CopperOre || type == StructureType.SilverOre || type == StructureType.GoldOre))
            {
                structure.CheckPossibleUpgrade();
            }

            var particle = Managers.Resource.Instantiate("Particles/StructureProductParticle");

            particle.transform.position = tile.transform.position;

            StartCoroutine(destroy());

            IEnumerator destroy()
            {
                yield return new WaitForSeconds(1.2f);
                Managers.Resource.Destroy(particle);
            }

            _playerData.BuildStructure(structure);

            if (type != StructureType.MovingFrog)
                tile.currentStructure = structure;

            if (playerData == _playerData)
            {
                GameObserver.Call(GameObserverType.Game.OnPlayerTutorialActing);
            }

            return structure;
        }
        else
            return null;
    }

    public float LoseRankingPoint()
    {
        if (!isChallengeMode)
        {
            var pointRange = TierWinGetPoint[GetPlayerCurrentTier()];
            float point = Random.Range(pointRange.Item1, pointRange.Item2) * TierLossRatio[GetPlayerCurrentTier()];

            Managers.LocalData.PlayerRankingPoint -= (int)point;

            return (int)point;
        }

        return 0;
    }

    public void ChangePlayerCharactor(CharactorType type)
    {
        Managers.LocalData.SelectedCharactor = (int)type;
    }
}
