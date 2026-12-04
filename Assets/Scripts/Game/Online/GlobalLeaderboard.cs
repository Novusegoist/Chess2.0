using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

/// <summary>
/// Общая таблица лидеров по рейтингу — для всех платформ (ПК, Mac, Android, iOS), Unity Leaderboards.
/// Таблица «rating» описана в Assets/Online/rating.lb: выложить её в Unity Cloud — окно
/// Services → Deployment → Deploy (или создать в Unity Cloud → Leaderboards с id «rating», по убыванию,
/// «keep latest»). Рейтинг отправляется после каждой рейтинговой партии и при запуске.
/// Имя в таблице — ник аккаунта (Online.Nickname).
/// </summary>
public static class GlobalLeaderboard
{
    public const string Id = "rating";

    private static int sSent = -1;

    /// <summary>Отправить свой рейтинг (если он изменился и игрок уже сыграл рейтинговую партию).</summary>
    public static async void Submit()
    {
        if (GameStats.RatedGames == 0 || GameStats.Rating == sSent)
            return;
        int rating = GameStats.Rating;
        try
        {
            await Online.SignIn();
            await LeaderboardsService.Instance.AddPlayerScoreAsync(Id, rating);
            sSent = rating;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Таблица лидеров: " + e.Message); // нет интернета или таблицы ещё нет в Unity Cloud
        }
    }

    /// <summary>10 лучших и своё место (если ниже). done(строки, ошибка или null).</summary>
    public static async void Download(Action<List<LeaderRow>, string> done)
    {
        var rows = new List<LeaderRow>();
        try
        {
            await Online.SignIn();
            string me = AuthenticationService.Instance.PlayerId;
            LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(Id, new GetScoresOptions { Limit = 10 });
            foreach (LeaderboardEntry e in page.Results)
                rows.Add(Row(e, me));
            if (!rows.Exists(r => r.IsMe) && GameStats.RatedGames > 0)
            {
                try
                {
                    rows.Add(Row(await LeaderboardsService.Instance.GetPlayerScoreAsync(Id), me));
                }
                catch (Exception)
                {
                    // своего результата ещё нет — ничего страшного
                }
            }
            done(rows, null);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Таблица лидеров: " + e.Message);
            done(rows, L.T("Таблица лидеров недоступна. Проверь интернет и попробуй ещё раз."));
        }
    }

    private static LeaderRow Row(LeaderboardEntry e, string me)
    {
        string name = e.PlayerName ?? "";
        int hash = name.LastIndexOf('#');
        if (hash > 0)
            name = name.Substring(0, hash); // «Ник#1234» → «Ник»
        return new LeaderRow
        {
            Rank = e.Rank + 1, // в Unity места с нуля
            Name = string.IsNullOrEmpty(name) ? L.T("Игрок") : name,
            Score = (int)Math.Round(e.Score),
            IsMe = e.PlayerId == me
        };
    }
}
