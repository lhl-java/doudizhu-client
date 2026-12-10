using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Doudizhu.UI
{
    /// <summary>
    /// Universal Keyboard + Gamepad + Console UI focus navigator (PC / Steam Deck / Switch / PS5 / Xbox).
    /// Eliminates pure-mouse assumptions so players can browse Lobby/Modals and play full Doudizhu rounds
    /// cleanly with keyboard arrows/keys or standard controller buttons.
    /// </summary>
    public sealed class DdzUniversalInputNavigator : MonoBehaviour
    {
        public Func<bool> IsCardPlayMode;
        public Func<Transform> GetActiveFocusScope;
        public Func<IList<DdzCardView>> GetHandCards;
        public Action<DdzCardView> OnToggleCardFocusSelect;
        public Action OnPrimaryPlay;
        public Action OnHintAction;
        public Action OnPassOrCancel;
        public Action OnToggleSort;
        public Action OnOpenHandShortcut;

        private RectTransform _focusFrame;
        private Image _focusImage;
        private bool _navVisible;
        private int _cardIndex;
        private int _buttonIndex;
        private float _axisCooldown;
        private readonly List<Button> _buttonScratch = new List<Button>(32);

        public void AttachFocusOverlay(Transform canvasRoot)
        {
            if (canvasRoot == null || _focusFrame != null) return;
            var go = new GameObject("UniversalFocusFrame", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvasRoot, false);
            _focusFrame = go.GetComponent<RectTransform>();
            _focusFrame.anchorMin = new Vector2(0.5f, 0.5f);
            _focusFrame.anchorMax = new Vector2(0.5f, 0.5f);
            _focusFrame.pivot = new Vector2(0.5f, 0.5f);
            _focusImage = go.GetComponent<Image>();
            _focusImage.color = new Color(1f, 0.88f, 0.35f, 0.32f);
            _focusImage.raycastTarget = false;
            _focusFrame.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_axisCooldown > 0f) _axisCooldown -= Time.unscaledDeltaTime;

            // Hide focus highlight cleanly when user switches back to mouse/touch
            if (Input.GetMouseButtonDown(0) || Input.touchCount > 0)
            {
                SetFocusVisible(false);
                return;
            }

            // Do not hijack typing inside an InputField
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null)
            {
                return;
            }

            int moveX = ReadHorizontalStep();
            int moveY = ReadVerticalStep();
            bool confirm = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0);
            bool submit = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.JoystickButton3);
            bool cancel = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);
            bool hint = Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.JoystickButton2);
            bool sort = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.JoystickButton4);
            bool openHand = Input.GetKeyDown(KeyCode.O) || Input.GetKeyDown(KeyCode.JoystickButton5);

            bool cardMode = IsCardPlayMode != null && IsCardPlayMode();
            if (cardMode)
            {
                HandleCardPlayNavigation(moveX, confirm, submit, cancel, hint, sort, openHand);
            }
            else
            {
                HandleButtonMenuNavigation(moveX != 0 ? moveX : moveY, confirm || submit, cancel);
            }
        }

        private void HandleCardPlayNavigation(int moveX, bool toggleCard, bool playCards, bool passAction, bool hintAction, bool sortAction, bool openHandAction)
        {
            IList<DdzCardView> cards = GetHandCards?.Invoke();
            if (cards != null && cards.Count > 0)
            {
                if (moveX != 0)
                {
                    _cardIndex = ((_cardIndex + moveX) % cards.Count + cards.Count) % cards.Count;
                    SnapFocusTo(cards[_cardIndex].GetComponent<RectTransform>(), 8f);
                }
                else if (_navVisible)
                {
                    _cardIndex = Mathf.Clamp(_cardIndex, 0, cards.Count - 1);
                    SnapFocusTo(cards[_cardIndex].GetComponent<RectTransform>(), 8f);
                }

                if (toggleCard)
                {
                    _cardIndex = Mathf.Clamp(_cardIndex, 0, cards.Count - 1);
                    SnapFocusTo(cards[_cardIndex].GetComponent<RectTransform>(), 8f);
                    OnToggleCardFocusSelect?.Invoke(cards[_cardIndex]);
                }
            }

            if (playCards) OnPrimaryPlay?.Invoke();
            if (hintAction) OnHintAction?.Invoke();
            if (passAction) OnPassOrCancel?.Invoke();
            if (sortAction) OnToggleSort?.Invoke();
            if (openHandAction) OnOpenHandShortcut?.Invoke();
        }

        private void HandleButtonMenuNavigation(int step, bool activate, bool cancel)
        {
            if (cancel)
            {
                OnPassOrCancel?.Invoke();
                return;
            }
            if (step == 0 && !activate) return;

            CollectVisibleButtons();
            if (_buttonScratch.Count == 0)
            {
                SetFocusVisible(false);
                return;
            }

            if (step != 0)
            {
                _buttonIndex = ((_buttonIndex + step) % _buttonScratch.Count + _buttonScratch.Count) % _buttonScratch.Count;
                SnapFocusTo(_buttonScratch[_buttonIndex].GetComponent<RectTransform>(), 10f);
            }

            if (activate)
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                _buttonIndex = Mathf.Clamp(_buttonIndex, 0, _buttonScratch.Count - 1);
                var target = _buttonScratch[_buttonIndex];
                SnapFocusTo(target.GetComponent<RectTransform>(), 10f);
                target.onClick?.Invoke();
            }
        }

        private void CollectVisibleButtons()
        {
            _buttonScratch.Clear();
            Transform scope = GetActiveFocusScope?.Invoke();
            if (scope == null) scope = transform;
            var all = scope.GetComponentsInChildren<Button>(includeInactive: false);
            for (int i = 0; i < all.Length; i++)
            {
                var b = all[i];
                if (b != null && b.isActiveAndEnabled && b.interactable && b.gameObject.activeInHierarchy)
                    _buttonScratch.Add(b);
            }
        }

        private int ReadHorizontalStep()
        {
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return 1;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return -1;
            if (_axisCooldown <= 0f)
            {
                float h = Input.GetAxisRaw("Horizontal");
                if (h > 0.6f) { _axisCooldown = 0.20f; return 1; }
                if (h < -0.6f) { _axisCooldown = 0.20f; return -1; }
            }
            return 0;
        }

        private int ReadVerticalStep()
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Tab)) return 1;
            if (Input.GetKeyDown(KeyCode.UpArrow)) return -1;
            if (_axisCooldown <= 0f)
            {
                float v = Input.GetAxisRaw("Vertical");
                if (v < -0.6f) { _axisCooldown = 0.20f; return 1; }
                if (v > 0.6f) { _axisCooldown = 0.20f; return -1; }
            }
            return 0;
        }

        private void SnapFocusTo(RectTransform target, float pad)
        {
            if (_focusFrame == null || target == null) return;
            SetFocusVisible(true);
            _focusFrame.SetAsLastSibling();
            // Compute world visual center so bottom-pivoted cards (0.5, 0) align properly with centered _focusFrame (0.5, 0.5).
            _focusFrame.position = target.TransformPoint(target.rect.center);
            _focusFrame.sizeDelta = target.rect.size + new Vector2(pad, pad);
        }

        private void SetFocusVisible(bool visible)
        {
            _navVisible = visible;
            if (_focusFrame != null && _focusFrame.gameObject.activeSelf != visible)
                _focusFrame.gameObject.SetActive(visible);
        }
    }
}
