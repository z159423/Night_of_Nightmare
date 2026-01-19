#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System.Collections.Generic;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

public class SteamAchievementManager : MonoBehaviour
{
    private readonly Queue<string> queuedUnlocks = new Queue<string>();
    private bool isInitialized;
    private bool statsReady;

#if !DISABLESTEAMWORKS
    private Callback<UserStatsReceived_t> userStatsReceived;
    private Callback<UserStatsStored_t> userStatsStored;
    private Callback<UserAchievementStored_t> userAchievementStored;
#endif

    private void Awake()
    {
        Initialize();
    }

    public bool IsReady => statsReady;

    public void Initialize()
    {
#if !DISABLESTEAMWORKS
        if (isInitialized)
            return;

        if (!SteamManager.Initialized)
        {
            Debug.LogWarning("[SteamAchievementManager] SteamManager not initialized.");
            return;
        }

        isInitialized = true;

        userStatsReceived = Callback<UserStatsReceived_t>.Create(OnUserStatsReceived);
        userStatsStored = Callback<UserStatsStored_t>.Create(OnUserStatsStored);
        userAchievementStored = Callback<UserAchievementStored_t>.Create(OnUserAchievementStored);

        statsReady = true;
        FlushQueuedUnlocks();
#endif
    }

    public bool UnlockAchievement(string achievementId)
    {
        if (string.IsNullOrEmpty(achievementId))
        {
            Debug.LogWarning("[SteamAchievementManager] Achievement id is null or empty.");
            return false;
        }

#if !DISABLESTEAMWORKS
        if (!SteamManager.Initialized)
        {
            QueueUnlock(achievementId);
            return false;
        }

        if (!statsReady)
        {
            QueueUnlock(achievementId);
            return false;
        }

        if (SteamUserStats.GetAchievement(achievementId, out bool achieved) && achieved)
            return true;

        if (!SteamUserStats.SetAchievement(achievementId))
        {
            Debug.LogWarning($"[SteamAchievementManager] Failed to set achievement: {achievementId}");
            return false;
        }

        if (!SteamUserStats.StoreStats())
        {
            Debug.LogWarning($"[SteamAchievementManager] Failed to store stats for achievement: {achievementId}");
        }

        return true;
#else
        return false;
#endif
    }

    public bool IsAchievementUnlocked(string achievementId)
    {
        if (string.IsNullOrEmpty(achievementId))
            return false;

#if !DISABLESTEAMWORKS
        if (!statsReady)
            return false;

        if (!SteamUserStats.GetAchievement(achievementId, out bool achieved))
            return false;

        return achieved;
#else
        return false;
#endif
    }

#if !DISABLESTEAMWORKS
    private void QueueUnlock(string achievementId)
    {
        if (!queuedUnlocks.Contains(achievementId))
            queuedUnlocks.Enqueue(achievementId);
    }

    private void FlushQueuedUnlocks()
    {
        while (queuedUnlocks.Count > 0)
        {
            var achievementId = queuedUnlocks.Dequeue();
            UnlockAchievement(achievementId);
        }
    }

    private void OnUserStatsReceived(UserStatsReceived_t callback)
    {
        var appId = (ulong)SteamUtils.GetAppID().m_AppId;
        if (callback.m_nGameID != appId)
            return;

        if (callback.m_eResult != EResult.k_EResultOK)
        {
            Debug.LogWarning($"[SteamAchievementManager] UserStatsReceived failed: {callback.m_eResult}");
            return;
        }

        statsReady = true;
        FlushQueuedUnlocks();
    }

    private void OnUserStatsStored(UserStatsStored_t callback)
    {
        var appId = (ulong)SteamUtils.GetAppID().m_AppId;
        if (callback.m_nGameID != appId)
            return;

        if (callback.m_eResult == EResult.k_EResultOK)
            return;

        Debug.LogWarning($"[SteamAchievementManager] UserStatsStored warning: {callback.m_eResult}");
    }

    private void OnUserAchievementStored(UserAchievementStored_t callback)
    {
        var appId = (ulong)SteamUtils.GetAppID().m_AppId;
        if (callback.m_nGameID != appId)
            return;

        if (callback.m_nMaxProgress != 0)
        {
            Debug.Log($"[SteamAchievementManager] Achievement progress: {callback.m_rgchAchievementName} ({callback.m_nCurProgress}/{callback.m_nMaxProgress})");
        }
    }
#endif
}
