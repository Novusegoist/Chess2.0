using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Обновление ПК-версии (Windows и Mac, установленной не из Steam — Steam обновляет сам).
/// При запуске смотрит последний релиз на GitHub (Novusegoist/Chess2.0, «Releases»): если его номер
/// (tag вида v0.9.1) больше Application.version, в главном меню появляется «Доступна версия …».
/// Windows: «Обновить» скачивает установщик из релиза (AshAndCrown-Setup-*.exe), запускает его и закрывает игру
/// (установщик Inno Setup ставит новую версию поверх, сохранения не трогает). Mac: открывается страница релиза.
/// Выключается в опциях («Проверять обновления»). На телефонах не работает — там обновляют магазины.
/// </summary>
public static class UpdateChecker
{
    private const string LatestReleaseApi = "https://api.github.com/repos/Novusegoist/Chess2.0/releases/latest";

    /// <summary>Есть смысл проверять: ПК, не редактор.</summary>
    public static bool Supported => Platform.IsDesktop && !Application.isEditor;

    /// <summary>Найденная новая версия (null — нет или ещё не проверяли).</summary>
    public static Release Available { get; private set; }

    private static bool sChecked;

    [Serializable]
    private class Asset
    {
        public string name;
        public string browser_download_url;
        public long size;
    }

    [Serializable]
    private class ReleaseJson
    {
        public string tag_name;
        public string html_url;
        public bool draft;
        public bool prerelease;
        public Asset[] assets;
    }

    public sealed class Release
    {
        public string Version;
        public string PageUrl;
        public string InstallerUrl; // Windows: установщик; null — только страница
        public long InstallerSize;
    }

    /// <summary>Проверить один раз за запуск. done(релиз) — только если он новее.</summary>
    public static IEnumerator Check(Action<Release> done)
    {
        if (sChecked)
        {
            if (Available != null)
                done(Available);
            yield break;
        }
        sChecked = true;

        using (UnityWebRequest req = UnityWebRequest.Get(LatestReleaseApi))
        {
            req.SetRequestHeader("User-Agent", "AshAndCrown-Updater");
            req.SetRequestHeader("Accept", "application/vnd.github+json");
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
                yield break; // нет интернета, нет релизов (404) — молча, это не ошибка для игрока

            ReleaseJson json;
            try
            {
                json = JsonUtility.FromJson<ReleaseJson>(req.downloadHandler.text);
            }
            catch (Exception)
            {
                yield break;
            }
            if (json == null || json.draft || json.prerelease || !IsNewer(json.tag_name, Application.version))
                yield break;

            var release = new Release
            {
                Version = json.tag_name.TrimStart('v', 'V'),
                PageUrl = json.html_url
            };
            if (Application.platform == RuntimePlatform.WindowsPlayer && json.assets != null)
                foreach (Asset a in json.assets)
                    if (a.name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                        && a.name.IndexOf("Setup", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        release.InstallerUrl = a.browser_download_url;
                        release.InstallerSize = a.size;
                        break;
                    }
            Available = release;
            done(release);
        }
    }

    /// <summary>«v0.9.1» новее «0.9.0»? Некорректные номера — не новее.</summary>
    public static bool IsNewer(string tag, string current)
    {
        if (string.IsNullOrEmpty(tag))
            return false;
        return Version.TryParse(tag.TrimStart('v', 'V'), out Version remote)
               && Version.TryParse(current, out Version local)
               && remote > local;
    }

    /// <summary>
    /// Windows: скачать установщик во временную папку, запустить и закрыть игру.
    /// Нет установщика (Mac или релиз без .exe) — открыть страницу релиза.
    /// progress(0…1); error(текст) — если не получилось.
    /// </summary>
    public static IEnumerator Install(Release release, Action<float> progress, Action<string> error)
    {
        if (string.IsNullOrEmpty(release.InstallerUrl))
        {
            Application.OpenURL(release.PageUrl);
            yield break;
        }

        string path = Path.Combine(Path.GetTempPath(), $"AshAndCrown-Setup-{release.Version}.exe");
        using (UnityWebRequest req = UnityWebRequest.Get(release.InstallerUrl))
        {
            req.SetRequestHeader("User-Agent", "AshAndCrown-Updater");
            req.downloadHandler = new DownloadHandlerFile(path) { removeFileOnAbort = true };
            UnityWebRequestAsyncOperation op = req.SendWebRequest();
            while (!op.isDone)
            {
                progress(req.downloadProgress);
                yield return null;
            }
            if (req.result != UnityWebRequest.Result.Success)
            {
                error(L.T("Не удалось скачать обновление: ") + req.error);
                yield break;
            }
        }
        // Размер не совпал — файл повреждён, не запускаем.
        if (release.InstallerSize > 0 && new FileInfo(path).Length != release.InstallerSize)
        {
            error(L.T("Обновление скачалось не полностью. Попробуй ещё раз."));
            yield break;
        }

        progress(1f);
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception e)
        {
            error(L.T("Не удалось запустить установщик: ") + e.Message);
            yield break;
        }
        AppSettings.Save();
        Application.Quit(); // установщик заменит файлы игры
    }
}
