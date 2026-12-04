// Вход через аккаунт платформы: Steam (ПК), Google Play Games (Android), Game Center (iOS).
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX
#define STEAM_SUPPORTED
#endif

using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using UnityEngine;
#if STEAM_SUPPORTED
using Steamworks;
#endif
#if UNITY_ANDROID && GPGS_INSTALLED && !UNITY_EDITOR
using GooglePlayGames;
#endif

/// <summary>
/// Привязка аккаунта платформы к аккаунту игрока Unity — чтобы прогресс переезжал между устройствами.
/// Нажал «Войти через Steam»:
///  - этот Steam ещё ни к чему не привязан — он привязывается к текущему (гостевому) аккаунту, прогресс остаётся;
///  - уже привязан (играл на другом устройстве) — игра переключается на тот аккаунт, прогресс объединяется
///    (CloudProgress: счётчики — больший, достижения — все, рейтинг — самый свежий).
///
/// Что нужно настроить (Unity Cloud → проект → Player Authentication → Identity providers):
///  - Steam: свой AppID и Web API Key издателя (на тестовом 480 нельзя);
///  - Google Play Games: проект игровых сервисов в Play Console + плагин и символ GPGS_INSTALLED;
///  - Game Center: плагин Apple GameKit (подпись игрока Social API Unity не отдаёт) — пока не подключён.
/// </summary>
public static class PlatformAccounts
{
    public const string SteamType = "steampowered.com";
    public const string GoogleType = "google-play-games";
    public const string GameCenterType = "apple-game-center";

    /// <summary>Тип аккаунта этой платформы.</summary>
    public static string CurrentType =>
        Application.platform == RuntimePlatform.Android ? GoogleType
        : Application.platform == RuntimePlatform.IPhonePlayer ? GameCenterType
        : SteamType;

    /// <summary>Название для кнопки: «Steam», «Google Play Игры», «Game Center».</summary>
    public static string CurrentName =>
        CurrentType == GoogleType ? L.T("Google Play Игры") : CurrentType == GameCenterType ? "Game Center" : "Steam";

    /// <summary>Почему войти через платформу сейчас нельзя (null — можно).</summary>
    public static string Unavailable
    {
        get
        {
#if STEAM_SUPPORTED
            if (SteamService.Instance == null || !SteamService.Instance.Ready)
                return L.T("Steam не запущен.");
            if (SteamUtils.GetAppID().m_AppId == 480)
                return L.T("Вход через Steam заработает, когда у игры будет свой AppID в Steam.");
            return null;
#elif UNITY_ANDROID && GPGS_INSTALLED
            return null;
#elif UNITY_ANDROID
            return L.T("Вход через Google Play Игры появится в версии из Google Play.");
#elif UNITY_IOS
            return L.T("Вход через Game Center появится в версии из App Store.");
#else
            return L.T("На этой платформе вход через аккаунт недоступен.");
#endif
        }
    }

    /// <summary>Войти через платформу (привязать или переключиться). null — получилось, иначе — причина.</summary>
    public static async Task<string> SignIn()
    {
        string unavailable = Unavailable;
        if (unavailable != null)
            return unavailable;
        try
        {
            await Online.SignIn();
            Func<bool, Task> provider = await Credentials();
            if (provider == null)
                return L.T("Платформа не ответила. Попробуй ещё раз.");
            try
            {
                await provider(true); // привязать к текущему аккаунту
            }
            catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
            {
                // Этот аккаунт платформы уже у другого игрока Unity — переключаемся на него.
                AuthenticationService.Instance.SignOut(true);
                provider = await Credentials(); // билет одноразовый — берём новый
                if (provider == null)
                    return L.T("Платформа не ответила. Попробуй ещё раз.");
                await provider(false);
            }
            Online.RaiseChanged();
            await CloudProgress.Sync(); // подтянуть прогресс аккаунта и объединить с этим устройством
            return null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Вход через платформу: " + e);
            if (!Online.SignedIn)
                await Online.SignIn(); // не оставлять игрока без аккаунта
            return L.T("Не удалось войти. Проверь интернет и попробуй ещё раз.");
        }
    }

    /// <summary>
    /// Данные для входа от платформы → функция (link: true — привязать, false — войти). null — не получили.
    /// </summary>
    private static async Task<Func<bool, Task>> Credentials()
    {
#if STEAM_SUPPORTED
        string ticket = await SteamTicket();
        if (ticket == null)
            return null;
        string appId = SteamUtils.GetAppID().m_AppId.ToString();
        return link => link
            ? AuthenticationService.Instance.LinkWithSteamAsync(ticket, SteamIdentity, appId)
            : AuthenticationService.Instance.SignInWithSteamAsync(ticket, SteamIdentity, appId);
#elif UNITY_ANDROID && GPGS_INSTALLED && !UNITY_EDITOR
        var tcs = new TaskCompletionSource<string>();
        PlayGamesPlatform.Instance.RequestServerSideAccess(true, code => tcs.TrySetResult(code));
        string code = await tcs.Task;
        if (string.IsNullOrEmpty(code))
            return null;
        return link => link
            ? AuthenticationService.Instance.LinkWithGooglePlayGamesAsync(code)
            : AuthenticationService.Instance.SignInWithGooglePlayGamesAsync(code);
#else
        await Task.CompletedTask;
        return null;
#endif
    }

#if STEAM_SUPPORTED
    private const string SteamIdentity = "unityauthenticationservice";
    private static Callback<GetTicketForWebApiResponse_t> sTicketCallback;

    /// <summary>Билет Steam для веб-API (Unity проверяет его на своей стороне). null — Steam не ответил за 10 с.</summary>
    private static async Task<string> SteamTicket()
    {
        var tcs = new TaskCompletionSource<string>();
        sTicketCallback?.Dispose();
        sTicketCallback = Callback<GetTicketForWebApiResponse_t>.Create(r =>
        {
            if (r.m_eResult != EResult.k_EResultOK)
            {
                tcs.TrySetResult(null);
                return;
            }
            tcs.TrySetResult(BitConverter.ToString(r.m_rgubTicket, 0, r.m_cubTicket).Replace("-", ""));
        });
        SteamUser.GetAuthTicketForWebApi(SteamIdentity);
        Task done = await Task.WhenAny(tcs.Task, Task.Delay(10000));
        return done == tcs.Task ? tcs.Task.Result : null;
    }
#endif
}
