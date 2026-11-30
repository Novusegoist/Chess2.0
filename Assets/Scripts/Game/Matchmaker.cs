using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Chess2.Core.Net;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

/// <summary>
/// «Найти соперника»: случайный игрок онлайн через Unity Lobby + Relay.
/// 1) Ищем открытое лобби с теми же настройками (режим, время, «Разминка», версия протокола) — входим,
///    берём из него код Relay и подключаемся гостем.
/// 2) Нет такого — открываем комнату Relay и публичное лобби с её кодом, ждём (лобби «пингуем», иначе
///    Lobby его скроет через 30 с). Пока ждём, проверяем: вдруг кто-то открыл такое же лобби раньше нас
///    (оба искали одновременно) — тогда закрываем своё и идём к нему, чтобы двое не ждали друг друга вечно.
/// 3) Соперник подключился — лобби удаляем, дальше партию ведёт NetMatch как обычно.
/// Цвет у хоста — случайный.
/// </summary>
public sealed class Matchmaker
{
    private const float HeartbeatSeconds = 15f;
    private const float RecheckSeconds = 6f;

    /// <summary>Что сейчас происходит (для экрана ожидания).</summary>
    public string StatusText { get; private set; }

    /// <summary>Ошибка — поиск остановлен.</summary>
    public string Error { get; private set; }

    /// <summary>Готовое соединение (у гостя — сразу, у хоста — когда соперник подключился) и наша роль.</summary>
    public INetTransport Transport { get; private set; }
    public NetRole Role { get; private set; }

    private readonly NetSetup mTemplate;
    private RelayTransport mHostRelay;
    private Lobby mLobby;
    private bool mCancelled;
    private float mNextHeartbeat, mNextRecheck;
    private bool mBusy;

    private Matchmaker(NetSetup template)
    {
        mTemplate = template;
    }

    public static Matchmaker Start(NetSetup template)
    {
        var m = new Matchmaker(template);
        m.Run();
        return m;
    }

    /// <summary>Каждый кадр, пока ждём: сеть Relay, «пульс» лобби, проверка более старых лобби.</summary>
    public void Tick()
    {
        if (mCancelled || Transport != null || mHostRelay == null)
            return;

        TransportStatus status = ((INetTransport)mHostRelay).Status; // заодно обновляет сеть Relay
        if (status == TransportStatus.Connected)
        {
            Transport = mHostRelay;
            Role = NetRole.Host;
            mHostRelay = null;
            DeleteLobby(); // нашли — лобби больше не нужно
            return;
        }
        if (status == TransportStatus.Closed)
        {
            Fail(mHostRelay.Error ?? L.T("Не удалось открыть комнату. Попробуй ещё раз."));
            return;
        }
        if (mLobby == null || mBusy)
            return;
        if (Time.unscaledTime >= mNextHeartbeat)
        {
            mNextHeartbeat = Time.unscaledTime + HeartbeatSeconds;
            Heartbeat();
        }
        else if (Time.unscaledTime >= mNextRecheck)
        {
            mNextRecheck = Time.unscaledTime + RecheckSeconds;
            CheckOlderLobby();
        }
    }

    public void Cancel()
    {
        mCancelled = true;
        mHostRelay?.Close();
        mHostRelay = null;
        DeleteLobby();
    }

    #region Поиск

    private List<QueryFilter> Filters() => new List<QueryFilter>
    {
        new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT),
        new QueryFilter(QueryFilter.FieldOptions.N1, NetMatch.ProtocolVersion.ToString(), QueryFilter.OpOptions.EQ),
        new QueryFilter(QueryFilter.FieldOptions.N2, mTemplate.Mode.ToString(), QueryFilter.OpOptions.EQ),
        new QueryFilter(QueryFilter.FieldOptions.N3, mTemplate.TimeMinutes.ToString(), QueryFilter.OpOptions.EQ),
        new QueryFilter(QueryFilter.FieldOptions.N4, mTemplate.RandomSetup ? "1" : "0", QueryFilter.OpOptions.EQ),
    };

    private async void Run()
    {
        try
        {
            StatusText = L.T("Подключаемся к сервису…");
            await RelayTransport.SignIn();
            if (mCancelled)
                return;

            StatusText = L.T("Ищем соперника…");
            if (await TryJoinExisting())
                return;
            if (mCancelled)
                return;
            await OpenOwnLobby();
        }
        catch (Exception e)
        {
            Fail(Describe(e));
        }
    }

    /// <summary>Войти в чужое лобби с теми же настройками. true — вошли (или поиск отменён).</summary>
    private async Task<bool> TryJoinExisting()
    {
        try
        {
            Lobby lobby = await LobbyService.Instance.QuickJoinLobbyAsync(new QuickJoinLobbyOptions { Filter = Filters() });
            if (mCancelled)
            {
                await Leave(lobby);
                return true;
            }
            return JoinRelayOf(lobby);
        }
        catch (LobbyServiceException e) when (e.Reason == LobbyExceptionReason.NoOpenLobbies)
        {
            return false;
        }
    }

    /// <summary>Подключиться гостем к комнате Relay из лобби и выйти из лобби (хост его удалит сам).</summary>
    private bool JoinRelayOf(Lobby lobby)
    {
        if (lobby.Data == null || !lobby.Data.TryGetValue("code", out DataObject code) || string.IsNullOrEmpty(code.Value))
        {
            _ = Leave(lobby);
            return false;
        }
        StatusText = L.T("Соперник найден, подключаемся…");
        Transport = RelayTransport.Join(code.Value);
        Role = NetRole.Guest;
        _ = Leave(lobby);
        return true;
    }

    private async Task OpenOwnLobby()
    {
        StatusText = L.T("Открываем комнату…");
        mHostRelay = RelayTransport.Host();
        while (!mCancelled && mHostRelay != null && mHostRelay.JoinCode == null)
        {
            if (((INetTransport)mHostRelay).Status == TransportStatus.Closed)
                return; // ошибку покажет Tick
            await Task.Yield();
        }
        if (mCancelled || mHostRelay == null)
            return;

        var options = new CreateLobbyOptions
        {
            IsPrivate = false,
            Data = new Dictionary<string, DataObject>
            {
                // Код Relay видят только вошедшие в лобби; настройки — публичные, по ним ищут.
                ["code"] = new DataObject(DataObject.VisibilityOptions.Member, mHostRelay.JoinCode),
                ["v"] = new DataObject(DataObject.VisibilityOptions.Public, NetMatch.ProtocolVersion.ToString(), DataObject.IndexOptions.N1),
                ["mode"] = new DataObject(DataObject.VisibilityOptions.Public, mTemplate.Mode.ToString(), DataObject.IndexOptions.N2),
                ["time"] = new DataObject(DataObject.VisibilityOptions.Public, mTemplate.TimeMinutes.ToString(), DataObject.IndexOptions.N3),
                ["warmup"] = new DataObject(DataObject.VisibilityOptions.Public, mTemplate.RandomSetup ? "1" : "0", DataObject.IndexOptions.N4),
            }
        };
        mLobby = await LobbyService.Instance.CreateLobbyAsync("Ash & Crown", 2, options);
        if (mCancelled)
        {
            DeleteLobby();
            return;
        }
        mNextHeartbeat = Time.unscaledTime + HeartbeatSeconds;
        mNextRecheck = Time.unscaledTime + RecheckSeconds;
        StatusText = L.T("Ждём соперника… Как только кто-то начнёт поиск с такими же настройками, партия начнётся.");
    }

    /// <summary>Лобби без «пульса» Lobby скрывает через 30 секунд.</summary>
    private async void Heartbeat()
    {
        Lobby lobby = mLobby;
        if (lobby == null)
            return;
        try
        {
            await LobbyService.Instance.SendHeartbeatPingAsync(lobby.Id);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Lobby heartbeat: " + e.Message);
        }
    }

    /// <summary>
    /// Есть ли такое же лобби, открытое раньше нашего? Тогда переходим к нему: так из двух одновременно
    /// начавших поиск ровно один остаётся ждать, а второй к нему подключается.
    /// </summary>
    private async void CheckOlderLobby()
    {
        Lobby own = mLobby;
        if (own == null)
            return;
        mBusy = true;
        try
        {
            QueryResponse r = await LobbyService.Instance.QueryLobbiesAsync(new QueryLobbiesOptions
            {
                Count = 5,
                Filters = Filters(),
                Order = new List<QueryOrder> { new QueryOrder(true, QueryOrder.FieldOptions.Created) }
            });
            if (mCancelled || Transport != null || mLobby != own)
                return;
            foreach (Lobby other in r.Results)
            {
                if (other.Id == own.Id || other.HostId == AuthenticationService.Instance.PlayerId)
                    continue;
                bool older = other.Created < own.Created
                             || (other.Created == own.Created && string.CompareOrdinal(other.Id, own.Id) < 0);
                if (!older)
                    continue;
                // Закрываем своё и пробуем войти в более старое.
                mHostRelay?.Close();
                mHostRelay = null;
                DeleteLobby();
                Lobby joined = await LobbyService.Instance.JoinLobbyByIdAsync(other.Id);
                if (!JoinRelayOf(joined))
                    await OpenOwnLobby(); // не вышло — снова ждём у себя
                return;
            }
        }
        catch (LobbyServiceException e) when (e.Reason == LobbyExceptionReason.LobbyNotFound
                                              || e.Reason == LobbyExceptionReason.LobbyFull)
        {
            // Того лобби уже нет или его заняли — открываем своё заново.
            if (!mCancelled && Transport == null && mLobby == null)
                await OpenOwnLobby();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Lobby query: " + e.Message);
        }
        finally
        {
            mBusy = false;
        }
    }

    #endregion

    private async Task Leave(Lobby lobby)
    {
        try
        {
            await LobbyService.Instance.RemovePlayerAsync(lobby.Id, AuthenticationService.Instance.PlayerId);
        }
        catch (Exception)
        {
            // хост всё равно удалит лобби
        }
    }

    private async void DeleteLobby()
    {
        Lobby lobby = mLobby;
        mLobby = null;
        if (lobby == null)
            return;
        try
        {
            await LobbyService.Instance.DeleteLobbyAsync(lobby.Id);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Lobby delete: " + e.Message);
        }
    }

    private void Fail(string error)
    {
        if (mCancelled)
            return;
        Error = error;
        Cancel();
    }

    private static string Describe(Exception e)
    {
        if (e is LobbyServiceException lobby && lobby.Reason == LobbyExceptionReason.RateLimited)
            return L.T("Слишком много запросов к сервису. Подожди немного и попробуй снова.");
        if (e is Unity.Services.Core.RequestFailedException)
            return L.T("Сервис поиска соперника недоступен. Проверь интернет и попробуй ещё раз.");
        Debug.LogWarning("Matchmaker: " + e);
        return L.T("Не удалось найти соперника: ") + e.Message;
    }
}
