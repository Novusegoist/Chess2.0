using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Chess2.Core.Net;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

/// <summary>
/// Игра по коду через Unity Relay: сервер-посредник Unity пересылает сообщения, поэтому не нужны
/// ни открытые порты, ни белый адрес — работает с мобильного интернета, из другого города, между ПК,
/// Mac и телефонами. Хост получает код из 6 знаков (JoinCode), гость его вводит.
///
/// Сообщения — те же строки, что и по TCP (NetMatch), по надёжному упорядоченному каналу Unity Transport.
/// Вход в сервисы Unity — анонимный (без регистрации). Проект должен быть привязан к Unity Cloud
/// (Project Settings → Services), а Relay включён в Unity Cloud Dashboard.
/// </summary>
public sealed class RelayTransport : INetTransport
{
    private const string Protocol = "dtls"; // шифрованный UDP: работает на ПК, Mac, Android и iOS

    public TransportStatus Status { get; private set; } = TransportStatus.Connecting;
    public string Error { get; private set; }

    /// <summary>Код комнаты (только у хоста; null, пока Relay его не выдал).</summary>
    public string JoinCode { get; private set; }

    private readonly bool mHost;
    private NetworkDriver mDriver;
    private NetworkPipeline mPipe;
    private NetworkConnection mConn;
    private readonly Queue<string> mIncoming = new Queue<string>();
    private int mLastTickFrame = -1;

    private RelayTransport(bool host)
    {
        mHost = host;
    }

    /// <summary>Создать комнату: код появится в JoinCode через секунду-другую.</summary>
    public static RelayTransport Host()
    {
        var t = new RelayTransport(true);
        t.StartHost();
        return t;
    }

    /// <summary>Войти в комнату по коду друга.</summary>
    public static RelayTransport Join(string code)
    {
        var t = new RelayTransport(false);
        t.StartJoin(NormalizeCode(code));
        return t;
    }

    /// <summary>Код без пробелов и в верхнем регистре (так его проще продиктовать и ввести).</summary>
    public static string NormalizeCode(string code)
    {
        var sb = new StringBuilder();
        foreach (char c in code ?? "")
            if (char.IsLetterOrDigit(c))
                sb.Append(char.ToUpperInvariant(c));
        return sb.ToString();
    }

    #region Подключение

    /// <summary>Вход в сервисы Unity (анонимный, один раз за запуск).</summary>
    internal static async Task SignIn()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private async void StartHost()
    {
        try
        {
            await SignIn();
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(1);
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            if (Status == TransportStatus.Closed)
                return; // пока ждали, игрок передумал
            CreateDriver(allocation.ToRelayServerData(Protocol));
            if (mDriver.Bind(NetworkEndpoint.AnyIpv4) != 0 || mDriver.Listen() != 0)
            {
                Fail(L.T("Не удалось открыть комнату. Попробуй ещё раз."));
                return;
            }
            JoinCode = code;
            Status = TransportStatus.Listening;
        }
        catch (Exception e)
        {
            Fail(Describe(e));
        }
    }

    private async void StartJoin(string code)
    {
        if (code.Length < 4)
        {
            Fail(L.T("Код слишком короткий — проверь, что ввёл его целиком."));
            return;
        }
        try
        {
            await SignIn();
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);
            if (Status == TransportStatus.Closed)
                return;
            RelayServerData data = allocation.ToRelayServerData(Protocol);
            CreateDriver(data);
            if (mDriver.Bind(NetworkEndpoint.AnyIpv4) != 0)
            {
                Fail(L.T("Не удалось подключиться. Попробуй ещё раз."));
                return;
            }
            mConn = mDriver.Connect(data.Endpoint);
        }
        catch (Exception e)
        {
            Fail(Describe(e));
        }
    }

    private void CreateDriver(RelayServerData data)
    {
        var settings = new NetworkSettings(Unity.Collections.Allocator.Temp);
        settings.WithRelayParameters(ref data);
        mDriver = NetworkDriver.Create(settings);
        mPipe = mDriver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
    }

    private static string Describe(Exception e)
    {
        if (e is RelayServiceException relay && relay.Reason == RelayExceptionReason.JoinCodeNotFound)
            return L.T("Игра с таким кодом не найдена. Проверь код или попроси друга создать игру заново.");
        if (e is RequestFailedException)
            return L.T("Сервис игры по коду недоступен. Проверь интернет и попробуй ещё раз.");
        Debug.LogWarning("Relay: " + e);
        return L.T("Не удалось подключиться: ") + e.Message;
    }

    #endregion

    #region Обмен сообщениями

    /// <summary>Раз в кадр: обновить сеть, принять соперника, забрать пришедшие сообщения.</summary>
    private void Tick()
    {
        if (mLastTickFrame == Time.frameCount)
            return;
        mLastTickFrame = Time.frameCount;
        if (!mDriver.IsCreated || Status == TransportStatus.Closed)
            return;

        mDriver.ScheduleUpdate().Complete();

        if (mHost && !mConn.IsCreated)
        {
            NetworkConnection c = mDriver.Accept();
            if (c.IsCreated)
            {
                mConn = c;
                Status = TransportStatus.Connected;
            }
        }
        if (!mConn.IsCreated)
            return;

        NetworkEvent.Type ev;
        while ((ev = mDriver.PopEventForConnection(mConn, out DataStreamReader reader)) != NetworkEvent.Type.Empty)
        {
            switch (ev)
            {
                case NetworkEvent.Type.Connect:
                    Status = TransportStatus.Connected;
                    break;
                case NetworkEvent.Type.Data:
                    int length = reader.ReadInt();
                    if (length < 0 || length > reader.Length)
                        break;
                    var bytes = new byte[length];
                    reader.ReadBytes(new Span<byte>(bytes));
                    mIncoming.Enqueue(Encoding.UTF8.GetString(bytes));
                    break;
                case NetworkEvent.Type.Disconnect:
                    mConn = default;
                    Fail(L.T("Соединение с соперником потеряно"));
                    return;
            }
        }
    }

    TransportStatus INetTransport.Status
    {
        get
        {
            Tick();
            return Status;
        }
    }

    public bool Send(string line)
    {
        Tick();
        if (Status != TransportStatus.Connected || !mConn.IsCreated)
            return false;
        byte[] bytes = Encoding.UTF8.GetBytes(line);
        if (mDriver.BeginSend(mPipe, mConn, out DataStreamWriter writer) != 0)
            return false;
        writer.WriteInt(bytes.Length);
        writer.WriteBytes(new Span<byte>(bytes));
        if (writer.HasFailedWrites)
        {
            mDriver.AbortSend(writer);
            Debug.LogWarning("Relay: сообщение слишком длинное, не отправлено");
            return false;
        }
        return mDriver.EndSend(writer) >= 0;
    }

    public bool TryReceive(out string line)
    {
        Tick();
        if (mIncoming.Count > 0)
        {
            line = mIncoming.Dequeue();
            return true;
        }
        line = null;
        return false;
    }

    #endregion

    private void Fail(string error)
    {
        if (Status == TransportStatus.Closed)
            return;
        Error = error;
        Close();
    }

    public void Close()
    {
        if (Status == TransportStatus.Closed && !mDriver.IsCreated)
            return;
        Status = TransportStatus.Closed;
        if (mDriver.IsCreated)
        {
            if (mConn.IsCreated)
            {
                mDriver.Disconnect(mConn);
                mDriver.ScheduleUpdate().Complete(); // отправить «до свидания» сопернику
            }
            mDriver.Dispose();
        }
        mConn = default;
    }

    public void Dispose() => Close();
}
