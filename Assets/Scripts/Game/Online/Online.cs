using System;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

/// <summary>
/// Аккаунт игрока в сервисах Unity (Unity Authentication). Без регистрации игрок — гость: Unity хранит его
/// на устройстве, прогресс в облаке привязан к этому гостевому аккаунту. Привязка Steam / Google Play Games /
/// Game Center (PlatformAccounts) делает аккаунт переносимым: на другом устройстве входишь тем же Steam —
/// и прогресс подтягивается (CloudProgress).
/// Ник — имя игрока Unity (Unity добавляет к нему «#1234», в игре показывается без хвоста).
/// </summary>
public static class Online
{
    /// <summary>Вошли или вышли, сменился ник или привязка — экраны обновляются.</summary>
    public static event Action Changed;

    public static bool SignedIn =>
        UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;

    /// <summary>Вход в сервисы Unity (гостем, если раньше не входили; один раз за запуск).</summary>
    public static async Task SignIn()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            RaiseChanged();
        }
    }

    /// <summary>Ник без «#1234»; пусто — ещё не задан.</summary>
    public static string Nickname
    {
        get
        {
            if (!SignedIn)
                return "";
            string name = AuthenticationService.Instance.PlayerName ?? "";
            int hash = name.LastIndexOf('#');
            return hash > 0 ? name.Substring(0, hash) : name;
        }
    }

    /// <summary>Ник, который видит соперник: свой — или «Игрок», если не задан.</summary>
    public static string NicknameOrDefault => string.IsNullOrEmpty(Nickname) ? L.T("Игрок") : Nickname;

    /// <summary>
    /// Проверить ник: 3–20 знаков, буквы, цифры, «_» и «-» (пробелы → «_»).
    /// null — подходит (clean — как он будет записан), иначе — причина для игрока.
    /// </summary>
    public static string CheckNickname(string raw, out string clean)
    {
        var sb = new StringBuilder();
        foreach (char c in (raw ?? "").Trim())
        {
            if (char.IsWhiteSpace(c))
                sb.Append('_');
            else if (char.IsLetterOrDigit(c) || c == '_' || c == '-')
                sb.Append(c);
            else
            {
                clean = null;
                return L.T("В нике можно использовать буквы, цифры, «_» и «-».");
            }
        }
        clean = sb.ToString();
        if (clean.Length < 3 || clean.Length > 20)
            return L.T("Ник — от 3 до 20 знаков.");
        return null;
    }

    /// <summary>Сменить ник. null — получилось, иначе — причина.</summary>
    public static async Task<string> SetNickname(string raw)
    {
        string problem = CheckNickname(raw, out string clean);
        if (problem != null)
            return problem;
        try
        {
            await SignIn();
            await AuthenticationService.Instance.UpdatePlayerNameAsync(clean);
            RaiseChanged();
            return null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Ник: " + e.Message);
            return L.T("Не удалось сохранить ник. Проверь интернет и попробуй ещё раз.");
        }
    }

    /// <summary>Привязан ли аккаунт платформы: «steampowered.com», «google-play-games», «apple-game-center».</summary>
    public static bool HasIdentity(string typeId)
    {
        if (!SignedIn || AuthenticationService.Instance.PlayerInfo?.Identities == null)
            return false;
        foreach (Identity id in AuthenticationService.Instance.PlayerInfo.Identities)
            if (id.TypeId == typeId)
                return true;
        return false;
    }

    /// <summary>Аккаунт гостевой (ничего не привязано) — живёт только на этом устройстве.</summary>
    public static bool IsGuest => !HasIdentity(PlatformAccounts.SteamType) && !HasIdentity(PlatformAccounts.GoogleType)
                                  && !HasIdentity(PlatformAccounts.GameCenterType);

    public static void RaiseChanged() => Changed?.Invoke();
}
