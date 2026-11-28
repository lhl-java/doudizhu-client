using UnityEngine;

namespace Doudizhu.UI
{
    /// <summary>
    /// Applies device notch / home indicator / WeChat Mini-Game capsule safe area
    /// while respecting the art repo's 64:27 & 16:9 landscape layout contract.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class DdzSafeAreaFitter : MonoBehaviour
    {
        [Tooltip("Extra right-side margin (normalized 0..0.15) for WeChat Mini-Game top-right capsule button.")]
        [Range(0f, 0.15f)]
        public float miniGameRightPadding = 0.04f;

        private RectTransform _rt;
        private Rect _lastSafe;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (_lastSafe != Screen.safeArea || _lastScreen.x != Screen.width || _lastScreen.y != Screen.height)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            _lastSafe = Screen.safeArea;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);

            Vector2 min = _lastSafe.position;
            Vector2 max = _lastSafe.position + _lastSafe.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

#if UNITY_WEBGL && !UNITY_EDITOR
            max.x = Mathf.Min(max.x, 1f - miniGameRightPadding);
#endif
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
