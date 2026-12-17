using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 把已加入 My Assets 的 Starter Assets Character Controllers 下载并导入本工程。
/// </summary>
[InitializeOnLoad]
public static class StarterAssetsImporter
{
    const string StatePath = "Library/StarterAssetsImport.state";
    const string PackagePath = "Library/StarterAssets.unitypackage";
    const string LogPath = "Library/StarterAssetsImport.log";

    static readonly string[] Hosts =
    {
        "https://packages-v2.unity.cn",
        "https://packages-v2.unity.com"
    };

    static readonly long[] KnownIds = { 196526, 196525, 20005964 };

    static double tokenWaitStart;

    static StarterAssetsImporter()
    {
        tokenWaitStart = EditorApplication.timeSinceStartup;
        EditorApplication.update += WaitForEditor;
    }

    static void WaitForEditor()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        if (string.IsNullOrEmpty(CloudProjectSettings.accessToken)
            && EditorApplication.timeSinceStartup - tokenWaitStart < 20d)
            return;
        EditorApplication.update -= WaitForEditor;
        Kick();
    }

    static void Kick()
    {
        Log("kick token " + (string.IsNullOrEmpty(CloudProjectSettings.accessToken) ? "missing" : "present"));
        if (AlreadyImported())
            return;
        if (File.Exists(StatePath))
        {
            var state = File.ReadAllText(StatePath).Trim();
            if (state == "done" || state == "importing" || state == "downloading")
                return;
        }
        File.WriteAllText(StatePath, "downloading");
        ListPurchases(0);
    }

    [MenuItem("Tools/失联航线/导入 Starter Assets")]
    public static void ImportFromMenu()
    {
        if (File.Exists(StatePath))
            File.Delete(StatePath);
        File.WriteAllText(StatePath, "downloading");
        ListPurchases(0);
    }

    static bool AlreadyImported()
    {
        return Directory.Exists("Assets/Starter Assets") || Directory.Exists("Assets/StarterAssets");
    }

    static void ListPurchases(int hostIndex)
    {
        if (hostIndex >= Hosts.Length)
        {
            TryKnownIds(0, 0);
            return;
        }
        var token = CloudProjectSettings.accessToken;
        if (string.IsNullOrEmpty(token))
        {
            Fail("编辑器没有登录令牌。请用 Unity Hub 打开本工程后再试。");
            return;
        }
        var url = Hosts[hostIndex] + "/-/api/purchases?offset=0&limit=100";
        var req = UnityWebRequest.Get(url);
        req.SetRequestHeader("Authorization", "Bearer " + token);
        var op = req.SendWebRequest();
        op.completed += _ =>
        {
            var body = req.downloadHandler != null ? req.downloadHandler.text : "";
            Log("purchases " + Hosts[hostIndex] + " " + req.responseCode + " bytes " + body.Length);
            if (req.result != UnityWebRequest.Result.Success)
            {
                req.Dispose();
                ListPurchases(hostIndex + 1);
                return;
            }
            long id = PickProduct(body);
            req.Dispose();
            if (id == 0)
            {
                ListPurchases(hostIndex + 1);
                return;
            }
            RequestDownload(hostIndex, id);
        };
    }

    static long PickProduct(string json)
    {
        var matches = Regex.Matches(json, "\"(packageId|id)\"\\s*:\\s*(\\d+)");
        long fallback = 0;
        foreach (Match match in matches)
        {
            if (!long.TryParse(match.Groups[2].Value, out var id))
                continue;
            int at = match.Index;
            int from = Math.Max(0, at - 400);
            string window = json.Substring(from, Math.Min(900, json.Length - from));
            if (window.IndexOf("Starter", StringComparison.OrdinalIgnoreCase) >= 0
                && (window.IndexOf("Character", StringComparison.OrdinalIgnoreCase) >= 0
                    || window.IndexOf("First", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                Log("matched product " + id);
                return id;
            }
            if (id == 196526 || id == 196525 || id == 20005964)
                fallback = id;
        }
        if (fallback != 0)
            Log("fallback product " + fallback);
        return fallback;
    }

    static void TryKnownIds(int hostIndex, int idIndex)
    {
        if (hostIndex >= Hosts.Length)
        {
            Fail("My Assets 里没有找到 Starter Assets。请确认添加的是 Character Controllers | URP，并且 Unity 账号与 Hub 一致。");
            return;
        }
        if (idIndex >= KnownIds.Length)
        {
            TryKnownIds(hostIndex + 1, 0);
            return;
        }
        RequestDownload(hostIndex, KnownIds[idIndex], () => TryKnownIds(hostIndex, idIndex + 1));
    }

    static void RequestDownload(int hostIndex, long id, Action onFail = null)
    {
        var token = CloudProjectSettings.accessToken;
        var url = Hosts[hostIndex] + "/-/api/legacy-package-download-info/" + id;
        var req = UnityWebRequest.Get(url);
        req.SetRequestHeader("Authorization", "Bearer " + token);
        var op = req.SendWebRequest();
        op.completed += _ =>
        {
            var body = req.downloadHandler != null ? req.downloadHandler.text : "";
            Log("download-info " + id + " " + Hosts[hostIndex] + " " + req.responseCode);
            if (req.result != UnityWebRequest.Result.Success)
            {
                Log(Trim(body));
                req.Dispose();
                if (onFail != null) onFail();
                else TryKnownIds(0, 0);
                return;
            }
            var link = Regex.Match(body, "\"url\"\\s*:\\s*\"(https:[^\"]+)\"");
            req.Dispose();
            if (!link.Success)
            {
                Log("no url in " + Trim(body));
                if (onFail != null) onFail();
                else Fail("下载地址解析失败。");
                return;
            }
            var fileUrl = link.Groups[1].Value.Replace("\\u0026", "&").Replace("\\/", "/");
            DownloadPackage(fileUrl);
        };
    }

    static void DownloadPackage(string fileUrl)
    {
        Log("downloading package");
        if (File.Exists(PackagePath))
            File.Delete(PackagePath);
        var req = new UnityWebRequest(fileUrl, UnityWebRequest.kHttpVerbGET);
        req.downloadHandler = new DownloadHandlerFile(PackagePath) { removeFileOnAbort = true };
        var op = req.SendWebRequest();
        op.completed += _ =>
        {
            if (req.result != UnityWebRequest.Result.Success)
            {
                Fail("包下载失败：" + req.error);
                req.Dispose();
                return;
            }
            req.Dispose();
            var length = new FileInfo(PackagePath).Length;
            Log("downloaded bytes " + length);
            if (length < 10000)
            {
                Fail("下载到的文件太小，不是完整资源包。");
                return;
            }
            File.WriteAllText(StatePath, "importing");
            AssetDatabase.importPackageCompleted += OnImported;
            AssetDatabase.importPackageFailed += OnFailed;
            AssetDatabase.ImportPackage(PackagePath, false);
        };
    }

    static void OnImported(string packageName)
    {
        AssetDatabase.importPackageCompleted -= OnImported;
        AssetDatabase.importPackageFailed -= OnFailed;
        File.WriteAllText(StatePath, "done");
        Log("imported " + packageName);
        Client.Resolve();
    }

    static void OnFailed(string packageName, string errorMessage)
    {
        AssetDatabase.importPackageCompleted -= OnImported;
        AssetDatabase.importPackageFailed -= OnFailed;
        Fail("导入失败：" + errorMessage);
    }

    static void Fail(string message)
    {
        Log("FAIL " + message);
        File.WriteAllText(StatePath, "failed");
        Debug.LogError("StarterAssetsImporter: " + message);
    }

    static void Log(string message)
    {
        Debug.Log("StarterAssetsImporter: " + message);
        File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss ") + message + "\n");
    }

    static string Trim(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        return text.Length > 300 ? text.Substring(0, 300) : text;
    }
}
