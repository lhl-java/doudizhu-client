using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Doudizhu.Art
{
    [Serializable]
    public class AtlasTextureEntry
    {
        public string file;
        public int width;
        public int height;
    }

    [Serializable]
    public class AtlasFrameEntry
    {
        public string id;
        public string source;
        public int texture;
        public float[] rect; // [x, y, w, h] top-left origin
        public float[] pivot;
    }

    [Serializable]
    public class NineSliceInsetsData
    {
        public float left;
        public float top;
        public float right;
        public float bottom;
    }

    [Serializable]
    public class ControlMetricEntry
    {
        public string file;
        public NineSliceInsetsData nineSliceInsets;
    }

    [Serializable]
    public class ControlMetricsManifest
    {
        public List<ControlMetricEntry> assets = new List<ControlMetricEntry>();
    }

    [Serializable]
    public class AtlasManifest
    {
        public List<AtlasTextureEntry> textures = new List<AtlasTextureEntry>();
        public List<AtlasFrameEntry> frames = new List<AtlasFrameEntry>();
    }

    public class ActorEntry
    {
        public string name;
        public string master;
        public string win;
        public string lose;
        public Dictionary<string, string> expressions = new Dictionary<string, string>();
        public float[] anchor;
    }

    public class CostumePosePaths
    {
        public string master;
        public string win;
        public string lose;
    }

    public class CostumeEntry
    {
        public string id;
        public string name;
        public string file;
        public string characterId;
        public CostumePosePaths poses;
    }

    public class RuntimeIndexManifest
    {
        public Dictionary<string, string> scenes = new Dictionary<string, string>();
        public Dictionary<string, string> tables = new Dictionary<string, string>();
        public Dictionary<string, ActorEntry> actors = new Dictionary<string, ActorEntry>();
        public List<CostumeEntry> costumes = new List<CostumeEntry>();
        public Dictionary<string, string> brand = new Dictionary<string, string>();
        public Dictionary<string, string> cards = new Dictionary<string, string>();
    }

    [Serializable]
    public class FxKeyframe
    {
        public float atMs;
        public float alpha;
        public float scale;
        public float x;
        public float y;
        public float rotation;
    }

    [Serializable]
    public class FxTimelineData
    {
        public string id;
        public float durationMs;
        public bool loop;
        public string blend;
        public float maxDisplaySize = 384f;
        public List<FxKeyframe> keyframes = new List<FxKeyframe>();
    }

    [Serializable]
    public class ActorKeyframe
    {
        public float atMs;
        public string pose;
        public float x;
        public float y;
        public float scaleX = 1f;
        public float scaleY = 1f;
        public float rotationDeg;
    }

    [Serializable]
    public class ActorClipData
    {
        public string id;
        public string actor;
        public string action;
        public float durationMs = 1600f;
        public bool loop = true;
        public List<ActorKeyframe> keyframes = new List<ActorKeyframe>();
    }

    /// <summary>
    /// Cross-5-platform production art catalog & atlas slicer.
    /// Reads exported StreamingAssets/DdzArt (or HTTPS CDN root for WeChat Mini-Game / WebGL)
    /// without ever bundling the 584 MiB raw art repository.
    /// </summary>
    public sealed class DdzArtLoader : MonoBehaviour
    {
        [Tooltip("Leave empty to read StreamingAssets/DdzArt; set HTTPS CDN root for WeChat Mini-Game remote subpackages.")]
        public string remoteBaseUrl = "";

        public bool IsReady { get; private set; }
        public float LoadProgress { get; private set; }
        public AtlasManifest Atlas { get; private set; }
        public RuntimeIndexManifest RuntimeIndex { get; private set; }

        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> _atlasSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> _standaloneSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, FxTimelineData> _fxTimelines = new Dictionary<string, FxTimelineData>(StringComparer.Ordinal);
        private readonly Dictionary<string, ActorClipData> _actorClips = new Dictionary<string, ActorClipData>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _sourceToAtlasId = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector4> _nineSliceBorders = new Dictionary<string, Vector4>(StringComparer.Ordinal);
        private readonly List<Texture2D> _atlasTextures = new List<Texture2D>();
        private readonly List<string> _deferredStandalones = new List<string>();
        private bool _deferredPreloadRunning;

        private static readonly string[] CoreFxIds =
        {
            "deal-trail", "play-glow", "bomb-burst", "rocket-trail",
            "spring-petals", "counter-spring-leaves", "win-gold", "lose-cloud",
            "rank-up", "reward-sparkle", "turn-ring", "loading-ring"
        };

        private static readonly string[] ActorIds = { "daotong", "taohua", "hulu" };
        private static readonly string[] ActorActions = { "idle", "think", "play", "win", "lose" };

        public string ResolveUrl(string relativeAssetPath)
        {
            string clean = (relativeAssetPath ?? string.Empty).Replace('\\', '/').TrimStart('/');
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

        public static string ResolveLocalDiskPath(string relativeAssetPath)
        {
            string clean = (relativeAssetPath ?? string.Empty).Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
            return Path.Combine(Application.streamingAssetsPath, "DdzArt", clean);
        }

        public IEnumerator PreloadAllCoreAsync(Action<float, string> onProgress = null)
        {
            IsReady = false;
            LoadProgress = 0.05f;
            onProgress?.Invoke(LoadProgress, "读取美术图集与索引...");

            string atlasJson = null;
            yield return FetchText("assets/game/atlas.json", (txt, err) => atlasJson = txt);
            if (!string.IsNullOrEmpty(atlasJson))
            {
                Atlas = JsonConvert.DeserializeObject<AtlasManifest>(atlasJson);
            }

            string runtimeJson = null;
            yield return FetchText("assets/game/runtime-index.json", (txt, err) => runtimeJson = txt);
            if (!string.IsNullOrEmpty(runtimeJson))
            {
                RuntimeIndex = JsonConvert.DeserializeObject<RuntimeIndexManifest>(runtimeJson);
            }

            string metricsJson = null;
            yield return FetchText("assets/ui/runtime-kit/control-metrics.json", (txt, err) => metricsJson = txt);
            LoadNineSliceMetrics(metricsJson);

            LoadProgress = 0.15f;
            onProgress?.Invoke(LoadProgress, "加载生产图集纹理...");

            _atlasTextures.Clear();
            if (Atlas?.textures != null)
            {
                for (int i = 0; i < Atlas.textures.Count; i++)
                {
                    Texture2D tex = null;
                    yield return LoadTextureAsync(Atlas.textures[i].file, (t, _) => tex = t);
                    _atlasTextures.Add(tex);
                }
                BuildAtlasSprites();
            }

            LoadProgress = 0.45f;
            onProgress?.Invoke(LoadProgress, "加载庭院场景、牌桌与道家角色...");

            // Preload ONLY active boot scenes + base actor master poses before showing lobby;
            // queue secondary scenes, table surfaces, and win/lose poses for background pre-warm.
            var coreStandalones = new List<string>();
            _deferredStandalones.Clear();
            if (RuntimeIndex?.scenes != null)
            {
                foreach (var kv in RuntimeIndex.scenes)
                {
                    if (kv.Key == "lobby" || kv.Key == "cny-lobby") coreStandalones.Add(kv.Value);
                    else _deferredStandalones.Add(kv.Value);
                }
            }
            if (RuntimeIndex?.tables != null)
            {
                foreach (var kv in RuntimeIndex.tables)
                {
                    if (kv.Key == "cny-fortune") coreStandalones.Add(kv.Value);
                    else _deferredStandalones.Add(kv.Value);
                }
            }
            if (RuntimeIndex?.brand != null && RuntimeIndex.brand.TryGetValue("title", out string titlePath))
            {
                coreStandalones.Add(titlePath);
            }
            if (RuntimeIndex?.actors != null)
            {
                foreach (var kv in RuntimeIndex.actors)
                {
                    if (!string.IsNullOrEmpty(kv.Value.master)) coreStandalones.Add(kv.Value.master);
                    if (!string.IsNullOrEmpty(kv.Value.win)) _deferredStandalones.Add(kv.Value.win);
                    if (!string.IsNullOrEmpty(kv.Value.lose)) _deferredStandalones.Add(kv.Value.lose);
                }
            }

            for (int i = 0; i < coreStandalones.Count; i++)
            {
                string path = coreStandalones[i];
                yield return LoadStandaloneSpriteAsync(path, null);
                LoadProgress = 0.45f + 0.35f * ((i + 1f) / Math.Max(1, coreStandalones.Count));
                onProgress?.Invoke(LoadProgress, $"加载核心资源 ({i + 1}/{coreStandalones.Count})...");
            }

            // Load 12 FX timelines & 15 actor keyframe clips (tiny JSON files)
            onProgress?.Invoke(0.85f, "加载角色动作与 12 组牌局特效时序...");
            foreach (string fxId in CoreFxIds)
            {
                yield return FetchText($"assets/fx/{fxId}.timeline.json", (txt, _) =>
                {
                    if (!string.IsNullOrEmpty(txt))
                    {
                        var data = JsonConvert.DeserializeObject<FxTimelineData>(txt);
                        if (data != null) _fxTimelines[fxId] = data;
                    }
                });
            }
            foreach (string actorId in ActorIds)
            {
                foreach (string act in ActorActions)
                {
                    string clipId = $"{actorId}_{act}";
                    yield return FetchText($"assets/animations/characters/{clipId}.json", (txt, _) =>
                    {
                        if (!string.IsNullOrEmpty(txt))
                        {
                            var data = JsonConvert.DeserializeObject<ActorClipData>(txt);
                            if (data != null) _actorClips[clipId] = data;
                        }
                    });
                }
            }

            LoadProgress = 1f;
            IsReady = true;
            onProgress?.Invoke(1f, "道友请出牌 · 资源就绪");
        }

        public IEnumerator PreloadDeferredStandalonesAsync()
        {
            if (_deferredPreloadRunning || _deferredStandalones.Count == 0) yield break;
            _deferredPreloadRunning = true;
            for (int i = 0; i < _deferredStandalones.Count; i++)
            {
                string path = _deferredStandalones[i];
                if (!string.IsNullOrEmpty(path) && GetCachedStandaloneSprite(path) == null)
                {
                    yield return LoadStandaloneSpriteAsync(path, null);
                }
            }
            _deferredPreloadRunning = false;
        }

        public Sprite GetAtlasSprite(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_atlasSprites.TryGetValue(id, out Sprite s)) return s;
            if (_sourceToAtlasId.TryGetValue(id, out string mapped) && _atlasSprites.TryGetValue(mapped, out s)) return s;
            return null;
        }

        public Sprite GetCardSprite(uint cardId) => GetAtlasSprite(Gameplay.DdzCardRules.CardAtlasId(cardId));

        public Sprite GetCachedStandaloneSprite(string relPath)
        {
            if (string.IsNullOrEmpty(relPath)) return null;
            if (_standaloneSprites.TryGetValue(relPath, out Sprite s)) return s;
            if (GetAtlasSprite(relPath) is Sprite atlasSprite) return atlasSprite;
            return null;
        }

        public string ResolveActorPosePath(string actorId, string costumeId, string pose)
        {
            if (RuntimeIndex == null) return null;
            string p = string.IsNullOrEmpty(pose) ? "master" : pose;
            string aid = string.IsNullOrEmpty(actorId) ? "daotong" : actorId;

            if (aid == "daotong" && !string.IsNullOrEmpty(costumeId) && costumeId != "daotong_base" && costumeId != "default" && RuntimeIndex.costumes != null)
            {
                for (int i = 0; i < RuntimeIndex.costumes.Count; i++)
                {
                    var c = RuntimeIndex.costumes[i];
                    if (c.id == costumeId)
                    {
                        if (c.poses != null)
                        {
                            if (p == "win" && !string.IsNullOrEmpty(c.poses.win)) return c.poses.win;
                            if (p == "lose" && !string.IsNullOrEmpty(c.poses.lose)) return c.poses.lose;
                            if (!string.IsNullOrEmpty(c.poses.master)) return c.poses.master;
                        }
                        if (!string.IsNullOrEmpty(c.file)) return c.file;
                    }
                }
            }

            if (RuntimeIndex.actors != null && RuntimeIndex.actors.TryGetValue(aid, out ActorEntry actor))
            {
                if (p == "win" && !string.IsNullOrEmpty(actor.win)) return actor.win;
                if (p == "lose" && !string.IsNullOrEmpty(actor.lose)) return actor.lose;
                return actor.master;
            }
            return null;
        }

        public Sprite GetExpressionSprite(string actorId, string expression)
        {
            if (RuntimeIndex?.actors == null) return null;
            string aid = string.IsNullOrEmpty(actorId) ? "daotong" : actorId;
            if (!RuntimeIndex.actors.TryGetValue(aid, out ActorEntry actor) || actor.expressions == null) return null;
            string expr = string.IsNullOrEmpty(expression) ? "calm" : expression;
            if (actor.expressions.TryGetValue(expr, out string relPath))
            {
                return GetAtlasSprite(relPath);
            }
            return null;
        }

        public FxTimelineData GetFxTimeline(string fxId)
        {
            if (string.IsNullOrEmpty(fxId)) return null;
            _fxTimelines.TryGetValue(fxId, out FxTimelineData data);
            return data;
        }

        public ActorClipData GetActorClip(string actorId, string action)
        {
            string key = $"{(string.IsNullOrEmpty(actorId) ? "daotong" : actorId)}_{(string.IsNullOrEmpty(action) ? "idle" : action)}";
            _actorClips.TryGetValue(key, out ActorClipData data);
            return data;
        }

        public IEnumerator LoadStandaloneSpriteAsync(string relPath, Action<Sprite> onDone, Vector2? customPivot = null)
        {
            if (string.IsNullOrEmpty(relPath))
            {
                onDone?.Invoke(null);
                yield break;
            }
            if (_standaloneSprites.TryGetValue(relPath, out Sprite cached) && cached != null)
            {
                onDone?.Invoke(cached);
                yield break;
            }
            if (GetAtlasSprite(relPath) is Sprite fromAtlas)
            {
                onDone?.Invoke(fromAtlas);
                yield break;
            }

            Texture2D tex = null;
            yield return LoadTextureAsync(relPath, (t, _) => tex = t);
            if (tex == null)
            {
                onDone?.Invoke(null);
                yield break;
            }
            Vector2 piv = customPivot ?? new Vector2(0.5f, 0.5f);
            Vector4 border = ResolveNineSliceBorder(relPath, tex.width, tex.height);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), piv, 100f, 0u, SpriteMeshType.FullRect, border);
            sp.name = Path.GetFileNameWithoutExtension(relPath);
            _standaloneSprites[relPath] = sp;
            onDone?.Invoke(sp);
        }

        public IEnumerator LoadTextureAsync(string relPath, Action<Texture2D, string> onDone)
        {
            if (string.IsNullOrEmpty(relPath))
            {
                onDone?.Invoke(null, "empty path");
                yield break;
            }
            if (_textures.TryGetValue(relPath, out Texture2D cached) && cached != null)
            {
                onDone?.Invoke(cached, null);
                yield break;
            }
            string url = ResolveUrl(relPath);
            // nonReadable = true drops duplicate CPU-side RGBA32 copy, halving WebGL/mobile RAM.
            using (var req = UnityWebRequestTexture.GetTexture(url, true))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onDone?.Invoke(null, req.error);
                    yield break;
                }
                Texture2D tex = DownloadHandlerTexture.GetContent(req);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                _textures[relPath] = tex;
                onDone?.Invoke(tex, null);
            }
        }

        private IEnumerator FetchText(string relPath, Action<string, string> onDone)
        {
            string url = ResolveUrl(relPath);
            using (var req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onDone?.Invoke(null, req.error);
                    yield break;
                }
                onDone?.Invoke(req.downloadHandler.text, null);
            }
        }

        private void BuildAtlasSprites()
        {
            _atlasSprites.Clear();
            _sourceToAtlasId.Clear();
            if (Atlas?.frames == null) return;

            for (int i = 0; i < Atlas.frames.Count; i++)
            {
                var f = Atlas.frames[i];
                if (f == null || f.rect == null || f.rect.Length < 4) continue;
                if (f.texture < 0 || f.texture >= _atlasTextures.Count) continue;
                Texture2D tex = _atlasTextures[f.texture];
                if (tex == null) continue;

                // Convert JSON top-left rect [x, y, w, h] to Unity bottom-left Sprite rect.
                float x = f.rect[0];
                float w = f.rect[2];
                float h = f.rect[3];
                float y = tex.height - f.rect[1] - h;
                if (y < 0f || x < 0f || x + w > tex.width + 0.5f || y + h > tex.height + 0.5f) continue;

                Vector2 piv = (f.pivot != null && f.pivot.Length >= 2)
                    ? new Vector2(f.pivot[0], 1f - f.pivot[1])
                    : new Vector2(0.5f, 0.5f);

                Vector4 border = ResolveNineSliceBorder(f.source, w, h);
                Sprite sp = Sprite.Create(tex, new Rect(x, y, w, h), piv, 100f, 0u, SpriteMeshType.FullRect, border);
                sp.name = f.id;
                _atlasSprites[f.id] = sp;
                if (!string.IsNullOrEmpty(f.source))
                {
                    _sourceToAtlasId[f.source] = f.id;
                }
            }
        }

        private void LoadNineSliceMetrics(string metricsJson)
        {
            _nineSliceBorders.Clear();
            if (string.IsNullOrEmpty(metricsJson)) return;
            try
            {
                var manifest = JsonConvert.DeserializeObject<ControlMetricsManifest>(metricsJson);
                if (manifest?.assets == null) return;
                for (int i = 0; i < manifest.assets.Count; i++)
                {
                    var a = manifest.assets[i];
                    if (a == null || string.IsNullOrEmpty(a.file) || a.nineSliceInsets == null) continue;
                    string key = a.file.Replace('\\', '/').TrimStart('/');
                    // Unity Sprite.Create border order: (left, bottom, right, top)
                    _nineSliceBorders[key] = new Vector4(
                        Mathf.Max(0f, a.nineSliceInsets.left),
                        Mathf.Max(0f, a.nineSliceInsets.bottom),
                        Mathf.Max(0f, a.nineSliceInsets.right),
                        Mathf.Max(0f, a.nineSliceInsets.top));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Doudizhu] Failed to parse control-metrics.json nine-slice insets: {ex.Message}");
            }
        }

        private Vector4 ResolveNineSliceBorder(string sourcePath, float width, float height)
        {
            if (string.IsNullOrEmpty(sourcePath)) return Vector4.zero;
            string key = sourcePath.Replace('\\', '/').TrimStart('/');
            if (!_nineSliceBorders.TryGetValue(key, out Vector4 b)) return Vector4.zero;
            if (b.x + b.z >= width - 2f || b.y + b.w >= height - 2f) return Vector4.zero;
            return b;
        }
    }
}
