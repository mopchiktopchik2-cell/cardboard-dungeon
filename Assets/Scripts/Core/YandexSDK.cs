using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Мост к Yandex Games SDK. В WebGL вызывает .jslib, в остальных сборках работает
/// как безопасная заглушка, поэтому Windows-версия и редактор не меняют поведение.
/// </summary>
public class YandexSDK : MonoBehaviour
{
    public static YandexSDK I;

    public static bool Supported
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }

    public static bool Ready { get; private set; }
    public static bool PlayerReady { get; private set; }
    public static string Language { get; private set; } = "ru";
    public static bool RewardedAvailable => Supported && Ready;

    private static bool initialized;
    private static bool readyRequested;
    private static bool gameplayActive;
    private static bool rewardedThisShow;
    private static Action<bool> fullscreenCallback;
    private static Action<bool> rewardedCallback;

    private void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        Initialize();
    }

    private void Update()
    {
        CloudSave.Tick();
    }

    public static void Initialize()
    {
        if (initialized) return;
        initialized = true;
        if (!Supported)
        {
            Debug.Log("[YandexSDK] Не WebGL: SDK работает в режиме заглушки");
            return;
        }
        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            YandexSDK_Init(I != null ? I.gameObject.name : "CardboardDungeon");
#endif
        }
        catch (Exception e)
        {
            Debug.LogWarning("[YandexSDK] init failed: " + e.Message);
        }
    }

    /// <summary>Сообщает платформе, что игра загрузилась и меню готово.</summary>
    public static void NotifyReady()
    {
        readyRequested = true;
        if (!Supported || !Ready) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        try { YandexSDK_LoadingReady(); } catch (Exception e) { Debug.LogWarning(e.Message); }
#endif
    }

    public static void SetGameplay(bool active)
    {
        if (gameplayActive == active) return;
        gameplayActive = active;
        if (!Supported || !Ready) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            if (active) YandexSDK_GameplayStart();
            else YandexSDK_GameplayStop();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[YandexSDK] gameplay: " + e.Message);
        }
#endif
    }

    public static void ShowFullscreen(Action<bool> callback)
    {
        if (!Supported || !Ready)
        {
            callback?.Invoke(false);
            return;
        }
        fullscreenCallback = callback;
#if UNITY_WEBGL && !UNITY_EDITOR
        try { YandexSDK_ShowFullscreen(); }
        catch (Exception e)
        {
            Debug.LogWarning("[YandexSDK] fullscreen: " + e.Message);
            var cb = fullscreenCallback;
            fullscreenCallback = null;
            cb?.Invoke(false);
        }
#else
        callback?.Invoke(false);
#endif
    }

    public static void ShowRewarded(Action<bool> callback)
    {
        if (!RewardedAvailable)
        {
            callback?.Invoke(false);
            return;
        }
        rewardedCallback = callback;
        rewardedThisShow = false;
#if UNITY_WEBGL && !UNITY_EDITOR
        try { YandexSDK_ShowRewarded(); }
        catch (Exception e)
        {
            Debug.LogWarning("[YandexSDK] rewarded: " + e.Message);
            var cb = rewardedCallback;
            rewardedCallback = null;
            cb?.Invoke(false);
        }
#else
        callback?.Invoke(false);
#endif
    }

    public static void SaveData(string json)
    {
        if (!Supported || !Ready || string.IsNullOrEmpty(json)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        try { YandexSDK_SaveData(json); }
        catch (Exception e) { Debug.LogWarning("[YandexSDK] save: " + e.Message); }
#endif
    }

    public static void LoadCloud()
    {
        if (!Supported || !Ready) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        try { YandexSDK_LoadCloud(); }
        catch (Exception e) { Debug.LogWarning("[YandexSDK] load: " + e.Message); }
#endif
    }

    // Вызываются из .jslib через SendMessage.

    public void OnSdkReady(string value)
    {
        Ready = true;
        Debug.Log("[YandexSDK] ready");
        Localization.Init(Language);
        if (readyRequested) NotifyReady();
    }

    public void OnSdkError(string message)
    {
        Debug.LogWarning("[YandexSDK] error: " + message);
    }

    public void OnPlayerReady(string value)
    {
        PlayerReady = true;
        CloudSave.Load();
    }

    public void OnLanguage(string lang)
    {
        Language = string.IsNullOrEmpty(lang) ? "ru" : lang;
        Localization.Init(Language);
        Debug.Log("[YandexSDK] language=" + Language);
    }

    public void OnFullscreenClosed(string shown)
    {
        var callback = fullscreenCallback;
        fullscreenCallback = null;
        callback?.Invoke(shown == "1");
    }

    public void OnRewarded(string value)
    {
        rewardedThisShow = true;
    }

    public void OnRewardedClosed(string shown)
    {
        bool rewarded = rewardedThisShow && shown == "1";
        rewardedThisShow = false;
        var callback = rewardedCallback;
        rewardedCallback = null;
        callback?.Invoke(rewarded);
    }

    public void OnCloudSave(string json)
    {
        CloudSave.ApplyCloud(json);
    }

    public void OnCloudError(string message)
    {
        Debug.LogWarning("[YandexSDK] cloud: " + message);
        CloudSave.CloudUnavailable();
    }

    public void OnBrowserVisibility(string visible)
    {
        if (Game.I != null) Game.I.OnBrowserFocus(visible == "1");
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void YandexSDK_Init(string gameObjectName);
    [DllImport("__Internal")] private static extern void YandexSDK_LoadingReady();
    [DllImport("__Internal")] private static extern void YandexSDK_GameplayStart();
    [DllImport("__Internal")] private static extern void YandexSDK_GameplayStop();
    [DllImport("__Internal")] private static extern void YandexSDK_ShowFullscreen();
    [DllImport("__Internal")] private static extern void YandexSDK_ShowRewarded();
    [DllImport("__Internal")] private static extern void YandexSDK_SaveData(string json);
    [DllImport("__Internal")] private static extern void YandexSDK_LoadCloud();
#endif
}
