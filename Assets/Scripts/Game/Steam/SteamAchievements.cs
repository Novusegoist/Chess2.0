// Достижения Steam — только в версии для ПК (Windows, Mac); на телефонах ничего не делает.
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
#define STEAM_SUPPORTED
#endif

using UnityEngine;
#if STEAM_SUPPORTED
using Steamworks;
#endif

/// <summary>
/// Дублирует достижения игры (Achievements) в Steam: открыли в игре — открылось и в Steam.
/// Имя в Steam — «ACH_» + id в верхнем регистре (ACH_FIRST_WIN, ACH_KING_FELL…). Сами достижения
/// с этими именами, названиями и иконками заводятся в Steamworks для своего AppID — список и иконки
/// в Tools/Steam (achievements.md). На тестовом AppID 480 их нет: Steam просто отвечает «нет такого».
/// Достижения, открытые без Steam (или до его запуска), отправляются при следующем запуске со Steam.
/// </summary>
public static class SteamAchievements
{
    public static string ApiName(string id) => "ACH_" + id.ToUpperInvariant();

#if STEAM_SUPPORTED
    private static bool sWarned;

    private static bool Ready => SteamService.Instance != null && SteamService.Instance.Ready;

    /// <summary>Достижение открыто в игре — открыть и в Steam.</summary>
    public static void Report(string id)
    {
        if (!Ready)
            return;
        if (Set(id))
            SteamUserStats.StoreStats();
    }

    /// <summary>При запуске: все открытые в игре достижения — в Steam (если там их ещё нет).</summary>
    public static void SyncAll()
    {
        if (!Ready)
            return;
        bool changed = false;
        foreach (Achievements.Def def in Achievements.All)
        {
            if (!Achievements.IsUnlocked(def.Id))
                continue;
            if (SteamUserStats.GetAchievement(ApiName(def.Id), out bool done) && done)
                continue;
            changed |= Set(def.Id);
        }
        if (changed)
            SteamUserStats.StoreStats();
    }

    private static bool Set(string id)
    {
        if (SteamUserStats.SetAchievement(ApiName(id)))
            return true;
        if (!sWarned)
        {
            sWarned = true; // на AppID 480 достижений игры нет — пишем один раз, без шума
            Debug.Log("Steam: достижение " + ApiName(id) + " не заведено для этого AppID (см. Tools/Steam/achievements.md)");
        }
        return false;
    }
#else
    public static void Report(string id) { }

    public static void SyncAll() { }
#endif
}
