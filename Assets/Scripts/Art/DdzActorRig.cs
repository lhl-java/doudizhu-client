using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Doudizhu.Art
{
    /// <summary>
    /// Renders one of the 3 Daoist chibi characters (daotong / taohua / hulu + 6 costumes)
    /// with foot-anchored 2D keyframe animation (idle/think/play/win/lose), landlord/farmer
    /// role badge, live expression overlay, and speech bubble.
    /// </summary>
    public sealed class DdzActorRig : MonoBehaviour
    {
        private DdzArtLoader _art;
        private Image _bodyImage;
        private RectTransform _bodyRect;
        private Image _roleBadge;
        private Image _turnRing;
        private Image _expressionImage;
        private GameObject _chatBubble;
        private Text _chatText;

        private string _actorId = "daotong";
        private string _costumeId = "daotong_base";
        private string _currentPose = "master";
        private string _actionName = "idle";
        private ActorClipData _clip;
        private float _clipTimeMs;
        private float _chatTimer;
        private float _exprTimer;
        private float _punchIntensity;
        private Vector2 _baseBodyPos;

        public void Build(DdzArtLoader art, Font uiFont, float visualSize = 210f)
        {
            _art = art;

            var ringGo = new GameObject("TurnRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(transform, false);
            var ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.5f, 0.5f);
            ringRt.anchorMax = new Vector2(0.5f, 0.5f);
            ringRt.sizeDelta = new Vector2(visualSize * 1.1f, visualSize * 1.1f);
            _turnRing = ringGo.GetComponent<Image>();
            _turnRing.preserveAspect = true;
            _turnRing.raycastTarget = false;
            _turnRing.enabled = false;

            var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(Image));
            bodyGo.transform.SetParent(transform, false);
            _bodyRect = bodyGo.GetComponent<RectTransform>();
            _bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
            _bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
            // Foot anchor [512, 920] on 1024x1024 canvas -> Unity pivot (0.5, 0.10156)
            _bodyRect.pivot = new Vector2(0.5f, 1f - 920f / 1024f);
            _bodyRect.sizeDelta = new Vector2(visualSize, visualSize);
            _baseBodyPos = new Vector2(0f, -visualSize * 0.40f);
            _bodyRect.anchoredPosition = _baseBodyPos;
            _bodyImage = bodyGo.GetComponent<Image>();
            _bodyImage.preserveAspect = true;
            _bodyImage.raycastTarget = false;

            var badgeGo = new GameObject("RoleBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(transform, false);
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(1f, 1f);
            badgeRt.sizeDelta = new Vector2(64f, 64f);
            badgeRt.anchoredPosition = new Vector2(8f, 8f);
            _roleBadge = badgeGo.GetComponent<Image>();
            _roleBadge.preserveAspect = true;
            _roleBadge.raycastTarget = false;
            _roleBadge.enabled = false;

            var exprGo = new GameObject("Expression", typeof(RectTransform), typeof(Image));
            exprGo.transform.SetParent(transform, false);
            var exprRt = exprGo.GetComponent<RectTransform>();
            exprRt.anchorMin = new Vector2(0f, 1f);
            exprRt.anchorMax = new Vector2(0f, 1f);
            exprRt.pivot = new Vector2(0f, 1f);
            exprRt.sizeDelta = new Vector2(74f, 74f);
            exprRt.anchoredPosition = new Vector2(-12f, 12f);
            _expressionImage = exprGo.GetComponent<Image>();
            _expressionImage.preserveAspect = true;
            _expressionImage.raycastTarget = false;
            _expressionImage.enabled = false;

            _chatBubble = new GameObject("ChatBubble", typeof(RectTransform), typeof(Image));
            _chatBubble.transform.SetParent(transform, false);
            var bRt = _chatBubble.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 1f);
            bRt.anchorMax = new Vector2(0.5f, 1f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.sizeDelta = new Vector2(210f, 44f);
            bRt.anchoredPosition = new Vector2(0f, 10f);
            var bImg = _chatBubble.GetComponent<Image>();
            bImg.color = new Color(0.11f, 0.17f, 0.16f, 0.92f);
            bImg.raycastTarget = false;

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(_chatBubble.transform, false);
            var tRt = tGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(8f, 4f);
            tRt.offsetMax = new Vector2(-8f, -4f);
            _chatText = tGo.GetComponent<Text>();
            _chatText.font = uiFont;
            _chatText.fontSize = 18;
            _chatText.alignment = TextAnchor.MiddleCenter;
            _chatText.color = new Color(0.98f, 0.94f, 0.80f, 1f);
            _chatText.raycastTarget = false;
            _chatBubble.SetActive(false);

            if (_art != null && _art.IsReady)
            {
                _turnRing.sprite = _art.GetAtlasSprite("turn-ring");
            }
        }

        public void SetActor(string actorId, string costumeId)
        {
            string nextActor = string.IsNullOrEmpty(actorId) ? "daotong" : actorId;
            string nextCostume = string.IsNullOrEmpty(costumeId) ? "daotong_base" : costumeId;
            if (_actorId == nextActor && _costumeId == nextCostume && _bodyImage.sprite != null)
            {
                return;
            }
            _actorId = nextActor;
            _costumeId = nextCostume;
            ApplyPoseSprite(_currentPose);
            PlayAction("idle");
        }

        public void SetRole(bool revealed, bool isLandlord)
        {
            if (_roleBadge == null || _art == null) return;
            if (!revealed)
            {
                _roleBadge.enabled = false;
                return;
            }
            _roleBadge.sprite = _art.GetAtlasSprite(isLandlord ? "ui.cards-source.landlord.png" : "ui.cards-source.farmer.png");
            _roleBadge.enabled = _roleBadge.sprite != null;
        }

        public void SetTurnActive(bool active)
        {
            if (_turnRing == null) return;
            if (_turnRing.sprite == null && _art != null)
            {
                _turnRing.sprite = _art.GetAtlasSprite("turn-ring");
            }
            _turnRing.enabled = active && _turnRing.sprite != null;
        }

        public void PlayAction(string action)
        {
            if (_art == null) return;
            _actionName = string.IsNullOrEmpty(action) ? "idle" : action;
            _clip = _art.GetActorClip(_actorId, _actionName) ?? _art.GetActorClip(_actorId, "idle");
            _clipTimeMs = 0f;
            if (_actionName == "win")
            {
                ApplyPoseSprite("win");
                TriggerReactionPunch(0.14f);
            }
            else if (_actionName == "lose")
            {
                ApplyPoseSprite("lose");
            }
            else
            {
                ApplyPoseSprite("master");
                if (_actionName == "play") TriggerReactionPunch(0.10f);
            }
        }

        public void TriggerReactionPunch(float strength = 0.12f)
        {
            _punchIntensity = Mathf.Max(_punchIntensity, Mathf.Clamp(strength, 0f, 0.28f));
        }

        public void ShowChatAndExpression(string expression, string text, float durationSec = 3.2f)
        {
            if (!string.IsNullOrEmpty(expression) && _art != null && _expressionImage != null)
            {
                Sprite exprSp = _art.GetExpressionSprite(_actorId, expression);
                if (exprSp != null)
                {
                    _expressionImage.sprite = exprSp;
                    _expressionImage.enabled = true;
                    _exprTimer = durationSec;
                }
            }
            if (!string.IsNullOrEmpty(text) && _chatBubble != null && _chatText != null)
            {
                _chatText.text = text;
                _chatBubble.SetActive(true);
                _chatTimer = durationSec;
            }
        }

        private void ApplyPoseSprite(string pose)
        {
            if (_art == null || _bodyImage == null) return;
            _currentPose = string.IsNullOrEmpty(pose) ? "master" : pose;
            string relPath = _art.ResolveActorPosePath(_actorId, _costumeId, _currentPose);
            if (string.IsNullOrEmpty(relPath)) return;

            Sprite cached = _art.GetCachedStandaloneSprite(relPath);
            if (cached != null)
            {
                _bodyImage.sprite = cached;
                return;
            }
            string targetPose = _currentPose;
            if (isActiveAndEnabled)
            {
                StartCoroutine(LoadPoseCoroutine(relPath, targetPose));
            }
        }

        private IEnumerator LoadPoseCoroutine(string relPath, string expectedPose)
        {
            yield return _art.LoadStandaloneSpriteAsync(relPath, sp =>
            {
                if (sp != null && _bodyImage != null && _currentPose == expectedPose)
                {
                    _bodyImage.sprite = sp;
                }
            });
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_turnRing != null && _turnRing.enabled)
            {
                _turnRing.rectTransform.Rotate(0f, 0f, -45f * dt);
            }
            if (_chatTimer > 0f)
            {
                _chatTimer -= dt;
                if (_chatTimer <= 0f && _chatBubble != null) _chatBubble.SetActive(false);
            }
            if (_exprTimer > 0f)
            {
                _exprTimer -= dt;
                if (_exprTimer <= 0f && _expressionImage != null) _expressionImage.enabled = false;
            }

            if (_clip == null || _clip.keyframes == null || _clip.keyframes.Count == 0 || _bodyRect == null) return;
            _clipTimeMs += dt * 1000f;
            float dur = Mathf.Max(1f, _clip.durationMs);
            if (_clipTimeMs >= dur)
            {
                if (_clip.loop)
                {
                    _clipTimeMs %= dur;
                }
                else if (_actionName == "play")
                {
                    // Return cleanly to idle breathing once play gesture finishes instead of freezing.
                    PlayAction("idle");
                    return;
                }
                else
                {
                    _clipTimeMs = dur;
                }
            }

            var keys = _clip.keyframes;
            ActorKeyframe a = keys[0];
            ActorKeyframe b = keys[keys.Count - 1];
            for (int i = 0; i < keys.Count - 1; i++)
            {
                if (_clipTimeMs >= keys[i].atMs && _clipTimeMs <= keys[i + 1].atMs)
                {
                    a = keys[i];
                    b = keys[i + 1];
                    break;
                }
            }
            if (_actionName != "win" && _actionName != "lose" && !string.IsNullOrEmpty(a.pose) && a.pose != _currentPose)
            {
                ApplyPoseSprite(a.pose);
            }

            float span = Mathf.Max(0.001f, b.atMs - a.atMs);
            float t = Mathf.Clamp01((_clipTimeMs - a.atMs) / span);
            float s = t * t * (3f - 2f * t); // smoothstep matching JSON interpolation contract
            float scaleRatio = _bodyRect.sizeDelta.y / 1024f;
            float dx = Mathf.Lerp(a.x, b.x, s) * scaleRatio;
            float dy = -Mathf.Lerp(a.y, b.y, s) * scaleRatio;
            float sx = Mathf.Lerp(a.scaleX, b.scaleX, s);
            float sy = Mathf.Lerp(a.scaleY, b.scaleY, s);
            float rot = -Mathf.Lerp(a.rotationDeg, b.rotationDeg, s);

            if (_punchIntensity > 0.001f)
            {
                float squash = Mathf.Sin(_punchIntensity * Mathf.PI * 3f) * _punchIntensity;
                sx += squash * 0.55f;
                sy += _punchIntensity * 0.85f;
                _punchIntensity = Mathf.Max(0f, _punchIntensity - dt * 1.15f);
            }

            _bodyRect.anchoredPosition = _baseBodyPos + new Vector2(dx, dy);
            _bodyRect.localScale = new Vector3(sx, sy, 1f);
            _bodyRect.localRotation = Quaternion.Euler(0f, 0f, rot);
        }
    }
}
