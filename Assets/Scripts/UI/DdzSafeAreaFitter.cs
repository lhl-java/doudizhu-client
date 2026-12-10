using UnityEngine;

namespace Doudizhu.UI
{
    /// <summary>
    /// Applies device notch / foldable / home indicator / Mini-Game top-right capsule
    /// and Console TV overscan safe areas across PC (16:9 & 16:10 Steam Deck), Mobile/HarmonyOS,
    /// WebGL/WASM Mini-Games, and reserved Consoles.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class DdzSafeAreaFitter : MonoBehaviour
    {
        [Tooltip("Extra right-side margin (normalized 0..0.25) for WeChat/Douyin/Kuaishou/QQ mini-game capsule.")]
        [Range(0f, 0.25f)]
        public float miniGameRightPadding = 0f;

        [Tooltip("Uniform TV overscan margin (normalized 0..0.06) for reserved Console platforms.")]
        [Range(0f, 0.06f)]
        public float overscanMargin = 0f;

        private RectTransform _rt;
        private Rect _lastSafe;
        private Vector2Int _lastScreen;
        private float _lastRightPad = -1f;
        private float _lastOverscan = -1f;
        private float _pollTimer;

        public void ConfigurePlatformMargins(float extraRightMargin, float consoleOverscan)
        {
            miniGameRightPadding = Mathf.Clamp(extraRightMargin, 0f, 0.25f);
            overscanMargin = Mathf.Clamp(consoleOverscan, 0f, 0.06f);
            Apply();
        }

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplyIfChanged();
        }

        private void Update()
        {
            _pollTimer += Time.unscaledDeltaTime;
            if (_pollTimer < 0.35f) return;
            _pollTimer = 0f;
            ApplyIfChanged();
        }

        private void ApplyIfChanged()
        {
            if (_lastSafe != Screen.safeArea ||
                _lastScreen.x != Screen.width ||
                _lastScreen.y != Screen.height ||
                !Mathf.Approximately(_lastRightPad, miniGameRightPadding) ||
                !Mathf.Approximately(_lastOverscan, overscanMargin))
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null || Screen.width <= 0 || Screen.height <= 0) return;

            _lastSafe = Screen.safeArea;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            _lastRightPad = miniGameRightPadding;
            _lastOverscan = overscanMargin;

            Vector2 min = _lastSafe.position;
            Vector2 max = _lastSafe.position + _lastSafe.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            if (miniGameRightPadding > 0f)
                max.x = Mathf.Min(max.x, 1f - miniGameRightPadding);

            if (overscanMargin > 0f)
            {
                min.x = Mathf.Max(min.x, overscanMargin);
                min.y = Mathf.Max(min.y, overscanMargin);
                max.x = Mathf.Min(max.x, 1f - overscanMargin);
                max.y = Mathf.Min(max.y, 1f - overscanMargin);
            }

            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
