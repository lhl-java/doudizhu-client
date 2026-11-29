using System;
using System.Collections;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Doudizhu.Net
{
    public class DdzRuntimeConfigData
    {
        [JsonProperty("httpBaseUrl")] public string HttpBaseUrl = "http://127.0.0.1:18082";
        [JsonProperty("remoteArtBaseUrl")] public string RemoteArtBaseUrl = "";
        [JsonProperty("preferWebSocketOnNative")] public bool PreferWebSocketOnNative = true;
    }

    /// <summary>
    /// Loads StreamingAssets/ddz-runtime-config.json across PC, Android (jar:file://),
    /// iOS, WebGL, and WeChat Mini-Game before initial art preload and server login.
    /// </summary>
    public static class DdzRuntimeConfig
    {
        public static IEnumerator LoadAsync(Action<DdzRuntimeConfigData> onLoaded)
        {
            var cfg = new DdzRuntimeConfigData();
            string root = Application.streamingAssetsPath;
            if (!root.Contains("://")) root = "file://" + root;
            string url = root.TrimEnd('/') + "/ddz-runtime-config.json";

            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 5;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrWhiteSpace(req.downloadHandler.text))
                {
                    try
                    {
                        var parsed = JsonConvert.DeserializeObject<DdzRuntimeConfigData>(req.downloadHandler.text);
                        if (parsed != null) cfg = parsed;
                    }
                    catch { }
                }
            }

            // Optional WebGL browser query overrides (?server=https://...&cdn=https://...)
            ApplyUrlOverrides(Application.absoluteURL, cfg);
            onLoaded?.Invoke(cfg);
        }

        private static void ApplyUrlOverrides(string absoluteUrl, DdzRuntimeConfigData cfg)
        {
            if (string.IsNullOrEmpty(absoluteUrl) || cfg == null) return;
            int q = absoluteUrl.IndexOf('?');
            if (q < 0 || q >= absoluteUrl.Length - 1) return;
            string[] pairs = absoluteUrl.Substring(q + 1).Split('&');
            foreach (string pair in pairs)
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0) continue;
                string key = Uri.UnescapeDataString(pair.Substring(0, eq));
                string val = Uri.UnescapeDataString(pair.Substring(eq + 1));
                if (key == "server" && !string.IsNullOrWhiteSpace(val)) cfg.HttpBaseUrl = val.Trim();
                else if (key == "cdn" && !string.IsNullOrWhiteSpace(val)) cfg.RemoteArtBaseUrl = val.Trim();
            }
        }
    }
}
