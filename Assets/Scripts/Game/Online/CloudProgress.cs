using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Chess2.Core;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;

/// <summary>
/// Прогресс игрока в облаке (Unity Cloud Save): статистика, рейтинг, достижения, уроки, задачи дня.
/// Локально всё по-прежнему в PlayerPrefs; здесь — снимок этих значений и объединение с облачным:
///  - счётчики, лучшие значения, достижения, уроки — берётся большее (ничего не теряется);
///  - текущие значения (рейтинг, его история, текущие серии) — с того устройства, где играли позже.
/// Синхронизация: при запуске, после изменений (через 5 с) и при сворачивании игры.
/// «Сбросить» в статистике перезаписывает облако (иначе прогресс вернулся бы оттуда).
/// </summary>
public static class CloudProgress
{
    private const string CloudKey = "progress";
    private const string UpdatedKey = "chess2.cloud.updated";

    private enum Merge { Max, Latest }

    /// <summary>Когда последний раз удалось синхронизироваться (локальное время); null — ещё не было.</summary>
    public static DateTime? LastSync { get; private set; }

    /// <summary>Последняя ошибка синхронизации (null — всё хорошо).</summary>
    public static string Error { get; private set; }

    private static bool sDirty, sOverwrite, sBusy;
    private static float sDirtyAt;

    /// <summary>Прогресс изменился (игра, достижение, урок…) — отправить в облако чуть позже.</summary>
    public static void MarkDirty()
    {
        PlayerPrefs.SetString(UpdatedKey, DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
        sDirty = true;
        sDirtyAt = Time.realtimeSinceStartup;
    }

    /// <summary>Сброс статистики: в облако — как есть сейчас, без объединения.</summary>
    public static void MarkReset()
    {
        sOverwrite = true;
        MarkDirty();
    }

    /// <summary>Каждый кадр (из меню): отправить накопившиеся изменения через 5 секунд после последнего.</summary>
    public static void Tick()
    {
        if (sDirty && !sBusy && Time.realtimeSinceStartup - sDirtyAt > 5f)
            _ = Sync();
    }

    /// <summary>Игру сворачивают — отправить сразу (на телефоне её могут закрыть в фоне).</summary>
    public static void Flush()
    {
        if (sDirty && !sBusy)
            _ = Sync();
    }

    /// <summary>Загрузить облачный прогресс, объединить с локальным, записать и туда, и сюда.</summary>
    public static async Task Sync()
    {
        if (sBusy)
            return;
        sBusy = true;
        bool overwrite = sOverwrite;
        sDirty = false;
        sOverwrite = false;
        try
        {
            await Online.SignIn();
            Dictionary<string, string> local = Snapshot();
            Dictionary<string, string> merged = local;
            if (!overwrite)
            {
                Dictionary<string, Item> loaded = await CloudSaveService.Instance.Data.Player.LoadAsync(
                    new HashSet<string> { CloudKey }, new Unity.Services.CloudSave.Models.Data.Player.LoadOptions());
                if (loaded.TryGetValue(CloudKey, out Item item))
                {
                    merged = MergeSnapshots(local, item.Value.GetAs<Dictionary<string, string>>());
                    Apply(merged);
                }
            }
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { [CloudKey] = merged },
                new Unity.Services.CloudSave.Models.Data.Player.SaveOptions());
            LastSync = DateTime.Now;
            Error = null;
            Chess2.Core.Net.NetMatch.LocalRating = GameStats.Rating; // рейтинг мог прийти из облака
            GlobalLeaderboard.Submit(); // в общую таблицу — если рейтинг изменился
        }
        catch (Exception e)
        {
            Debug.LogWarning("Облако: " + e.Message);
            Error = L.T("Не удалось синхронизировать прогресс. Попробуем позже.");
            sDirty = true; // повторим при следующем изменении или сворачивании
            sOverwrite |= overwrite;
        }
        finally
        {
            sBusy = false;
            Online.RaiseChanged();
        }
    }

    #region Ключи и объединение

    /// <summary>Что хранится в облаке и как объединяется.</summary>
    private static IEnumerable<(string key, Merge merge)> Keys()
    {
        const string stats = "chess2.stats.";
        for (int row = 0; row < GameStats.Rows; row++)
            foreach (GameStats.Outcome o in new[] { GameStats.Outcome.Win, GameStats.Outcome.Loss, GameStats.Outcome.Draw })
                yield return (stats + row + "." + o, Merge.Max);
        yield return (stats + "bestStreak", Merge.Max);
        yield return (stats + "kingsFelled", Merge.Max);
        yield return (stats + "ratingPeak", Merge.Max);
        yield return (stats + "ratedGames", Merge.Max);
        yield return (stats + "streak", Merge.Latest);
        yield return (stats + "rating", Merge.Latest);
        yield return (stats + "ratingHistory", Merge.Latest);

        foreach (Achievements.Def def in Achievements.All)
            yield return ("chess2.ach." + def.Id, Merge.Max);
        yield return ("chess2.ach.count.ghosts", Merge.Max);

        foreach (Lesson lesson in Tutorial.Lessons)
            yield return ("chess2.lesson." + lesson.Id, Merge.Max);

        yield return ("chess2.daily.total", Merge.Max);
        yield return ("chess2.daily.best", Merge.Max);
        yield return ("chess2.daily.last", Merge.Latest);
        yield return ("chess2.daily.streak", Merge.Latest);
    }

    private static bool IsString(string key) => key.EndsWith("ratingHistory", StringComparison.Ordinal);

    /// <summary>Локальные значения: «i:5» — число, «s:…» — строка; отсутствующие ключи не пишутся.</summary>
    private static Dictionary<string, string> Snapshot()
    {
        var d = new Dictionary<string, string>();
        foreach (var (key, _) in Keys())
        {
            if (!PlayerPrefs.HasKey(key))
                continue;
            d[key] = IsString(key)
                ? "s:" + PlayerPrefs.GetString(key)
                : "i:" + PlayerPrefs.GetInt(key).ToString(CultureInfo.InvariantCulture);
        }
        d["updated"] = PlayerPrefs.GetString(UpdatedKey, "0");
        return d;
    }

    private static Dictionary<string, string> MergeSnapshots(Dictionary<string, string> local, Dictionary<string, string> cloud)
    {
        if (cloud == null)
            return local;
        long Updated(Dictionary<string, string> d) =>
            d.TryGetValue("updated", out string u) && long.TryParse(u, NumberStyles.Integer, CultureInfo.InvariantCulture, out long t) ? t : 0;
        bool cloudNewer = Updated(cloud) > Updated(local);

        var result = new Dictionary<string, string>();
        foreach (var (key, merge) in Keys())
        {
            bool hasL = local.TryGetValue(key, out string l);
            bool hasC = cloud.TryGetValue(key, out string c);
            if (!hasL && !hasC)
                continue;
            if (!hasL || !hasC)
            {
                result[key] = hasL ? l : c;
                continue;
            }
            if (merge == Merge.Latest)
                result[key] = cloudNewer ? c : l;
            else
                result[key] = Number(c) > Number(l) ? c : l;
        }
        result["updated"] = Math.Max(Updated(local), Updated(cloud)).ToString(CultureInfo.InvariantCulture);
        return result;
    }

    private static long Number(string v) =>
        v != null && v.StartsWith("i:", StringComparison.Ordinal)
        && long.TryParse(v.Substring(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) ? n : 0;

    /// <summary>Записать объединённые значения обратно в PlayerPrefs.</summary>
    private static void Apply(Dictionary<string, string> merged)
    {
        foreach (var (key, _) in Keys())
        {
            if (!merged.TryGetValue(key, out string v) || v == null || v.Length < 2)
                continue;
            if (v.StartsWith("s:", StringComparison.Ordinal))
                PlayerPrefs.SetString(key, v.Substring(2));
            else
                PlayerPrefs.SetInt(key, (int)Number(v));
        }
        if (merged.TryGetValue("updated", out string u))
            PlayerPrefs.SetString(UpdatedKey, u);
        PlayerPrefs.Save();
    }

    #endregion
}
