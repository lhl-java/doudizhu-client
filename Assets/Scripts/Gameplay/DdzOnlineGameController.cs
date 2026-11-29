using System;
using System.Collections.Generic;
using Doudizhu.Art;
using Doudizhu.Net;
using Doudizhu.Proto;
using Doudizhu.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Doudizhu.Gameplay
{
    /// <summary>
    /// End-to-end 5-platform multiplayer Doudizhu client controller (《道友请出牌》).
    /// Builds the full Daoist Q-style UI dynamically over a 1920x1080 safe-area Canvas,
    /// binds real exported sprites/atlases/animations/FX from DdzArtLoader, and connects
    /// to the independent Go multiplayer server (HTTP match/friend + TCP/WebSocket table).
    /// </summary>
    public sealed class DdzOnlineGameController : MonoBehaviour
    {
        private static readonly (string Id, string Label)[] Actors =
        {
            ("daotong", "玉绿道童"),
            ("taohua", "桃花女修"),
            ("hulu", "葫芦长者")
        };

        private static readonly (string Id, string Label)[] Costumes =
        {
            ("daotong_base", "青云衣"),
            ("daotong_spring", "桃花春衣"),
            ("daotong_ink", "暮色墨衣"),
            ("daotong_moon", "桂月金衣"),
            ("daotong_snow", "雪色白衣"),
            ("daotong_festival", "庆典红衣")
        };

        private static readonly (int Id, string Expr, string Text)[] QuickChats =
        {
            (1, "smile", "三位道友，一桌好牌！"),
            (2, "thinking", "快些出牌吧~"),
            (3, "laugh", "炸得漂亮！"),
            (4, "smug", "这局贫道赢定了！")
        };

        private DdzArtLoader _art;
        private DdzTableSession _session;
        private Font _font;

        // Player local identity & preferences
        private ulong _playerId;
        private string _nickname;
        private string _characterId = "daotong";
        private string _costumeId = "daotong_base";
        private bool _nightScene;
        private bool _peachTable;

        // Table state mirror
        private readonly List<uint> _myHand = new List<uint>();
        private readonly HashSet<uint> _selectedCards = new HashSet<uint>();
        private readonly List<DdzCardView> _handViews = new List<DdzCardView>();
        private readonly List<uint> _playedHistory = new List<uint>();
        private List<List<uint>> _currentHints = new List<List<uint>>();
        private int _hintCursor;
        private int _mySeat = -1;
        private int _landlordSeat = -1;
        private int _currentTurnSeat = -1;
        private int _lastPlaySeat = -1;
        private int _highestBid;
        private TablePhase _phase = TablePhase.PhaseWaiting;
        private CardEvaluation _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
        private bool _myTrusteeship;
        private bool _myReady = true;
        private long _turnDeadlineMs;

        // Root UI layers
        private RectTransform _safeRoot;
        private GameObject _loadingLayer;
        private Text _loadingLabel;
        private Image _loadingBarFill;

        private GameObject _lobbyLayer;
        private Image _lobbyBg;
        private Image _lobbyLogo;
        private DdzActorRig _lobbyHeroRig;
        private InputField _serverUrlInput;
        private InputField _nicknameInput;
        private InputField _roomCodeInput;
        private Text _lobbyStatusText;
        private GameObject _wardrobeModal;
        private Text _wardrobeHintText;

        private GameObject _tableLayer;
        private Image _tableSceneBg;
        private Image _tableSurfaceImg;
        private DdzFxPlayer _fxPlayer;

        // Table HUD
        private readonly Image[] _bottomCardImgs = new Image[3];
        private Text _tableMetaText;
        private Text _counterStripText;
        private Text _trusteeshipBtnText;
        private Text _bannerToastText;
        private float _toastTimer;

        // 3 seat widgets: 0 = Me (bottom-left), 1 = Right (下家), 2 = Left (上家)
        private sealed class SeatWidget
        {
            public GameObject Root;
            public DdzActorRig Rig;
            public Text NameText;
            public Text BeansText;
            public Text StatusText;
            public Text CountText;
            public Image CardBackIcon;
            public RectTransform PlayedZone;
            public Text PlayedLabel;
        }
        private readonly SeatWidget[] _seatWidgets = new SeatWidget[3];

        // Hand & Context Action Bars
        private RectTransform _handContainer;
        private GameObject _waitingBar;
        private Text _waitingStatusText;
        private Text _readyBtnText;
        private GameObject _bidBar;
        private readonly Button[] _bidButtons = new Button[4];
        private GameObject _doubleBar;
        private GameObject _playBar;
        private Button _passBtn;
        private Button _hintBtn;
        private Button _playBtn;
        private Text _playHintLabel;

        // Settlement modal
        private GameObject _settleModal;
        private Text _settleTitleText;
        private Text _settleDetailText;

        private void Awake()
        {
            _art = GetComponent<DdzArtLoader>() ?? gameObject.AddComponent<DdzArtLoader>();
            _session = GetComponent<DdzTableSession>() ?? gameObject.AddComponent<DdzTableSession>();

            _font = ResolveCjkFont();
            _playerId = (ulong)UnityEngine.Random.Range(100001, 999999);
            _nickname = $"道友{_playerId % 10000}";

            BuildCanvasHierarchy();
            BindSessionEvents();
        }

        private void Start()
        {
            StartCoroutine(BootstrapRoutine());
        }

        private System.Collections.IEnumerator BootstrapRoutine()
        {
            ShowLayer(loading: true, lobby: false, table: false);
            yield return _art.PreloadAllCoreAsync((progress, msg) =>
            {
                if (_loadingBarFill != null) _loadingBarFill.fillAmount = Mathf.Clamp01(progress);
                if (_loadingLabel != null) _loadingLabel.text = msg;
            });
            ApplyLoadedArtToUI();
            ShowLayer(loading: false, lobby: true, table: false);
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _bannerToastText != null)
                {
                    _bannerToastText.gameObject.SetActive(false);
                }
            }
            if (_tableLayer != null && _tableLayer.activeSelf && _turnDeadlineMs > 0 &&
                (_phase == TablePhase.PhaseBidding || _phase == TablePhase.PhaseDoubling || _phase == TablePhase.PhasePlaying))
            {
                long remMs = _turnDeadlineMs - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                int sec = Mathf.Max(0, Mathf.CeilToInt(remMs / 1000f));
                if (_playHintLabel != null && _phase == TablePhase.PhasePlaying)
                {
                    bool myTurn = _currentTurnSeat == _mySeat;
                    _playHintLabel.text = myTurn ? $"轮到你出牌 · 剩余 {sec}s" : $"等待道友出牌 · {sec}s";
                }
            }
        }

        private static Font ResolveCjkFont()
        {
            Font bundled = Resources.Load<Font>("Ddz/Fonts/NotoSansCJK");
            if (bundled != null) return bundled;
#if !UNITY_WEBGL || UNITY_EDITOR
            try
            {
                Font osFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Heiti SC", "SimHei", "Arial" }, 24);
                if (osFont != null) return osFont;
            }
            catch { }
#endif
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void BindSessionEvents()
        {
            _session.EnteredTable += OnEnteredTable;
            _session.SnapshotUpdated += OnSnapshotUpdated;
            _session.CardsDealt += OnCardsDealt;
            _session.BidUpdated += OnBidUpdated;
            _session.DoubleUpdated += OnDoubleUpdated;
            _session.PlayResponded += OnPlayResponded;
            _session.CardsPlayed += OnCardsPlayed;
            _session.RoundSettled += OnRoundSettled;
            _session.ChatReceived += OnChatReceived;
            _session.SessionError += err =>
            {
                ShowToast(err);
                if (_lobbyStatusText != null) _lobbyStatusText.text = $"状态：{err}";
            };
            _session.Disconnected += () =>
            {
                ShowToast("连接已断开");
            };
        }

        #region Network Event Handlers

        private void OnEnteredTable(EnterTableResp resp)
        {
            if (!resp.Ok)
            {
                ShowToast($"入桌失败：{resp.ErrMsg}");
                return;
            }
            _mySeat = resp.SeatIndex;
            ShowLayer(loading: false, lobby: false, table: true);
            if (_settleModal != null) _settleModal.SetActive(false);
            if (resp.Snapshot != null)
            {
                ApplySnapshot(resp.Snapshot);
            }
            ShowToast($"已进入牌桌 #{resp.TableId}");
        }

        private void OnSnapshotUpdated(TableSnapshotNotify snap)
        {
            ApplySnapshot(snap);
        }

        private void OnCardsDealt(DealCardsNotify deal)
        {
            _mySeat = deal.MySeat;
            _phase = TablePhase.PhaseBidding;
            _landlordSeat = -1;
            _highestBid = 0;
            _lastPlaySeat = -1;
            _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
            _currentTurnSeat = deal.FirstBidSeat;
            _turnDeadlineMs = deal.TurnDeadlineUnixMs;
            _playedHistory.Clear();
            _myHand.Clear();
            _myHand.AddRange(deal.MyHand);
            DdzCardRules.SortCardsDesc(_myHand);
            _selectedCards.Clear();
            _currentHints.Clear();
            if (_settleModal != null) _settleModal.SetActive(false);

            for (int i = 0; i < 3; i++)
            {
                _seatWidgets[i].Rig.SetRole(false, false);
                _seatWidgets[i].Rig.PlayAction("idle");
                ClearPlayedZone(_seatWidgets[i]);
            }
            RefreshBottomCards(null);
            RebuildHandCards();
            RefreshActionBars();
            RefreshCardCounter();
            _fxPlayer?.PlayFx("deal-trail", new Vector2(0f, -60f), 320f);
            ShowToast($"第 {deal.RoundNo} 局发牌完成 · 请叫地主");
        }

        private void OnBidUpdated(BidNotify bid)
        {
            _highestBid = bid.HighestBid;
            _phase = bid.Phase;
            _currentTurnSeat = bid.NextTurnSeat;
            _turnDeadlineMs = bid.TurnDeadlineUnixMs;

            int rel = RelativeSlot(bid.SeatIndex);
            string bidText = bid.Score == 0 ? "不叫" : $"叫 {bid.Score} 分";
            _seatWidgets[rel].Rig.ShowChatAndExpression(bid.Score > 0 ? "smug" : "thinking", bidText, 2.2f);

            if (bid.LandlordConfirmed)
            {
                _landlordSeat = bid.LandlordSeat;
                RefreshBottomCards(bid.BottomCards);
                if (_landlordSeat == _mySeat)
                {
                    foreach (uint c in bid.BottomCards)
                    {
                        if (!_myHand.Contains(c)) _myHand.Add(c);
                    }
                    DdzCardRules.SortCardsDesc(_myHand);
                    RebuildHandCards();
                }
                for (int s = 0; s < 3; s++)
                {
                    int slot = RelativeSlot(s);
                    _seatWidgets[slot].Rig.SetRole(true, s == _landlordSeat);
                }
                ShowToast($"地主已定 · 倍数 ×{bid.Multiplier} · 请选择是否加倍");
            }
            UpdateTurnRings();
            RefreshActionBars();
            RefreshCardCounter();
        }

        private void OnDoubleUpdated(DoubleNotify dn)
        {
            _phase = dn.Phase;
            _currentTurnSeat = dn.NextTurnSeat;
            _turnDeadlineMs = dn.TurnDeadlineUnixMs;

            int rel = RelativeSlot(dn.SeatIndex);
            string lbl = dn.Choice == DoubleChoice.DoubleSuperX4 ? "超级加倍 ×4！"
                : dn.Choice == DoubleChoice.DoubleX2 ? "加倍 ×2！" : "不加倍";
            _seatWidgets[rel].Rig.ShowChatAndExpression(dn.Choice != DoubleChoice.DoubleNone ? "laugh" : "calm", lbl, 2.2f);

            if (dn.AllDone)
            {
                _lastPlaySeat = -1;
                _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
                ShowToast($"牌局开始 · 地主先出牌（当前倍数 ×{dn.Multiplier}）");
            }
            UpdateTurnRings();
            RefreshActionBars();
        }

        private void OnPlayResponded(PlayCardsResp resp)
        {
            if (!resp.Ok)
            {
                ShowToast($"出牌无效：{resp.ErrMsg}");
            }
        }

        private void OnCardsPlayed(PlayCardsNotify pn)
        {
            _currentTurnSeat = pn.NextTurnSeat;
            _turnDeadlineMs = pn.TurnDeadlineUnixMs;
            int rel = RelativeSlot(pn.SeatIndex);

            if (pn.Pass)
            {
                ShowPlayedPass(_seatWidgets[rel]);
                _seatWidgets[rel].Rig.ShowChatAndExpression("calm", "不出", 1.5f);
                if (pn.IsNewTrick)
                {
                    _lastPlaySeat = -1;
                    _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
                    for (int i = 0; i < 3; i++) ClearPlayedZone(_seatWidgets[i]);
                }
            }
            else
            {
                _lastPlaySeat = pn.SeatIndex;
                var played = new List<uint>(pn.Cards);
                _lastPlayEval = DdzCardRules.Classify(played);
                _playedHistory.AddRange(played);

                if (pn.SeatIndex == _mySeat)
                {
                    foreach (uint c in played)
                    {
                        _myHand.Remove(c);
                        _selectedCards.Remove(c);
                    }
                    RebuildHandCards();
                }

                ShowPlayedCards(_seatWidgets[rel], played, pn.HandType);
                _seatWidgets[rel].CountText.text = $"{pn.RemainingCount} 张";
                _seatWidgets[rel].Rig.PlayAction("play");

                if (pn.HandType == HandType.HandRocket)
                {
                    _fxPlayer?.PlayFx("rocket-trail", Vector2.zero, 384f);
                    ShowToast($"王炸！！倍数翻倍 → ×{pn.Multiplier}");
                }
                else if (pn.HandType == HandType.HandBomb)
                {
                    _fxPlayer?.PlayFx("bomb-burst", Vector2.zero, 384f);
                    ShowToast($"炸弹！倍数翻倍 → ×{pn.Multiplier}");
                }
                else
                {
                    _fxPlayer?.PlayFx("play-glow", new Vector2(0f, 10f), 260f);
                }
            }

            _currentHints.Clear();
            _hintCursor = 0;
            UpdateTurnRings();
            RefreshActionBars();
            RefreshCardCounter();
        }

        private void OnRoundSettled(RoundSettleNotify settle)
        {
            _phase = TablePhase.PhaseSettled;
            _currentTurnSeat = -1;
            UpdateTurnRings();
            RefreshActionBars();

            bool iWon = false;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"第 {settle.RoundNo} 局 · 底分 {settle.BaseScore} · 终局倍数 ×{settle.FinalMultiplier}");
            if (settle.Spring) sb.AppendLine("【春天 ×2】");
            if (settle.AntiSpring) sb.AppendLine("【反春 ×2】");
            if (settle.BombCount > 0 || settle.RocketCount > 0)
                sb.AppendLine($"炸弹 {settle.BombCount} · 王炸 {settle.RocketCount}");
            sb.AppendLine();

            foreach (var r in settle.Results)
            {
                int rel = RelativeSlot(r.SeatIndex);
                _seatWidgets[rel].Rig.PlayAction(r.IsWinner ? "win" : "lose");
                _seatWidgets[rel].BeansText.text = $"豆 {r.FinalBeans}";
                if (r.SeatIndex == _mySeat) iWon = r.IsWinner;
                string role = r.IsLandlord ? "地主" : "农民";
                string sign = r.DeltaBeans >= 0 ? "+" : "";
                sb.AppendLine($"{r.Nickname} [{role}]  {sign}{r.DeltaBeans} 豆  (余 {r.FinalBeans})");
            }

            if (settle.Spring) _fxPlayer?.PlayFx("spring-petals", Vector2.zero, 384f);
            else if (settle.AntiSpring) _fxPlayer?.PlayFx("counter-spring-leaves", Vector2.zero, 384f);
            _fxPlayer?.PlayFx(iWon ? "win-gold" : "lose-cloud", new Vector2(0f, 60f), 360f);

            if (_settleTitleText != null)
                _settleTitleText.text = iWon ? "道友大胜！" : "惜败一局，再战！";
            if (_settleDetailText != null)
                _settleDetailText.text = sb.ToString();
            if (_settleModal != null)
                _settleModal.SetActive(true);
        }

        private void OnChatReceived(ChatNotify chat)
        {
            int rel = RelativeSlot(chat.SeatIndex);
            _seatWidgets[rel].Rig.ShowChatAndExpression(chat.Expression, chat.Text, 3.2f);
        }

        private void ApplySnapshot(TableSnapshotNotify snap)
        {
            _mySeat = snap.MySeat;
            _phase = snap.Phase;
            _landlordSeat = snap.LandlordSeat;
            _currentTurnSeat = snap.CurrentTurnSeat;
            _lastPlaySeat = snap.LastPlaySeat;
            _turnDeadlineMs = snap.TurnDeadlineUnixMs;
            _lastPlayEval = snap.LastPlayCards.Count > 0
                ? DdzCardRules.Classify(new List<uint>(snap.LastPlayCards))
                : new CardEvaluation(HandType.HandInvalid);

            _myHand.Clear();
            _myHand.AddRange(snap.MyHand);
            DdzCardRules.SortCardsDesc(_myHand);
            _selectedCards.IntersectWith(_myHand);

            _playedHistory.Clear();
            _playedHistory.AddRange(snap.PlayedCardsHistory);

            string roomTag = string.IsNullOrEmpty(snap.RoomCode) ? $"桌号 #{snap.TableId}" : $"好友房 {snap.RoomCode}";
            if (_tableMetaText != null)
                _tableMetaText.text = $"{roomTag}  |  底分 {snap.BaseScore}  |  倍数 ×{snap.Multiplier}";

            RefreshBottomCards(snap.BottomCards.Count == 3 ? snap.BottomCards : null);

            for (int i = 0; i < 3; i++)
            {
                _seatWidgets[i].Root.SetActive(false);
            }
            int highest = 0;
            foreach (var seat in snap.Seats)
            {
                if (seat.BidScore > highest) highest = seat.BidScore;
                int rel = RelativeSlot(seat.SeatIndex);
                var w = _seatWidgets[rel];
                w.Root.SetActive(true);
                w.Rig.SetActor(seat.CharacterId, seat.CostumeId);
                w.Rig.SetRole(_landlordSeat >= 0, seat.IsLandlord);
                w.NameText.text = seat.IsBot ? $"{seat.Nickname} (补位)" : seat.Nickname;
                w.BeansText.text = $"豆 {seat.Beans}";
                w.CountText.text = $"{seat.HandCount} 张";
                w.StatusText.text = !seat.Online ? "离线托管" : (seat.Trusteeship ? "托管中" : (seat.Ready && _phase == TablePhase.PhaseWaiting ? "已准备" : ""));

                if (seat.SeatIndex == _mySeat)
                {
                    _myTrusteeship = seat.Trusteeship;
                    _myReady = seat.Ready;
                    if (_trusteeshipBtnText != null) _trusteeshipBtnText.text = _myTrusteeship ? "取消托管" : "托管";
                    if (_readyBtnText != null) _readyBtnText.text = _myReady ? "取消准备" : "准备";
                }
            }
            _highestBid = highest;

            if (_waitingStatusText != null)
                _waitingStatusText.text = $"等待三位道友入座 ({snap.Seats.Count}/3) · 房号 {(string.IsNullOrEmpty(snap.RoomCode) ? snap.TableId.ToString() : snap.RoomCode)}";

            RebuildHandCards();
            UpdateTurnRings();
            RefreshActionBars();
            RefreshCardCounter();
        }

        #endregion

        #region UI Construction & Visual Binding

        private void BuildCanvasHierarchy()
        {
            var canvasGo = new GameObject("DdzCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(DdzSafeAreaFitter));
            safeGo.transform.SetParent(canvasGo.transform, false);
            _safeRoot = safeGo.GetComponent<RectTransform>();
            Stretch(_safeRoot);

            BuildLobbyLayer();
            BuildTableLayer();
            BuildLoadingLayer();
            BuildToastBanner();
        }

        private void BuildLoadingLayer()
        {
            _loadingLayer = CreatePanel(_safeRoot, "LoadingLayer", new Color(0.06f, 0.11f, 0.10f, 1f));
            var title = CreateText(_loadingLayer.transform, "Title", "道友请出牌 · 斗地主", 54, TextAnchor.MiddleCenter, new Color(0.96f, 0.89f, 0.68f, 1f));
            Place(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(800f, 90f), Vector2.zero);

            _loadingLabel = CreateText(_loadingLayer.transform, "Status", "正在初始化资源...", 26, TextAnchor.MiddleCenter, Color.white);
            Place(_loadingLabel.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(760f, 48f), Vector2.zero);

            var barBg = CreatePanel(_loadingLayer.transform, "BarBg", new Color(0.16f, 0.24f, 0.22f, 1f));
            Place(barBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0.40f), new Vector2(640f, 22f), Vector2.zero);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBg.transform, false);
            Stretch(fillGo.GetComponent<RectTransform>());
            _loadingBarFill = fillGo.GetComponent<Image>();
            _loadingBarFill.color = new Color(0.28f, 0.78f, 0.60f, 1f);
            _loadingBarFill.type = Image.Type.Filled;
            _loadingBarFill.fillMethod = Image.FillMethod.Horizontal;
            _loadingBarFill.fillAmount = 0.05f;
        }

        private void BuildLobbyLayer()
        {
            _lobbyLayer = CreatePanel(_safeRoot, "LobbyLayer", new Color(0.08f, 0.14f, 0.13f, 1f));
            _lobbyBg = _lobbyLayer.GetComponent<Image>();

            // Brand logo top-center
            var logoGo = new GameObject("BrandLogo", typeof(RectTransform), typeof(Image));
            logoGo.transform.SetParent(_lobbyLayer.transform, false);
            _lobbyLogo = logoGo.GetComponent<Image>();
            _lobbyLogo.preserveAspect = true;
            _lobbyLogo.raycastTarget = false;
            Place(_lobbyLogo.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(560f, 210f), Vector2.zero);

            // Hero showcase on left side
            var heroGo = new GameObject("LobbyHeroRig", typeof(RectTransform), typeof(DdzActorRig));
            heroGo.transform.SetParent(_lobbyLayer.transform, false);
            Place(heroGo.GetComponent<RectTransform>(), new Vector2(0.22f, 0.44f), new Vector2(400f, 440f), Vector2.zero);
            _lobbyHeroRig = heroGo.GetComponent<DdzActorRig>();
            _lobbyHeroRig.Build(_art, _font, 380f);

            var wardrobeBtn = CreateButton(_lobbyLayer.transform, "WardrobeBtn", "角色装扮 (3角色/6服装)", 24, () =>
            {
                if (_wardrobeModal != null) _wardrobeModal.SetActive(true);
            }, primary: false);
            Place(wardrobeBtn.GetComponent<RectTransform>(), new Vector2(0.22f, 0.14f), new Vector2(310f, 64f), Vector2.zero);

            // Right side multiplayer match & friend room card
            var rightCard = CreatePanel(_lobbyLayer.transform, "LobbyRightPanel", new Color(0.07f, 0.13f, 0.12f, 0.86f));
            Place(rightCard.GetComponent<RectTransform>(), new Vector2(0.68f, 0.46f), new Vector2(780f, 620f), Vector2.zero);

            var connTitle = CreateText(rightCard.transform, "ConnTitle", "全 5 端多人联机大厅（PC / Android / iOS / WebGL / 微信小游戏）", 24, TextAnchor.MiddleLeft, new Color(0.96f, 0.90f, 0.72f, 1f));
            Place(connTitle.rectTransform, new Vector2(0.5f, 0.93f), new Vector2(720f, 40f), Vector2.zero);

            _nicknameInput = CreateInput(rightCard.transform, "NickInput", _nickname, "输入道友昵称");
            Place(_nicknameInput.GetComponent<RectTransform>(), new Vector2(0.27f, 0.83f), new Vector2(320f, 50f), Vector2.zero);

            _serverUrlInput = CreateInput(rightCard.transform, "ServerInput", _session.httpBaseUrl, "服务端地址 http://127.0.0.1:18082");
            Place(_serverUrlInput.GetComponent<RectTransform>(), new Vector2(0.72f, 0.83f), new Vector2(360f, 50f), Vector2.zero);

            // 3 Classic/Ranked Tiers
            var t1 = CreateButton(rightCard.transform, "Tier1", "青云新手场\n底分 100 · 3人联机", 23, () => StartClassicMatch(1), primary: true);
            Place(t1.GetComponent<RectTransform>(), new Vector2(0.19f, 0.62f), new Vector2(225f, 120f), Vector2.zero);

            var t2 = CreateButton(rightCard.transform, "Tier2", "玉清进阶场\n底分 500 · 3人联机", 23, () => StartClassicMatch(2), primary: true);
            Place(t2.GetComponent<RectTransform>(), new Vector2(0.50f, 0.62f), new Vector2(225f, 120f), Vector2.zero);

            var t3 = CreateButton(rightCard.transform, "Tier3", "紫霄排位场\n底分 2000 · 排位", 23, () => StartClassicMatch(3), primary: true);
            Place(t3.GetComponent<RectTransform>(), new Vector2(0.81f, 0.62f), new Vector2(225f, 120f), Vector2.zero);

            // Friend Room row
            var createFriend = CreateButton(rightCard.transform, "CreateFriend", "创建好友房", 23, StartCreateFriendRoom, primary: false);
            Place(createFriend.GetComponent<RectTransform>(), new Vector2(0.20f, 0.38f), new Vector2(210f, 64f), Vector2.zero);

            _roomCodeInput = CreateInput(rightCard.transform, "RoomCodeInput", "", "输入6位房号");
            Place(_roomCodeInput.GetComponent<RectTransform>(), new Vector2(0.51f, 0.38f), new Vector2(220f, 56f), Vector2.zero);

            var joinFriend = CreateButton(rightCard.transform, "JoinFriend", "加入好友房", 23, StartJoinFriendRoom, primary: false);
            Place(joinFriend.GetComponent<RectTransform>(), new Vector2(0.81f, 0.38f), new Vector2(210f, 64f), Vector2.zero);

            // Theme toggles
            var sceneToggle = CreateButton(rightCard.transform, "SceneToggle", "切换日间 / 月夜庭院", 21, () =>
            {
                _nightScene = !_nightScene;
                RefreshTableBackdrop();
                ShowToast(_nightScene ? "已切换：月夜庭院" : "已切换：日间庭院");
            }, primary: false);
            Place(sceneToggle.GetComponent<RectTransform>(), new Vector2(0.30f, 0.21f), new Vector2(300f, 54f), Vector2.zero);

            var tableToggle = CreateButton(rightCard.transform, "TableToggle", "切换玉绿 / 桃花牌桌", 21, () =>
            {
                _peachTable = !_peachTable;
                RefreshTableBackdrop();
                ShowToast(_peachTable ? "已切换：桃花牌桌" : "已切换：玉绿牌桌");
            }, primary: false);
            Place(tableToggle.GetComponent<RectTransform>(), new Vector2(0.71f, 0.21f), new Vector2(300f, 54f), Vector2.zero);

            _lobbyStatusText = CreateText(rightCard.transform, "LobbyStatus", "三位道友，一桌好牌。点击场次进入实时多人联机。", 20, TextAnchor.MiddleCenter, new Color(0.82f, 0.94f, 0.88f, 1f));
            Place(_lobbyStatusText.rectTransform, new Vector2(0.5f, 0.08f), new Vector2(720f, 44f), Vector2.zero);

            BuildWardrobeModal();
        }

        private void BuildWardrobeModal()
        {
            _wardrobeModal = CreatePanel(_lobbyLayer.transform, "WardrobeModal", new Color(0.03f, 0.07f, 0.07f, 0.92f));
            Place(_wardrobeModal.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(920f, 560f), Vector2.zero);

            var title = CreateText(_wardrobeModal.transform, "Title", "角色与道家装扮（3 位原创角色 · 6 套道童衣裳）", 28, TextAnchor.MiddleCenter, new Color(0.98f, 0.92f, 0.72f, 1f));
            Place(title.rectTransform, new Vector2(0.5f, 0.90f), new Vector2(840f, 50f), Vector2.zero);

            for (int i = 0; i < Actors.Length; i++)
            {
                string aid = Actors[i].Id;
                string alabel = Actors[i].Label;
                var btn = CreateButton(_wardrobeModal.transform, $"Actor_{aid}", alabel, 22, () =>
                {
                    _characterId = aid;
                    _lobbyHeroRig.SetActor(_characterId, _costumeId);
                    _wardrobeHintText.text = $"当前角色：{alabel} · 装扮：{_costumeId}";
                }, primary: true);
                Place(btn.GetComponent<RectTransform>(), new Vector2(0.22f + i * 0.28f, 0.72f), new Vector2(220f, 64f), Vector2.zero);
            }

            for (int i = 0; i < Costumes.Length; i++)
            {
                string cid = Costumes[i].Id;
                string clabel = Costumes[i].Label;
                int row = i / 3;
                int col = i % 3;
                var btn = CreateButton(_wardrobeModal.transform, $"Costume_{cid}", clabel, 20, () =>
                {
                    _characterId = "daotong";
                    _costumeId = cid;
                    _lobbyHeroRig.SetActor(_characterId, _costumeId);
                    _wardrobeHintText.text = $"当前角色：玉绿道童 · 装扮：{clabel}";
                }, primary: false);
                Place(btn.GetComponent<RectTransform>(), new Vector2(0.22f + col * 0.28f, 0.50f - row * 0.16f), new Vector2(220f, 58f), Vector2.zero);
            }

            _wardrobeHintText = CreateText(_wardrobeModal.transform, "Hint", "当前角色：玉绿道童 · 装扮：青云衣", 21, TextAnchor.MiddleCenter, Color.white);
            Place(_wardrobeHintText.rectTransform, new Vector2(0.5f, 0.21f), new Vector2(780f, 40f), Vector2.zero);

            var closeBtn = CreateButton(_wardrobeModal.transform, "CloseWardrobe", "确认并返回大厅", 22, () => _wardrobeModal.SetActive(false), primary: true);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.09f), new Vector2(260f, 58f), Vector2.zero);
            _wardrobeModal.SetActive(false);
        }

        private void BuildTableLayer()
        {
            _tableLayer = CreatePanel(_safeRoot, "TableLayer", new Color(0.05f, 0.11f, 0.10f, 1f));
            _tableSceneBg = _tableLayer.GetComponent<Image>();

            var surfaceGo = new GameObject("TableSurface", typeof(RectTransform), typeof(Image));
            surfaceGo.transform.SetParent(_tableLayer.transform, false);
            _tableSurfaceImg = surfaceGo.GetComponent<Image>();
            _tableSurfaceImg.preserveAspect = true;
            _tableSurfaceImg.raycastTarget = false;
            Place(_tableSurfaceImg.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(1660f, 820f), Vector2.zero);

            // Top HUD bar
            var topBar = CreatePanel(_tableLayer.transform, "TopHud", new Color(0.05f, 0.10f, 0.10f, 0.80f));
            Place(topBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.95f), new Vector2(1840f, 92f), Vector2.zero);

            var backBtn = CreateButton(topBar.transform, "BackLobby", "返回大厅", 20, () =>
            {
                _session.SendLeaveTable();
                _session.Disconnect(notify: false);
                ShowLayer(loading: false, lobby: true, table: false);
            }, primary: false);
            Place(backBtn.GetComponent<RectTransform>(), new Vector2(0.06f, 0.5f), new Vector2(140f, 52f), Vector2.zero);

            // 3 Bottom cards display
            for (int i = 0; i < 3; i++)
            {
                var cGo = new GameObject($"BottomCard_{i}", typeof(RectTransform), typeof(Image));
                cGo.transform.SetParent(topBar.transform, false);
                _bottomCardImgs[i] = cGo.GetComponent<Image>();
                _bottomCardImgs[i].preserveAspect = true;
                Place(_bottomCardImgs[i].rectTransform, new Vector2(0.46f + i * 0.04f, 0.5f), new Vector2(56f, 78f), Vector2.zero);
            }

            _tableMetaText = CreateText(topBar.transform, "Meta", "桌号 #--  |  底分 100  |  倍数 ×1", 22, TextAnchor.MiddleLeft, new Color(0.97f, 0.90f, 0.72f, 1f));
            Place(_tableMetaText.rectTransform, new Vector2(0.24f, 0.5f), new Vector2(420f, 44f), Vector2.zero);

            var trustBtn = CreateButton(topBar.transform, "Trusteeship", "托管", 20, () => _session.SendTrusteeship(!_myTrusteeship), primary: false);
            _trusteeshipBtnText = trustBtn.GetComponentInChildren<Text>();
            Place(trustBtn.GetComponent<RectTransform>(), new Vector2(0.76f, 0.5f), new Vector2(130f, 52f), Vector2.zero);

            var themeBtn = CreateButton(topBar.transform, "ThemeSwap", "日夜/牌桌", 20, () =>
            {
                _nightScene = !_nightScene;
                _peachTable = !_peachTable;
                RefreshTableBackdrop();
            }, primary: false);
            Place(themeBtn.GetComponent<RectTransform>(), new Vector2(0.85f, 0.5f), new Vector2(140f, 52f), Vector2.zero);

            // Live Card Counter Strip (记牌器)
            var counterBg = CreatePanel(_tableLayer.transform, "CardCounterStrip", new Color(0.06f, 0.12f, 0.11f, 0.78f));
            Place(counterBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0.875f), new Vector2(1120f, 40f), Vector2.zero);
            _counterStripText = CreateText(counterBg.transform, "CounterText", "记牌器：大王1 小王1 2:4 A:4 K:4 Q:4 J:4 10:4 9:4 8:4 7:4 6:4 5:4 4:4 3:4", 18, TextAnchor.MiddleCenter, new Color(0.84f, 0.95f, 0.88f, 1f));
            Stretch(_counterStripText.rectTransform);

            // Build 3 Seat Widgets: 0=Me(bottom-left), 1=Right(下家), 2=Left(上家)
            _seatWidgets[0] = BuildSeatWidget("Seat_Me", new Vector2(0.11f, 0.30f), new Vector2(0.50f, 0.43f));
            _seatWidgets[1] = BuildSeatWidget("Seat_Right", new Vector2(0.89f, 0.64f), new Vector2(0.67f, 0.62f));
            _seatWidgets[2] = BuildSeatWidget("Seat_Left", new Vector2(0.11f, 0.64f), new Vector2(0.33f, 0.62f));

            // Hand card fan container
            var handGo = new GameObject("HandContainer", typeof(RectTransform));
            handGo.transform.SetParent(_tableLayer.transform, false);
            _handContainer = handGo.GetComponent<RectTransform>();
            Place(_handContainer, new Vector2(0.52f, 0.14f), new Vector2(1460f, 230f), Vector2.zero);

            BuildActionBars();
            BuildQuickChatBar();

            // Center FX overlay
            var fxGo = new GameObject("FxOverlay", typeof(RectTransform), typeof(DdzFxPlayer));
            fxGo.transform.SetParent(_tableLayer.transform, false);
            Stretch(fxGo.GetComponent<RectTransform>());
            _fxPlayer = fxGo.GetComponent<DdzFxPlayer>();
            _fxPlayer.Bind(_art);

            BuildSettleModal();
        }

        private SeatWidget BuildSeatWidget(string name, Vector2 anchorPos, Vector2 playedZonePos)
        {
            var w = new SeatWidget();
            w.Root = new GameObject(name, typeof(RectTransform));
            w.Root.transform.SetParent(_tableLayer.transform, false);
            Place(w.Root.GetComponent<RectTransform>(), anchorPos, new Vector2(230f, 290f), Vector2.zero);

            var rigGo = new GameObject("ActorRig", typeof(RectTransform), typeof(DdzActorRig));
            rigGo.transform.SetParent(w.Root.transform, false);
            Place(rigGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.64f), new Vector2(200f, 200f), Vector2.zero);
            w.Rig = rigGo.GetComponent<DdzActorRig>();
            w.Rig.Build(_art, _font, 195f);

            var plate = CreatePanel(w.Root.transform, "InfoPlate", new Color(0.05f, 0.11f, 0.10f, 0.85f));
            Place(plate.GetComponent<RectTransform>(), new Vector2(0.5f, 0.16f), new Vector2(220f, 92f), Vector2.zero);

            w.NameText = CreateText(plate.transform, "Name", "道友", 20, TextAnchor.MiddleCenter, Color.white);
            Place(w.NameText.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(205f, 28f), Vector2.zero);

            w.BeansText = CreateText(plate.transform, "Beans", "豆 10000", 18, TextAnchor.MiddleLeft, new Color(0.98f, 0.86f, 0.45f, 1f));
            Place(w.BeansText.rectTransform, new Vector2(0.36f, 0.44f), new Vector2(130f, 26f), Vector2.zero);

            w.CountText = CreateText(plate.transform, "Count", "17 张", 18, TextAnchor.MiddleRight, new Color(0.68f, 0.96f, 0.84f, 1f));
            Place(w.CountText.rectTransform, new Vector2(0.76f, 0.44f), new Vector2(90f, 26f), Vector2.zero);

            w.StatusText = CreateText(plate.transform, "Status", "", 16, TextAnchor.MiddleCenter, new Color(0.95f, 0.75f, 0.45f, 1f));
            Place(w.StatusText.rectTransform, new Vector2(0.5f, 0.14f), new Vector2(200f, 24f), Vector2.zero);

            var pz = new GameObject($"{name}_PlayedZone", typeof(RectTransform));
            pz.transform.SetParent(_tableLayer.transform, false);
            w.PlayedZone = pz.GetComponent<RectTransform>();
            Place(w.PlayedZone, playedZonePos, new Vector2(560f, 130f), Vector2.zero);

            w.PlayedLabel = CreateText(w.PlayedZone, "PlayedLabel", "", 26, TextAnchor.MiddleCenter, new Color(0.98f, 0.92f, 0.72f, 1f));
            Place(w.PlayedLabel.rectTransform, new Vector2(0.5f, 0.98f), new Vector2(260f, 34f), Vector2.zero);

            return w;
        }

        private void BuildActionBars()
        {
            // Waiting Bar
            _waitingBar = CreatePanel(_tableLayer.transform, "WaitingBar", new Color(0.05f, 0.11f, 0.10f, 0.82f));
            Place(_waitingBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.40f), new Vector2(680f, 140f), Vector2.zero);

            _waitingStatusText = CreateText(_waitingBar.transform, "WaitStatus", "等待三位道友入座 (1/3)", 24, TextAnchor.MiddleCenter, Color.white);
            Place(_waitingStatusText.rectTransform, new Vector2(0.5f, 0.74f), new Vector2(640f, 40f), Vector2.zero);

            var readyBtn = CreateButton(_waitingBar.transform, "ReadyBtn", "取消准备", 22, () => _session.SendReady(!_myReady), primary: false);
            _readyBtnText = readyBtn.GetComponentInChildren<Text>();
            Place(readyBtn.GetComponent<RectTransform>(), new Vector2(0.30f, 0.28f), new Vector2(210f, 56f), Vector2.zero);

            var fillBtn = CreateButton(_waitingBar.transform, "FillBotsBtn", "一键补位开桌", 22, () => _session.SendFillBots(), primary: true);
            Place(fillBtn.GetComponent<RectTransform>(), new Vector2(0.70f, 0.28f), new Vector2(230f, 56f), Vector2.zero);

            // Bid Bar
            _bidBar = new GameObject("BidBar", typeof(RectTransform));
            _bidBar.transform.SetParent(_tableLayer.transform, false);
            Place(_bidBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.31f), new Vector2(780f, 76f), Vector2.zero);
            string[] bidLabels = { "不叫", "1 分", "2 分", "3 分" };
            for (int s = 0; s < 4; s++)
            {
                int score = s;
                _bidButtons[s] = CreateButton(_bidBar.transform, $"Bid_{s}", bidLabels[s], 24, () => _session.SendBid(score), primary: s > 0);
                Place(_bidButtons[s].GetComponent<RectTransform>(), new Vector2(0.14f + s * 0.24f, 0.5f), new Vector2(165f, 64f), Vector2.zero);
            }

            // Double Bar
            _doubleBar = new GameObject("DoubleBar", typeof(RectTransform));
            _doubleBar.transform.SetParent(_tableLayer.transform, false);
            Place(_doubleBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.31f), new Vector2(720f, 76f), Vector2.zero);
            var d0 = CreateButton(_doubleBar.transform, "Double0", "不加倍", 23, () => _session.SendDouble(DoubleChoice.DoubleNone), primary: false);
            Place(d0.GetComponent<RectTransform>(), new Vector2(0.18f, 0.5f), new Vector2(190f, 64f), Vector2.zero);
            var d2 = CreateButton(_doubleBar.transform, "Double2", "加倍 ×2", 23, () => _session.SendDouble(DoubleChoice.DoubleX2), primary: true);
            Place(d2.GetComponent<RectTransform>(), new Vector2(0.50f, 0.5f), new Vector2(190f, 64f), Vector2.zero);
            var d4 = CreateButton(_doubleBar.transform, "Double4", "超级加倍 ×4", 23, () => _session.SendDouble(DoubleChoice.DoubleSuperX4), primary: true);
            Place(d4.GetComponent<RectTransform>(), new Vector2(0.82f, 0.5f), new Vector2(210f, 64f), Vector2.zero);

            // Play Bar
            _playBar = new GameObject("PlayBar", typeof(RectTransform));
            _playBar.transform.SetParent(_tableLayer.transform, false);
            Place(_playBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.32f), new Vector2(760f, 106f), Vector2.zero);

            _playHintLabel = CreateText(_playBar.transform, "PlayTurnLabel", "", 22, TextAnchor.MiddleCenter, new Color(0.98f, 0.92f, 0.72f, 1f));
            Place(_playHintLabel.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(460f, 34f), Vector2.zero);

            _passBtn = CreateButton(_playBar.transform, "PassBtn", "不出", 24, () =>
            {
                ClearSelection();
                _session.SendPass();
            }, primary: false);
            Place(_passBtn.GetComponent<RectTransform>(), new Vector2(0.20f, 0.32f), new Vector2(180f, 62f), Vector2.zero);

            _hintBtn = CreateButton(_playBar.transform, "HintBtn", "提示", 24, ApplyNextHint, primary: false);
            Place(_hintBtn.GetComponent<RectTransform>(), new Vector2(0.50f, 0.32f), new Vector2(180f, 62f), Vector2.zero);

            _playBtn = CreateButton(_playBar.transform, "PlayBtn", "出牌", 24, SubmitSelectedCards, primary: true);
            Place(_playBtn.GetComponent<RectTransform>(), new Vector2(0.80f, 0.32f), new Vector2(190f, 62f), Vector2.zero);
        }

        private void BuildQuickChatBar()
        {
            var chatRow = new GameObject("QuickChatBar", typeof(RectTransform));
            chatRow.transform.SetParent(_tableLayer.transform, false);
            Place(chatRow.GetComponent<RectTransform>(), new Vector2(0.88f, 0.24f), new Vector2(230f, 210f), Vector2.zero);

            for (int i = 0; i < QuickChats.Length; i++)
            {
                var q = QuickChats[i];
                var btn = CreateButton(chatRow.transform, $"Chat_{q.Id}", q.Text, 16, () => _session.SendChat(q.Id, q.Expr, q.Text), primary: false);
                Place(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.86f - i * 0.24f), new Vector2(218f, 44f), Vector2.zero);
            }
        }

        private void BuildSettleModal()
        {
            _settleModal = CreatePanel(_tableLayer.transform, "SettleModal", new Color(0.04f, 0.09f, 0.09f, 0.92f));
            Place(_settleModal.GetComponent<RectTransform>(), new Vector2(0.5f, 0.52f), new Vector2(780f, 480f), Vector2.zero);

            _settleTitleText = CreateText(_settleModal.transform, "SettleTitle", "对局结算", 40, TextAnchor.MiddleCenter, new Color(0.99f, 0.89f, 0.55f, 1f));
            Place(_settleTitleText.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(680f, 64f), Vector2.zero);

            _settleDetailText = CreateText(_settleModal.transform, "SettleDetail", "", 22, TextAnchor.UpperCenter, Color.white);
            Place(_settleDetailText.rectTransform, new Vector2(0.5f, 0.50f), new Vector2(700f, 250f), Vector2.zero);

            var againBtn = CreateButton(_settleModal.transform, "PlayAgain", "再来一局", 24, () =>
            {
                _settleModal.SetActive(false);
                _session.SendReady(true);
            }, primary: true);
            Place(againBtn.GetComponent<RectTransform>(), new Vector2(0.32f, 0.13f), new Vector2(220f, 60f), Vector2.zero);

            var exitBtn = CreateButton(_settleModal.transform, "ExitToLobby", "返回大厅", 24, () =>
            {
                _settleModal.SetActive(false);
                _session.SendLeaveTable();
                _session.Disconnect(notify: false);
                ShowLayer(loading: false, lobby: true, table: false);
            }, primary: false);
            Place(exitBtn.GetComponent<RectTransform>(), new Vector2(0.68f, 0.13f), new Vector2(220f, 60f), Vector2.zero);

            _settleModal.SetActive(false);
        }

        private void BuildToastBanner()
        {
            var go = CreatePanel(_safeRoot, "ToastBanner", new Color(0.05f, 0.11f, 0.10f, 0.90f));
            Place(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.78f), new Vector2(760f, 52f), Vector2.zero);
            _bannerToastText = CreateText(go.transform, "ToastText", "", 22, TextAnchor.MiddleCenter, new Color(0.99f, 0.92f, 0.70f, 1f));
            Stretch(_bannerToastText.rectTransform);
            go.SetActive(false);
        }

        private void ApplyLoadedArtToUI()
        {
            if (_art.RuntimeIndex?.scenes != null && _art.RuntimeIndex.scenes.TryGetValue("lobby", out string lobbyPath))
            {
                var sp = _art.GetCachedStandaloneSprite(lobbyPath);
                if (sp != null && _lobbyBg != null) { _lobbyBg.sprite = sp; _lobbyBg.color = Color.white; }
            }
            if (_art.RuntimeIndex?.brand != null && _art.RuntimeIndex.brand.TryGetValue("title", out string logoPath))
            {
                var sp = _art.GetCachedStandaloneSprite(logoPath);
                if (sp != null && _lobbyLogo != null) _lobbyLogo.sprite = sp;
            }
            _lobbyHeroRig?.SetActor(_characterId, _costumeId);
            RefreshTableBackdrop();
            RefreshBottomCards(null);

            // Skin all buttons with Daoist atlas controls if loaded
            Sprite pri = _art.GetAtlasSprite("ui.controls.primary-normal.png");
            Sprite sec = _art.GetAtlasSprite("ui.controls.secondary-normal.png");
            foreach (var btn in GetComponentsInChildren<Button>(includeInactive: true))
            {
                var img = btn.GetComponent<Image>();
                if (img == null) continue;
                bool isPrimary = btn.name.StartsWith("Tier") || btn.name.Contains("Play") || btn.name.Contains("Fill") || btn.name.Contains("Double2") || btn.name.Contains("Double4") || btn.name.Contains("CloseWardrobe") || btn.name.StartsWith("Actor_") || btn.name == "Bid_1" || btn.name == "Bid_2" || btn.name == "Bid_3";
                Sprite target = isPrimary ? pri : sec;
                if (target != null)
                {
                    img.sprite = target;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = false;
                    img.color = Color.white;
                }
            }
        }

        private void RefreshTableBackdrop()
        {
            if (_art?.RuntimeIndex == null) return;
            string sceneKey = _nightScene ? "night" : "day";
            if (_art.RuntimeIndex.scenes.TryGetValue(sceneKey, out string sPath))
            {
                var sp = _art.GetCachedStandaloneSprite(sPath);
                if (sp != null && _tableSceneBg != null) { _tableSceneBg.sprite = sp; _tableSceneBg.color = Color.white; }
            }
            string tableKey = _peachTable ? "peach" : "jade";
            if (_art.RuntimeIndex.tables.TryGetValue(tableKey, out string tPath))
            {
                var sp = _art.GetCachedStandaloneSprite(tPath);
                if (sp != null && _tableSurfaceImg != null) { _tableSurfaceImg.sprite = sp; _tableSurfaceImg.color = Color.white; }
            }
        }

        #endregion

        #region Gameplay Actions & Card Rendering

        private void SyncInputsToConfig()
        {
            if (_serverUrlInput != null && !string.IsNullOrWhiteSpace(_serverUrlInput.text))
                _session.httpBaseUrl = _serverUrlInput.text.Trim();
            if (_nicknameInput != null && !string.IsNullOrWhiteSpace(_nicknameInput.text))
                _nickname = _nicknameInput.text.Trim();
        }

        private void StartClassicMatch(uint tierId)
        {
            SyncInputsToConfig();
            if (_lobbyStatusText != null) _lobbyStatusText.text = "正在连接联机牌桌服...";
            _session.QuickMatchAndConnect(_playerId, _nickname, tierId, _characterId, _costumeId);
        }

        private void StartCreateFriendRoom()
        {
            SyncInputsToConfig();
            if (_lobbyStatusText != null) _lobbyStatusText.text = "正在创建 6 位房号好友房...";
            _session.CreateFriendRoomAndConnect(_playerId, _nickname, 100, _characterId, _costumeId);
        }

        private void StartJoinFriendRoom()
        {
            SyncInputsToConfig();
            string code = _roomCodeInput != null ? _roomCodeInput.text.Trim() : string.Empty;
            if (code.Length != 6)
            {
                ShowToast("请输入 6 位好友房号");
                return;
            }
            if (_lobbyStatusText != null) _lobbyStatusText.text = $"正在加入好友房 {code}...";
            _session.JoinFriendRoomAndConnect(_playerId, _nickname, code, _characterId, _costumeId);
        }

        private void RebuildHandCards()
        {
            DdzCardView.ResetSwipeState();
            for (int i = 0; i < _handViews.Count; i++)
            {
                if (_handViews[i] != null) Destroy(_handViews[i].gameObject);
            }
            _handViews.Clear();

            int n = _myHand.Count;
            if (n == 0 || _handContainer == null) return;

            float cardW = 132f;
            float cardH = 186f;
            float step = Mathf.Min(56f, n > 1 ? (1220f - cardW) / (n - 1) : 56f);
            float startX = -0.5f * step * (n - 1);
            Sprite glow = _art.GetAtlasSprite("ui.cards-source.selection.png");

            for (int i = 0; i < n; i++)
            {
                uint cid = _myHand[i];
                var go = new GameObject($"Card_{cid}", typeof(RectTransform), typeof(Image), typeof(DdzCardView));
                go.transform.SetParent(_handContainer, false);
                var cv = go.GetComponent<DdzCardView>();
                cv.Setup(cid, _art.GetCardSprite(cid), glow, new Vector2(cardW, cardH), new Vector2(startX + i * step, 10f), OnCardSelectionToggled);
                if (_selectedCards.Contains(cid))
                {
                    cv.SetSelected(true, notify: false);
                }
                _handViews.Add(cv);
            }
            ValidatePlayButton();
        }

        private void OnCardSelectionToggled(DdzCardView view)
        {
            if (view.Selected) _selectedCards.Add(view.CardId);
            else _selectedCards.Remove(view.CardId);
            ValidatePlayButton();
        }

        private void ClearSelection()
        {
            _selectedCards.Clear();
            for (int i = 0; i < _handViews.Count; i++)
            {
                _handViews[i].SetSelected(false, notify: false);
            }
            ValidatePlayButton();
        }

        private void ApplyNextHint()
        {
            CardEvaluation prev = (_lastPlaySeat == -1 || _lastPlaySeat == _mySeat)
                ? new CardEvaluation(HandType.HandInvalid)
                : _lastPlayEval;

            if (_currentHints.Count == 0)
            {
                _currentHints = DdzCardRules.FindHints(_myHand, prev);
                _hintCursor = 0;
            }
            if (_currentHints.Count == 0)
            {
                ShowToast("没有大过上家的牌，请点「不出」");
                return;
            }
            var pick = _currentHints[_hintCursor % _currentHints.Count];
            _hintCursor++;

            _selectedCards.Clear();
            foreach (uint c in pick) _selectedCards.Add(c);
            for (int i = 0; i < _handViews.Count; i++)
            {
                _handViews[i].SetSelected(_selectedCards.Contains(_handViews[i].CardId), notify: false);
            }
            ValidatePlayButton();
        }

        private void SubmitSelectedCards()
        {
            if (_selectedCards.Count == 0) return;
            var toPlay = new List<uint>(_selectedCards);
            DdzCardRules.SortCardsDesc(toPlay);
            _session.SendPlayCards(toPlay);
        }

        private void ValidatePlayButton()
        {
            if (_playBtn == null) return;
            if (_phase != TablePhase.PhasePlaying || _currentTurnSeat != _mySeat)
            {
                _playBtn.interactable = false;
                return;
            }
            bool freeLead = _lastPlaySeat == -1 || _lastPlaySeat == _mySeat;
            if (_passBtn != null) _passBtn.interactable = !freeLead;
            if (_selectedCards.Count == 0)
            {
                _playBtn.interactable = false;
                return;
            }
            var eval = DdzCardRules.Classify(new List<uint>(_selectedCards));
            CardEvaluation prev = freeLead ? new CardEvaluation(HandType.HandInvalid) : _lastPlayEval;
            _playBtn.interactable = DdzCardRules.CanBeat(prev, eval);
        }

        private void RefreshActionBars()
        {
            if (_waitingBar != null) _waitingBar.SetActive(_phase == TablePhase.PhaseWaiting);
            bool myBid = _phase == TablePhase.PhaseBidding && _currentTurnSeat == _mySeat;
            if (_bidBar != null)
            {
                _bidBar.SetActive(myBid);
                if (myBid)
                {
                    _bidButtons[0].interactable = true;
                    for (int s = 1; s <= 3; s++) _bidButtons[s].interactable = s > _highestBid;
                }
            }
            if (_doubleBar != null) _doubleBar.SetActive(_phase == TablePhase.PhaseDoubling);
            bool myPlay = _phase == TablePhase.PhasePlaying && _currentTurnSeat == _mySeat;
            if (_playBar != null)
            {
                _playBar.SetActive(_phase == TablePhase.PhasePlaying);
                if (_passBtn != null) _passBtn.gameObject.SetActive(myPlay);
                if (_hintBtn != null) _hintBtn.gameObject.SetActive(myPlay);
                if (_playBtn != null) _playBtn.gameObject.SetActive(myPlay);
            }
            ValidatePlayButton();
        }

        private void RefreshBottomCards(IList<uint> cards)
        {
            Sprite back = _art.GetAtlasSprite("ui.cards-source.back-jade.png");
            for (int i = 0; i < 3; i++)
            {
                if (_bottomCardImgs[i] == null) continue;
                _bottomCardImgs[i].sprite = (cards != null && i < cards.Count) ? _art.GetCardSprite(cards[i]) : back;
            }
        }

        private void RefreshCardCounter()
        {
            if (_counterStripText == null) return;
            int[] rem = DdzCardRules.ComputeRemainingCounter(_myHand, _playedHistory);
            var sb = new System.Text.StringBuilder("记牌器  ");
            for (int i = 0; i < 15; i++)
            {
                sb.Append(DdzCardRules.CounterRankLabels[i]).Append(':').Append(rem[i]).Append("  ");
            }
            _counterStripText.text = sb.ToString();
        }

        private void UpdateTurnRings()
        {
            for (int s = 0; s < 3; s++)
            {
                int rel = RelativeSlot(s);
                bool active = (_phase == TablePhase.PhaseBidding || _phase == TablePhase.PhasePlaying) && _currentTurnSeat == s;
                _seatWidgets[rel].Rig.SetTurnActive(active);
            }
        }

        private void ShowPlayedPass(SeatWidget w)
        {
            ClearPlayedZone(w);
            if (w.PlayedLabel != null) w.PlayedLabel.text = "不出";
        }

        private void ShowPlayedCards(SeatWidget w, List<uint> cards, HandType handType)
        {
            ClearPlayedZone(w);
            if (w.PlayedLabel != null) w.PlayedLabel.text = DdzCardRules.HandTypeDisplayName(handType);
            int n = cards.Count;
            float cw = 84f;
            float ch = 118f;
            float step = Mathf.Min(36f, n > 1 ? 360f / (n - 1) : 36f);
            float startX = -0.5f * step * (n - 1);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject($"Played_{cards[i]}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(w.PlayedZone, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.42f);
                rt.anchorMax = new Vector2(0.5f, 0.42f);
                rt.sizeDelta = new Vector2(cw, ch);
                rt.anchoredPosition = new Vector2(startX + i * step, 0f);
                var img = go.GetComponent<Image>();
                img.sprite = _art.GetCardSprite(cards[i]);
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        private static void ClearPlayedZone(SeatWidget w)
        {
            if (w.PlayedZone == null) return;
            for (int i = w.PlayedZone.childCount - 1; i >= 0; i--)
            {
                Transform child = w.PlayedZone.GetChild(i);
                if (child.name == "PlayedLabel") continue;
                Destroy(child.gameObject);
            }
            if (w.PlayedLabel != null) w.PlayedLabel.text = string.Empty;
        }

        private int RelativeSlot(int seatIndex)
        {
            if (_mySeat < 0) return Mathf.Clamp(seatIndex, 0, 2);
            return (seatIndex - _mySeat + 3) % 3;
        }

        private void ShowLayer(bool loading, bool lobby, bool table)
        {
            if (_loadingLayer != null) _loadingLayer.SetActive(loading);
            if (_lobbyLayer != null) _lobbyLayer.SetActive(lobby);
            if (_tableLayer != null) _tableLayer.SetActive(table);
        }

        private void ShowToast(string msg)
        {
            if (_bannerToastText == null) return;
            _bannerToastText.text = msg;
            _bannerToastText.transform.parent.gameObject.SetActive(true);
            _toastTimer = 2.8f;
        }

        #endregion

        #region UI Factory Helpers

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 normAnchor, Vector2 size, Vector2 offset)
        {
            rt.anchorMin = normAnchor;
            rt.anchorMax = normAnchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color bgColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            go.GetComponent<Image>().color = bgColor;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private Button CreateButton(Transform parent, string name, string label, int fontSize, Action onClick, bool primary)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = primary ? new Color(0.18f, 0.56f, 0.42f, 1f) : new Color(0.16f, 0.25f, 0.25f, 0.95f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txt = CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, new Color(0.99f, 0.96f, 0.88f, 1f));
            Stretch(txt.rectTransform);
            return btn;
        }

        private InputField CreateInput(Transform parent, string name, string initial, string placeholder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.10f, 0.17f, 0.17f, 0.95f);

            var ph = CreateText(go.transform, "Placeholder", placeholder, 20, TextAnchor.MiddleLeft, new Color(0.60f, 0.70f, 0.68f, 0.75f));
            ph.rectTransform.anchorMin = Vector2.zero;
            ph.rectTransform.anchorMax = Vector2.one;
            ph.rectTransform.offsetMin = new Vector2(12f, 4f);
            ph.rectTransform.offsetMax = new Vector2(-12f, -4f);

            var txt = CreateText(go.transform, "Text", initial, 20, TextAnchor.MiddleLeft, Color.white);
            txt.supportRichText = false;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(12f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-12f, -4f);

            var input = go.GetComponent<InputField>();
            input.targetGraphic = img;
            input.placeholder = ph;
            input.textComponent = txt;
            input.text = initial;
            return input;
        }

        #endregion
    }
}
