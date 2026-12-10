using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Doudizhu.UI
{
    /// <summary>
    /// Interactive poker card view supporting tap and drag-swipe multi-selection
    /// consistently across PC mouse, Android/iOS touch, WebGL, and WeChat Mini-Game.
    /// </summary>
    public sealed class DdzCardView : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
    {
        private static bool _swipeActive;
        private static bool _swipeTargetSelected;
        private static int _swipeTouchedCount;

        public static event Action<int> SwipeGestureFinished;

        public uint CardId { get; private set; }
        public bool Selected { get; private set; }

        private RectTransform _rect;
        private Image _faceImg;
        private Image _glowImg;
        private GameObject _laiziTag;
        private float _baseY;
        private float _targetY;
        private bool _animatingLift;
        private Action<DdzCardView> _onSelectionChanged;

        public static void ResetSwipeState()
        {
            _swipeActive = false;
            _swipeTouchedCount = 0;
        }

        public void Setup(uint cardId, Sprite faceSprite, Sprite selectionGlowSprite, Vector2 size, Vector2 baseAnchoredPos, Action<DdzCardView> onSelectionChanged)
        {
            CardId = cardId;
            _baseY = baseAnchoredPos.y;
            _targetY = _baseY;
            _animatingLift = false;
            Selected = false;
            _onSelectionChanged = onSelectionChanged;

            _rect = GetComponent<RectTransform>();
            _rect.anchorMin = new Vector2(0.5f, 0f);
            _rect.anchorMax = new Vector2(0.5f, 0f);
            _rect.pivot = new Vector2(0.5f, 0f);
            _rect.sizeDelta = size;
            _rect.anchoredPosition = baseAnchoredPos;

            _faceImg = GetComponent<Image>();
            if (_faceImg == null) _faceImg = gameObject.AddComponent<Image>();
            _faceImg.sprite = faceSprite;
            _faceImg.preserveAspect = true;
            _faceImg.raycastTarget = true;

            Transform glowTf = transform.Find("SelectGlow");
            if (glowTf == null)
            {
                var g = new GameObject("SelectGlow", typeof(RectTransform), typeof(Image));
                g.transform.SetParent(transform, false);
                var grt = g.GetComponent<RectTransform>();
                grt.anchorMin = Vector2.zero;
                grt.anchorMax = Vector2.one;
                grt.offsetMin = new Vector2(-8f, -8f);
                grt.offsetMax = new Vector2(8f, 8f);
                _glowImg = g.GetComponent<Image>();
                _glowImg.raycastTarget = false;
            }
            else
            {
                _glowImg = glowTf.GetComponent<Image>();
            }
            _glowImg.sprite = selectionGlowSprite;
            _glowImg.preserveAspect = true;
            _glowImg.enabled = false;
            Selected = false;
            if (_laiziTag != null) _laiziTag.SetActive(false);
        }

        public void SetLaizi(bool isLaizi, Font font = null)
        {
            if (_faceImg != null)
                _faceImg.color = isLaizi ? new Color(1f, 0.94f, 0.72f, 1f) : Color.white;
            if (!isLaizi)
            {
                if (_laiziTag != null) _laiziTag.SetActive(false);
                return;
            }
            if (_laiziTag == null)
            {
                _laiziTag = new GameObject("LaiziTag", typeof(RectTransform), typeof(Image));
                _laiziTag.transform.SetParent(transform, false);
                var rt = _laiziTag.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.sizeDelta = new Vector2(38f, 38f);
                rt.anchoredPosition = new Vector2(-6f, -6f);
                var bg = _laiziTag.GetComponent<Image>();
                bg.color = new Color(0.86f, 0.16f, 0.12f, 0.94f);
                bg.raycastTarget = false;

                var txtGo = new GameObject("Txt", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(_laiziTag.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                var t = txtGo.GetComponent<Text>();
                t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                t.text = "癞";
                t.fontSize = 22;
                t.fontStyle = FontStyle.Bold;
                t.alignment = TextAnchor.MiddleCenter;
                t.color = new Color(1f, 0.93f, 0.45f, 1f);
                t.raycastTarget = false;
            }
            _laiziTag.SetActive(true);
        }

        public void SetSelected(bool selected, bool notify = true)
        {
            if (Selected == selected) return;
            Selected = selected;
            _targetY = _baseY + (Selected ? 28f : 0f);
            if (_rect != null)
            {
                _animatingLift = true;
            }
            if (_glowImg != null)
            {
                _glowImg.enabled = Selected && _glowImg.sprite != null;
            }
            if (notify)
            {
                _onSelectionChanged?.Invoke(this);
            }
        }

        private void Update()
        {
            if (!_animatingLift || _rect == null) return;
            var p = _rect.anchoredPosition;
            float diff = _targetY - p.y;
            if (Mathf.Abs(diff) <= 0.4f)
            {
                p.y = _targetY;
                _rect.anchoredPosition = p;
                _animatingLift = false;
                return;
            }
            p.y = Mathf.Lerp(p.y, _targetY, Mathf.Clamp01(Time.unscaledDeltaTime * 20f));
            _rect.anchoredPosition = p;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _swipeActive = true;
            _swipeTargetSelected = !Selected;
            _swipeTouchedCount = 1;
            SetSelected(_swipeTargetSelected, notify: true);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_swipeActive && (Input.GetMouseButton(0) || Input.touchCount > 0))
            {
                if (Selected != _swipeTargetSelected) _swipeTouchedCount++;
                SetSelected(_swipeTargetSelected, notify: true);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            bool wasSelectingSwipe = _swipeActive && _swipeTargetSelected && _swipeTouchedCount >= 5;
            int touched = _swipeTouchedCount;
            _swipeActive = false;
            _swipeTouchedCount = 0;
            if (wasSelectingSwipe)
            {
                SwipeGestureFinished?.Invoke(touched);
            }
        }
    }
}
