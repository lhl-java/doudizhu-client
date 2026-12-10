using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Doudizhu.Art
{
    /// <summary>
    /// Plays any of the 12 Daoist battle FX (bomb-burst, rocket-trail, deal-trail,
    /// play-glow, spring-petals, counter-spring-leaves, win-gold, lose-cloud, turn-ring, etc.)
    /// using the exact keyframe curves exported in assets/fx/*.timeline.json.
    /// </summary>
    public sealed class DdzFxPlayer : MonoBehaviour
    {
        private sealed class ActiveInstance
        {
            public GameObject Go;
            public RectTransform Rect;
            public Image Img;
            public FxTimelineData Timeline;
            public Vector2 Origin;
            public float ElapsedMs;
            public float BaseSize;
        }

        private DdzArtLoader _art;
        private readonly List<ActiveInstance> _active = new List<ActiveInstance>();
        private readonly Stack<GameObject> _pool = new Stack<GameObject>();

        public void Bind(DdzArtLoader art)
        {
            _art = art;
        }

        public void PlayFx(string fxId, Vector2 anchoredPosition, float sizeOverride = 0f)
        {
            if (_art == null || string.IsNullOrEmpty(fxId)) return;
            Sprite sp = _art.GetAtlasSprite(fxId);
            if (sp == null) return;

            FxTimelineData tl = _art.GetFxTimeline(fxId) ?? new FxTimelineData
            {
                id = fxId,
                durationMs = 700f,
                loop = false,
                maxDisplaySize = 360f,
                keyframes = new List<FxKeyframe>
                {
                    new FxKeyframe { atMs = 0f, alpha = 0f, scale = 0.35f },
                    new FxKeyframe { atMs = 120f, alpha = 1f, scale = 1.05f },
                    new FxKeyframe { atMs = 700f, alpha = 0f, scale = 1.15f }
                }
            };

            GameObject go = _pool.Count > 0 ? _pool.Pop() : new GameObject($"FX_{fxId}", typeof(RectTransform), typeof(Image));
            go.name = $"FX_{fxId}";
            if (go.transform.parent != transform) go.transform.SetParent(transform, false);
            go.SetActive(true);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float baseSize = sizeOverride > 0f ? sizeOverride : Mathf.Min(384f, tl.maxDisplaySize > 0f ? tl.maxDisplaySize : 320f);
            rt.sizeDelta = new Vector2(baseSize, baseSize);
            rt.anchoredPosition = anchoredPosition;

            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;

            var inst = new ActiveInstance
            {
                Go = go,
                Rect = rt,
                Img = img,
                Timeline = tl,
                Origin = anchoredPosition,
                ElapsedMs = 0f,
                BaseSize = baseSize
            };
            ApplySample(inst, 0f);
            _active.Add(inst);
        }

        public void ClearAll()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                Recycle(_active[i].Go);
            }
            _active.Clear();
        }

        private void Recycle(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (_pool.Count < 24) _pool.Push(go);
            else Destroy(go);
        }

        private void Update()
        {
            if (_active.Count == 0) return;
            float dtMs = Time.unscaledDeltaTime * 1000f;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var inst = _active[i];
                inst.ElapsedMs += dtMs;
                float dur = Mathf.Max(1f, inst.Timeline.durationMs);
                if (inst.ElapsedMs >= dur)
                {
                    if (inst.Timeline.loop)
                    {
                        inst.ElapsedMs %= dur;
                    }
                    else
                    {
                        Recycle(inst.Go);
                        _active.RemoveAt(i);
                        continue;
                    }
                }
                ApplySample(inst, inst.ElapsedMs);
            }
        }

        private static void ApplySample(ActiveInstance inst, float tMs)
        {
            var keys = inst.Timeline.keyframes;
            if (keys == null || keys.Count == 0) return;

            FxKeyframe a = keys[0];
            FxKeyframe b = keys[keys.Count - 1];
            for (int i = 0; i < keys.Count - 1; i++)
            {
                if (tMs >= keys[i].atMs && tMs <= keys[i + 1].atMs)
                {
                    a = keys[i];
                    b = keys[i + 1];
                    break;
                }
            }
            float span = Mathf.Max(0.001f, b.atMs - a.atMs);
            float u = Mathf.Clamp01((tMs - a.atMs) / span);

            float alpha = Mathf.Lerp(a.alpha, b.alpha, u);
            float scale = Mathf.Lerp(a.scale, b.scale, u);
            float dx = Mathf.Lerp(a.x, b.x, u) * inst.BaseSize;
            float dy = -Mathf.Lerp(a.y, b.y, u) * inst.BaseSize;
            float rot = -Mathf.Lerp(a.rotation, b.rotation, u);

            inst.Rect.anchoredPosition = inst.Origin + new Vector2(dx, dy);
            inst.Rect.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            inst.Rect.localRotation = Quaternion.Euler(0f, 0f, rot);
            var col = inst.Img.color;
            col.a = Mathf.Clamp01(alpha);
            inst.Img.color = col;
        }
    }
}
