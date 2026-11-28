using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace Doudizhu.Art
{
    /// <summary>
    /// Cross-platform production art loader that loads exported files from
    /// StreamingAssets/DdzArt (populated by scripts/sync-art.ps1) or remote CDN
    /// on WeChat Mini-Game / WebGL without bundling the 584 MiB source repo.
    /// </summary>
    public sealed class DdzArtLoader : MonoBehaviour
    {
        [Tooltip("Leave empty to read StreamingAssets/DdzArt; set HTTPS CDN root for WeChat Mini-Game remote subpackages.")]
        public string remoteBaseUrl = "";

        private readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

        public string ResolveUrl(string relativeAssetPath)
        {
            string clean = relativeAssetPath.TrimStart('/');
            if (!string.IsNullOrEmpty(remoteBaseUrl))
            {
                return remoteBaseUrl.TrimEnd('/') + "/" + clean;
            }
            string root = Application.streamingAssetsPath;
            if (!root.Contains("://"))
            {
                root = "file://" + root;
            }
            return root.TrimEnd('/') + "/DdzArt/" + clean;
        }

        public IEnumerator LoadTexture(string relativeAssetPath, Action<Texture2D, string> onDone)
        {
            if (_cache.TryGetValue(relativeAssetPath, out Texture2D cached) && cached != null)
            {
                onDone?.Invoke(cached, null);
                yield break;
            }
            string url = ResolveUrl(relativeAssetPath);
            using (var req = UnityWebRequestTexture.GetTexture(url, false))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onDone?.Invoke(null, req.error);
                    yield break;
                }
                Texture2D tex = DownloadHandlerTexture.GetContent(req);
                _cache[relativeAssetPath] = tex;
                onDone?.Invoke(tex, null);
            }
        }
    }
}
