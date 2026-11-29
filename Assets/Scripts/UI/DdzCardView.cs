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

        public uint CardId { get; private set; }
        public bool Selected { get; private set; }

        private RectTransform _rect;
        private Image _faceImg;
        private Image _glowImg;
        private float _baseY;
        private Action<DdzCardView> _onSelectionChanged;

        public static void ResetSwipeState() => _swipeActive = false;

        public void Setup(uint cardId, Sprite faceSprite, Sprite selectionGlowSprite, Vector2 size, Vector2 baseAnchoredPos, Action<DdzCardView> onSelectionChanged)
        {
            CardId = cardId;
            _baseY = baseAnchoredPos.y;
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
        }

        public void SetSelected(bool selected, bool notify = true)
        {
            if (Selected == selected) return;
            Selected = selected;
            if (_rect != null)
            {
                var p = _rect.anchoredPosition;
                p.y = _baseY + (Selected ? 28f : 0f);
                _rect.anchoredPosition = p;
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

        public void OnPointerDown(PointerEventData eventData)
        {
            _swipeActive = true;
            _swipeTargetSelected = !Selected;
            SetSelected(_swipeTargetSelected, notify: true);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_swipeActive && Input.GetMouseButton(0))
            {
                SetSelected(_swipeTargetSelected, notify: true);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _swipeActive = false;
        }
    }
}
