using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && GPGS_INSTALLED && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

// Social API в Unity 6 помечен устаревшим (будет удалён в будущих версиях). Пока он работает и не требует
// плагинов; когда уберут — iOS-часть переводится на официальный плагин Apple GameKit for Unity
// (github.com/apple/unityplugins), Android — на прямые вызовы PlayGamesPlatform.
#pragma warning disable 0618
/// <summary>
/// Достижения игры (Achievements) — в Game Center (iOS) и Google Play Games (Android).
///
/// iOS: встроенный Social API Unity. При запуске игрок входит в Game Center (система показывает плашку),
/// открытые достижения отправляются сразу и при каждом запуске (Game Center повторы не считает).
/// ID в App Store Connect — «com.voidrunar.ashandcrown.» + id (список и баллы — Tools/Mobile/achievements.md).
///
/// Android: нужен плагин Google Play Games (Assets/GooglePlayGames) и символ GPGS_INSTALLED в Player Settings →
/// Scripting Define Symbols (Android). ID выдаёт Google Play Console при создании достижений — их вписывают в
/// GooglePlayIds ниже (или файл ресурсов из консоли через Window → Google Play Games → Setup). Без плагина — ничего.
/// На ПК достижения идут в Steam (SteamAchievements).
/// </summary>
public static class MobileAchievements
{
    public const string GameCenterPrefix = "com.voidrunar.ashandcrown.";

    /// <summary>
    /// Google Play: id достижения в игре → id из Play Console (вида «CgkI…EAIQAQ»).
    /// Заполняется после создания достижений в Play Console (Tools/Mobile/achievements.md).
    /// </summary>
    public static readonly Dictionary<string, string> GooglePlayIds = new Dictionary<string, string>
    {
        // ["first_win"] = "CgkI...EAIQAQ",
    };

    private static bool sStarted;
#pragma warning disable 0649 // на ПК и на Android без плагина вход не выполняется — флаг остаётся false
    private static bool sSignedIn;
#pragma warning restore 0649

    /// <summary>При запуске игры: вход в Game Center / Google Play Games и отправка уже открытых достижений.</summary>
    public static void Init()
    {
        if (sStarted)
            return;
        sStarted = true;
#if UNITY_IOS && !UNITY_EDITOR
        Social.localUser.Authenticate(ok =>
        {
            sSignedIn = ok;
            if (ok)
                SyncAll();
        });
#elif UNITY_ANDROID && GPGS_INSTALLED && !UNITY_EDITOR
        PlayGamesPlatform.Activate();
        PlayGamesPlatform.Instance.Authenticate(status =>
        {
            sSignedIn = status == SignInStatus.Success;
            if (sSignedIn)
                SyncAll();
        });
#endif
    }

    /// <summary>Достижение открыто в игре — отправить в Game Center / Google Play.</summary>
    public static void Report(string id)
    {
        if (!sSignedIn)
            return; // не вошёл — отправится при следующем запуске
        string platformId = PlatformId(id);
        if (platformId != null)
            Social.ReportProgress(platformId, 100.0, ok =>
            {
                if (!ok)
                    Debug.Log("Достижение не отправлено: " + platformId);
            });
    }

    private static void SyncAll()
    {
        foreach (Achievements.Def def in Achievements.All)
            if (Achievements.IsUnlocked(def.Id))
                Report(def.Id);
    }

    /// <summary>ID достижения на этой платформе; null — не заведено.</summary>
    private static string PlatformId(string id)
    {
#if UNITY_IOS
        return GameCenterPrefix + id;
#elif UNITY_ANDROID
        return GooglePlayIds.TryGetValue(id, out string gp) ? gp : null;
#else
        return null;
#endif
    }
}
#pragma warning restore 0618
