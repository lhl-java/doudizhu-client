using System;
using System.Collections.Generic;
using System.Text;
using Doudizhu.Art;
using Doudizhu.Audio;
using Doudizhu.Net;
using Doudizhu.Platform;
using Doudizhu.Proto;
using Doudizhu.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Doudizhu.Gameplay
{
    /// <summary>
    /// Full-featured 5-platform multiplayer Doudizhu client controller (《道友请出牌》).
    /// Wires real Daoist Q-style art, procedural SFX, Lobby (classic/ranked/friend/puzzles/
    /// spectate/sign-in/tasks/shop-wardrobe/leaderboard/replays/settings), and 3-player
    /// authoritative table (bid/double/open-hand/play/hint/card-counter/trusteeship/chat/reconnect).
    /// </summary>
    public sealed class DdzOnlineGameController : MonoBehaviour
    {
        private static readonly (string Id, string Label)[] Actors =
        {
            ("daotong", "玉绿道童"),
            ("taohua", "桃花女修"),
            ("hulu", "葫芦长者")
        };

        private static readonly (int Id, string Expr, string Text)[] QuickChats =
        {
            (1, "smile", "恭喜发财，三位道友一桌好牌！"),
            (2, "thinking", "快些出牌吧~"),
            (3, "laugh", "招财进宝，炸得漂亮！"),
            (4, "smug", "福星高照，这局贫道赢定了！")
        };

        private static readonly (string Id, string Label, string IconId, string FallbackIcon, string FxId, string Text)[] TableEmotes =
        {
            ("ingot", "元宝", "icon-emote-ingot", "icon-cny-treasure-bowl", "reward-sparkle", "招财元宝贺喜！"),
            ("flower", "桃花", "spring-petals", "gift", "spring-petals", "桃花妙手点赞！"),
            ("gourd", "碰杯", "icon-relief-beans", "coin", "play-glow", "葫芦仙酒碰杯！"),
            ("thunder", "雷符", "bomb", "ui.cards-source.bomb.png", "bomb-burst", "道符天雷助兴！")
        };

        private static readonly (string Mode, string Label)[] FriendRoomModes =
        {
            ("friend", "经典"),
            ("no_shuffle", "不洗牌"),
            ("laizi", "单癞子"),
            ("tiandi_laizi", "天地癞子"),
            ("grab_landlord", "抢地主"),
            ("two_player", "二人让牌"),
            ("swap_three", "换三张"),
            ("team_2v2", "2v2组队"),
            ("four_player", "四人两副牌")
        };

        private DdzArtLoader _art;
        private DdzSoundEngine _sfx;
        private DdzTableSession _session;
        private IPlatformService _platform;
        private DdzUniversalInputNavigator _inputNav;
        private Font _font;

        // Player identity & preferences
        private ulong _playerId;
        private string _nickname;
        private string _characterId = "daotong";
        private string _costumeId = "daotong_base";
        private long _myBeans = 10000;
        private int _myGames;
        private int _myWins;
        private string _myRankTitle = "炼气境";
        private int _myRankPoints;
        private int _myWinStreak;
        private bool _comboSortMode;
        private bool _cnyTheme = true;
        private bool _nightScene;
        private bool _peachTable;
        private bool _permanentAdFree;
        private bool _journeyDeluxeUnlocked;
        private int _journeyXp;
        private string _equippedTheme = "theme_jade";
        private string _equippedCardBack = "cardback_jade";
        private string _equippedFxSkin = "";
        private string _equippedShareCard = "";
        private string _activeJourneyPassId = "evergreen_dao_journey_v1";
        private long _weeklyRolloverCap = 6000;
        private long _weeklyRolloverEarned;
        private readonly Dictionary<string, int> _celebrationBag = new Dictionary<string, int>();
        private int _shopTabIdx;
        private string _lastCelebrationId = "";
        private uint _weeklyFeaturedTierId = 4;
        private Button _claimCelebrationBtn;
        private Text _weeklyFeaturedTierLabel;
        private long _myTournamentTickets;
        private int _myMasterPoints;
        private string _roomSharedTableTheme = "";
        private string _roomSharedThemeOwner = "";
        private string _lastAnnouncedSharedOwner = "";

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
        private bool _isSpectator;
        private bool _myOpenHand;
        private string _activeRoomCode = "";
        private string _activePuzzleId = "";
        private string _activeTournamentId = "";
        private int _tournamentStage;
        private int _tournamentTotalStages;
        private string _tournamentStageName = "";
        private int _tournamentStageMult = 1;
        private bool _settleCanAdvance;
        private string _activeJJCupId = "";
        private string _jjCupStageLabel = "";
        private int _jjCupCutLine;
        private int _jjCupScore;
        private bool _settleJjCanContinue;
        private int _maxMultiplier;
        private bool _myPreOpenHand;
        private int _puzzleUndoCount;
        private int _puzzlePageIdx;
        private ReplayItemDto _activeReplayDto;
        private int _replayStepIdx;
        private RoomMode _activeMode = RoomMode.Classic;
        private int _requiredSeats = 3;
        private int _tianLaiziRank = -1;
        private int _diLaiziRank = -1;
        private int _letCards;
        private bool _grabMode;
        private int _grabCount;
        private int _grabCallerSeat = -1;
        private bool _mySwapSubmitted;
        private int _bottomBonusMult = 1;
        private string _bottomBonusLabel = "";
        private int _friendModeIdx;
        private TablePhase _phase = TablePhase.PhaseWaiting;
        private CardEvaluation _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
        private bool _myTrusteeship;
        private bool _myReady = true;
        private long _turnDeadlineMs;
        private int _lastTurnSec = -1;
        private int _lastTurnSeat = -2;
        private TablePhase _lastTurnPhase = TablePhase.PhaseWaiting;
        private bool _lastTurnSpectator;
        private float _shakeTrauma;
        private bool _reduceMotion;

        // Root UI layers
        private RectTransform _safeRoot;
        private GameObject _loadingLayer;
        private Text _loadingLabel;
        private Image _loadingBarFill;
        private Image _loadingRingImg;
        private DdzFxPlayer _lobbyFxPlayer;

        // Lobby UI
        private GameObject _lobbyLayer;
        private Image _lobbyBg;
        private Image _lobbyLogo;
        private DdzActorRig _lobbyHeroRig;
        private Image _lobbyRankBadgeImg;
        private Text _profileBarText;
        private Button _reliefBtn;
        private Image _reliefBtnIconImg;
        private Image _journeyBtnIconImg;
        private Button _voluntaryAdBtn;
        private Image _voluntaryAdIconImg;
        private Text _voluntaryAdBtnText;
        private readonly Dictionary<string, Image> _tierIcons = new Dictionary<string, Image>();
        private InputField _serverUrlInput;
        private InputField _nicknameInput;
        private InputField _roomCodeInput;
        private Text _friendModeBtnText;
        private Text _lobbyStatusText;
        private readonly Dictionary<string, Image> _dockIcons = new Dictionary<string, Image>();

        // Unified dynamic modal container for Lobby features (Tasks / Shop / Puzzles / Tables / Rank / Replays / Settings / Relief)
        private GameObject _featureModal;
        private Text _featureModalTitle;
        private Image _featureModalHeroIcon;
        private RectTransform _featureModalListRoot;
        private Text _featureModalFooter;

        // Table UI
        private GameObject _tableLayer;
        private RectTransform _tableLayerRect;
        private Image _tableSceneBg;
        private Image _tableSurfaceImg;
        private DdzFxPlayer _fxPlayer;
        private Image _splashBadgeImg;
        private Text _splashBadgeText;
        private float _splashTimer;

        private readonly Image[] _bottomCardImgs = new Image[8];
        private Text _tableMetaText;
        private Text _counterStripText;
        private Text _trusteeshipBtnText;
        private Text _sortBtnText;
        private Image _sortBtnIconImg;
        private GameObject _modeNoShuffleBadge;
        private Image _modeNoShuffleBadgeImg;
        private Text _modePillText;
        private GameObject _spectatorTopBadge;
        private Image _spectatorTopBadgeImg;
        private GameObject _potBadge;
        private Image _potBadgeBg;
        private Image _potIconImg;
        private Text _potText;
        private GameObject _spectatorBanner;
        private GameObject _reconnectBanner;
        private Image _reconnectIconImg;
        private Text _bannerToastText;
        private float _toastTimer;

        private sealed class SeatWidget
        {
            public GameObject Root;
            public DdzActorRig Rig;
            public Text NameText;
            public Text BeansText;
            public Text StatusText;
            public Text CountText;
            public Image CardBackIcon;
            public Image RankBadge;
            public Image OpenHandBadge;
            public RectTransform OpenHandZone;
            public RectTransform PlayedZone;
            public Text PlayedLabel;
        }
        private readonly SeatWidget[] _seatWidgets = new SeatWidget[4];

        // Hand & Context Action Bars
        private RectTransform _handContainer;
        private GameObject _waitingBar;
        private Text _waitingStatusText;
        private Text _readyBtnText;
        private Button _preOpenHandBtn;
        private Button _inviteFriendBtn;
        private Image _inviteFriendIconImg;
        private GameObject _swapThreeBar;
        private Text _swapThreePromptText;
        private Button _swapThreeConfirmBtn;
        private GameObject _bidBar;
        private readonly Button[] _bidButtons = new Button[4];
        private Button _openHandBtn;
        private Text _openHandBtnText;
        private GameObject _doubleBar;
        private GameObject _redoubleBar;
        private GameObject _playBar;
        private Button _passBtn;
        private Button _hintBtn;
        private Button _playBtn;
        private Button _puzzleUndoBtn;
        private Button _puzzleRestartBtn;
        private Text _playHintLabel;

        // Settlement modal
        private GameObject _settleModal;
        private Image _settleWinBannerImg;
        private Image _settleRankBadgeImg;
        private Text _settleTitleText;
        private Text _settleDetailText;
        private Text _settleAgainBtnText;
        private Text _settleExitBtnText;

        private void Awake()
        {
            _art = GetComponent<DdzArtLoader>() ?? gameObject.AddComponent<DdzArtLoader>();
            _sfx = GetComponent<DdzSoundEngine>() ?? gameObject.AddComponent<DdzSoundEngine>();
            _session = GetComponent<DdzTableSession>() ?? gameObject.AddComponent<DdzTableSession>();
            _platform = PlatformServiceFactory.Create();
            _session.preferWebSocketOnNative = _platform.PreferWebSocket;

            _font = ResolveCjkFont();
            TryParseLaunchIdentity(out ulong overridePid, out string overrideNick);
            _playerId = overridePid > 0 ? overridePid : LoadOrCreatePlayerId();
            _nickname = !string.IsNullOrWhiteSpace(overrideNick)
                ? overrideNick
                : (overridePid > 0 ? $"道友{_playerId % 10000}" : PlayerPrefs.GetString("ddz_nick", $"道友{_playerId % 10000}"));
            _characterId = PlayerPrefs.GetString("ddz_char", "daotong");
            _costumeId = PlayerPrefs.GetString("ddz_costume", "daotong_base");
            _reduceMotion = PlayerPrefs.GetInt("ddz_reduce_motion", 0) == 1;

            BuildCanvasHierarchy();
            BindUniversalInputNavigator();
            BindSessionEvents();
            DdzCardView.SwipeGestureFinished += OnSwipeGestureFinished;

            _platform.AuthenticateAsync(auth =>
            {
                if (auth != null && auth.Ok && !string.IsNullOrWhiteSpace(auth.DisplayName) && string.IsNullOrWhiteSpace(PlayerPrefs.GetString("ddz_nick", "")))
                {
                    _nickname = auth.DisplayName.Trim();
                    if (_nicknameInput != null) _nicknameInput.text = _nickname;
                }
            });
        }

        private void BindUniversalInputNavigator()
        {
            _inputNav = GetComponent<DdzUniversalInputNavigator>() ?? gameObject.AddComponent<DdzUniversalInputNavigator>();
            _inputNav.AttachFocusOverlay(_safeRoot);
            _inputNav.GetActiveFocusScope = () =>
            {
                if (_featureModal != null && _featureModal.activeSelf) return _featureModal.transform;
                if (_reconnectBanner != null && _reconnectBanner.activeSelf) return _reconnectBanner.transform;
                if (_settleModal != null && _settleModal.activeSelf) return _settleModal.transform;
                return null;
            };
            _inputNav.IsCardPlayMode = () =>
                _tableLayer != null && _tableLayer.activeSelf &&
                !_isSpectator &&
                (_settleModal == null || !_settleModal.activeSelf) &&
                (_reconnectBanner == null || !_reconnectBanner.activeSelf) &&
                (_phase == TablePhase.PhasePlaying || (_phase == TablePhase.PhaseSwapThree && !_mySwapSubmitted)) &&
                _myHand.Count > 0;
            _inputNav.GetHandCards = () => _handViews;
            _inputNav.OnToggleCardFocusSelect = card => card?.SetSelected(!card.Selected, notify: true);
            _inputNav.OnPrimaryPlay = () =>
            {
                if (_phase == TablePhase.PhaseSwapThree && _swapThreeConfirmBtn != null && _swapThreeConfirmBtn.interactable)
                    SubmitSwapThreeCards();
                else if (_playBtn != null && _playBtn.interactable)
                    SubmitSelectedCards();
            };
            _inputNav.OnHintAction = () => { if (_hintBtn != null && _hintBtn.gameObject.activeInHierarchy) { _sfx.Play(DdzSfx.CardSelect); ApplyNextHint(); } };
            _inputNav.OnPassOrCancel = () =>
            {
                if (_featureModal != null && _featureModal.activeSelf) { _featureModal.SetActive(false); return; }
                if (_passBtn != null && _passBtn.gameObject.activeInHierarchy && _passBtn.interactable) { ClearSelection(); _session.SendPass(); }
            };
            _inputNav.OnToggleSort = () =>
            {
                if (_tableLayer != null && _tableLayer.activeSelf && !_isSpectator)
                {
                    _sfx.Play(DdzSfx.CardSelect);
                    _comboSortMode = !_comboSortMode;
                    RefreshSortButtonVisual();
                    SortMyHand();
                    RebuildHandCards();
                }
            };
            _inputNav.OnOpenHandShortcut = () =>
            {
                if (_openHandBtn != null && _openHandBtn.gameObject.activeInHierarchy)
                {
                    _sfx.Play(DdzSfx.Click);
                    _session.SendOpenHand();
                }
            };
        }

        private static void TryParseLaunchIdentity(out ulong pid, out string nick)
        {
            pid = 0;
            nick = null;
            try
            {
                string url = Application.absoluteURL;
                int qIdx = string.IsNullOrEmpty(url) ? -1 : url.IndexOf('?');
                if (qIdx >= 0 && qIdx + 1 < url.Length)
                {
                    foreach (string part in url.Substring(qIdx + 1).Split('&'))
                    {
                        int eq = part.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = part.Substring(0, eq).Trim().ToLowerInvariant();
                        string v = Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' ')).Trim();
                        if (k == "pid" && ulong.TryParse(v, out ulong parsed) && parsed > 0) pid = parsed;
                        else if (k == "nick" && !string.IsNullOrWhiteSpace(v)) nick = v;
                    }
                }
            }
            catch { }

            try
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                {
                    if (args[i] == "-ddz-pid" && ulong.TryParse(args[i + 1], out ulong parsed) && parsed > 0) pid = parsed;
                    else if (args[i] == "-ddz-nick" && !string.IsNullOrWhiteSpace(args[i + 1])) nick = args[i + 1].Trim();
                }
            }
            catch { }
        }

        private static ulong LoadOrCreatePlayerId()
        {
            string saved = PlayerPrefs.GetString("ddz_pid", "");
            if (ulong.TryParse(saved, out ulong pid) && pid > 0) return pid;
            pid = (ulong)UnityEngine.Random.Range(100001, 999999);
            PlayerPrefs.SetString("ddz_pid", pid.ToString());
            PlayerPrefs.Save();
            return pid;
        }

        private void OnDestroy()
        {
            DdzCardView.SwipeGestureFinished -= OnSwipeGestureFinished;
        }

        private void Start()
        {
            StartCoroutine(BootstrapRoutine());
        }

        private System.Collections.IEnumerator BootstrapRoutine()
        {
            ShowLayer(loading: true, lobby: false, table: false);
            yield return DdzRuntimeConfig.LoadAsync(cfg =>
            {
                if (cfg == null) return;
                if (!string.IsNullOrWhiteSpace(cfg.HttpBaseUrl))
                {
                    _session.httpBaseUrl = cfg.HttpBaseUrl.Trim();
                    if (_serverUrlInput != null) _serverUrlInput.text = _session.httpBaseUrl;
                }
                if (!string.IsNullOrWhiteSpace(cfg.RemoteArtBaseUrl))
                {
                    _art.remoteBaseUrl = cfg.RemoteArtBaseUrl.Trim();
                }
                _session.preferWebSocketOnNative = cfg.PreferWebSocketOnNative;
            });
            yield return _art.PreloadAllCoreAsync((progress, msg) =>
            {
                if (_loadingBarFill != null) _loadingBarFill.fillAmount = Mathf.Clamp01(progress);
                if (_loadingLabel != null) _loadingLabel.text = msg;
            });
            ApplyLoadedArtToUI();
            ShowLayer(loading: false, lobby: true, table: false);
            string ch = _platform != null ? _platform.Channel.ToString().ToLowerInvariant() : "pc";
            yield return CreateHttp().AuthenticateSession(_playerId, _nickname, ch, null);
            RefreshLobbyProfile();
            StartCoroutine(_art.PreloadDeferredStandalonesAsync());
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_loadingLayer != null && _loadingLayer.activeSelf && _loadingRingImg != null && _loadingRingImg.enabled)
            {
                _loadingRingImg.rectTransform.Rotate(0f, 0f, -150f * dt);
            }
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f && _bannerToastText != null)
                    _bannerToastText.transform.parent.gameObject.SetActive(false);
            }
            if (_splashTimer > 0f)
            {
                _splashTimer -= dt;
                if (_splashBadgeImg != null)
                {
                    float s = _splashTimer > 1.1f ? Mathf.Lerp(1.25f, 1.0f, (1.4f - _splashTimer) / 0.3f) : 1f;
                    _splashBadgeImg.rectTransform.localScale = Vector3.one * s;
                    var col = _splashBadgeImg.color;
                    col.a = Mathf.Clamp01(_splashTimer * 2.2f);
                    _splashBadgeImg.color = col;
                    if (_splashBadgeText != null)
                    {
                        var tc = _splashBadgeText.color;
                        tc.a = col.a;
                        _splashBadgeText.color = tc;
                    }
                    if (_splashTimer <= 0f)
                    {
                        _splashBadgeImg.enabled = false;
                        if (_splashBadgeText != null) _splashBadgeText.enabled = false;
                    }
                }
            }
            if (_tableLayer != null && _tableLayer.activeSelf && _turnDeadlineMs > 0 &&
                (_phase == TablePhase.PhaseBidding || _phase == TablePhase.PhaseDoubling || _phase == TablePhase.PhaseRedoubling || _phase == TablePhase.PhasePlaying))
            {
                long remMs = _turnDeadlineMs - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                int sec = Mathf.Max(0, Mathf.CeilToInt(remMs / 1000f));
                if (_playHintLabel != null && _phase == TablePhase.PhasePlaying &&
                    (sec != _lastTurnSec || _currentTurnSeat != _lastTurnSeat || _isSpectator != _lastTurnSpectator || _phase != _lastTurnPhase))
                {
                    _lastTurnSec = sec;
                    _lastTurnSeat = _currentTurnSeat;
                    _lastTurnSpectator = _isSpectator;
                    _lastTurnPhase = _phase;
                    if (_isSpectator)
                        _playHintLabel.text = $"观战中 · 当前回合剩余 {sec}s";
                    else
                        _playHintLabel.text = _currentTurnSeat == _mySeat ? $"轮到你出牌 · 剩余 {sec}s" : $"等待道友出牌 · {sec}s";
                }
            }
            if (_tableLayerRect != null)
            {
                if (_reduceMotion || _shakeTrauma <= 0f)
                {
                    _shakeTrauma = 0f;
                    if (_tableLayerRect.anchoredPosition != Vector2.zero)
                        _tableLayerRect.anchoredPosition = Vector2.zero;
                }
                else
                {
                    float s = _shakeTrauma * _shakeTrauma;
                    float amp = 20f * s;
                    float ox = Mathf.Sin(Time.unscaledTime * 57f) * amp;
                    float oy = Mathf.Cos(Time.unscaledTime * 71f) * amp * 0.72f;
                    _tableLayerRect.anchoredPosition = new Vector2(ox, oy);
                    _shakeTrauma = Mathf.Max(0f, _shakeTrauma - dt * 2.5f);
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
            _session.SwapThreeUpdated += OnSwapThreeUpdated;
            _session.BidUpdated += OnBidUpdated;
            _session.DoubleUpdated += OnDoubleUpdated;
            _session.OpenHandUpdated += OnOpenHandUpdated;
            _session.UndoPuzzleResponded += OnUndoPuzzleResponded;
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
                ShowToast("与牌桌服连接断开");
                if (_tableLayer != null && _tableLayer.activeSelf && _reconnectBanner != null && _session.CanReconnect)
                {
                    _reconnectBanner.SetActive(true);
                }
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
            _isSpectator = resp.IsSpectator;
            _myOpenHand = false;
            _roomSharedTableTheme = "";
            _roomSharedThemeOwner = "";
            _lastAnnouncedSharedOwner = "";
            if (_featureModal != null) _featureModal.SetActive(false);
            if (_reconnectBanner != null) _reconnectBanner.SetActive(false);
            if (_settleModal != null) _settleModal.SetActive(false);
            ShowLayer(loading: false, lobby: false, table: true);
            if (resp.Snapshot != null) ApplySnapshot(resp.Snapshot);
            ShowToast(_isSpectator ? $"已进入观战：牌桌 #{resp.TableId}" : $"已进入牌桌 #{resp.TableId}");
        }

        private void OnSnapshotUpdated(TableSnapshotNotify snap) => ApplySnapshot(snap);

        private List<int> GetActiveLaiziRanks()
        {
            var ranks = new List<int>(2);
            if (_activeMode != RoomMode.Laizi && _activeMode != RoomMode.TiandiLaizi) return ranks;
            if (_tianLaiziRank >= 0 && _tianLaiziRank <= 12) ranks.Add(_tianLaiziRank);
            if (_diLaiziRank >= 0 && _diLaiziRank <= 12 && _diLaiziRank != _tianLaiziRank) ranks.Add(_diLaiziRank);
            return ranks;
        }

        private static string ModeDisplayName(RoomMode mode)
        {
            switch (mode)
            {
                case RoomMode.NoShuffle: return "天劫不洗牌";
                case RoomMode.Laizi: return "仙符单癞子";
                case RoomMode.TiandiLaizi: return "天地双癞子";
                case RoomMode.GrabLandlord: return "欢乐抢地主";
                case RoomMode.TwoPlayer: return "二人极速让牌";
                case RoomMode.SwapThree: return "疯狂换三张";
                case RoomMode.Team2V2: return "2v2组队开黑";
                case RoomMode.FourPlayer: return "四人两副牌";
                case RoomMode.Ranked: return "紫霄排位";
                case RoomMode.Tournament: return "仙门大奖赛";
                case RoomMode.Friend: return "好友房";
                case RoomMode.Puzzle: return "残局挑战";
                default: return "经典场";
            }
        }

        private void RefreshModePillBadge()
        {
            if (_modeNoShuffleBadge == null) return;
            string pill = "";
            if (!string.IsNullOrEmpty(_activeJJCupId))
            {
                pill = !string.IsNullOrEmpty(_jjCupStageLabel) ? _jjCupStageLabel : "JJ打立出局赛";
                if (_jjCupCutLine > 0) pill += $" · 淘汰线{_jjCupCutLine}";
            }
            else if (!string.IsNullOrEmpty(_activeTournamentId))
            {
                string stName = !string.IsNullOrEmpty(_tournamentStageName) ? _tournamentStageName : "初赛";
                int st = _tournamentStage > 0 ? _tournamentStage : 1;
                int tot = _tournamentTotalStages > 0 ? _tournamentTotalStages : 3;
                int sm = _tournamentStageMult > 0 ? _tournamentStageMult : 1;
                pill = $"{stName}({st}/{tot})·底分×{sm}";
                if (_activeMode == RoomMode.TiandiLaizi)
                    pill = FormatLaiziPill($"{stName}×{sm} ");
                else if (_activeMode == RoomMode.TwoPlayer)
                    pill = $"{stName}×{sm}·让{_letCards}牌";
            }
            else
            {
                switch (_activeMode)
                {
                    case RoomMode.NoShuffle: pill = "天劫不洗牌"; break;
                    case RoomMode.Laizi:
                        pill = _diLaiziRank >= 0 ? $"单癞子 · 癞:{DdzCardRules.RankLabel(_diLaiziRank)}" : "仙符单癞子";
                        break;
                    case RoomMode.TiandiLaizi:
                        pill = FormatLaiziPill("");
                        break;
                    case RoomMode.GrabLandlord:
                        pill = _grabCount > 0 ? $"欢乐抢地主 · 抢{_grabCount}次" : "欢乐抢地主";
                        break;
                    case RoomMode.TwoPlayer:
                        pill = $"二人极速 · 让{_letCards}牌";
                        break;
                    case RoomMode.SwapThree:
                        pill = _phase == TablePhase.PhaseSwapThree ? "换三张 · 选3张" : "疯狂换三张";
                        break;
                    case RoomMode.Team2V2:
                        pill = "2v2组队 · 队友看牌";
                        break;
                    case RoomMode.FourPlayer:
                        pill = "四人108张 · 5~8炸";
                        break;
                }
            }
            if (_bottomBonusMult > 1 && !string.IsNullOrEmpty(_bottomBonusLabel))
            {
                pill = string.IsNullOrEmpty(pill) ? _bottomBonusLabel : $"{pill} · {_bottomBonusLabel}";
            }
            bool show = !string.IsNullOrEmpty(pill);
            _modeNoShuffleBadge.SetActive(show);
            if (show && _modePillText != null) _modePillText.text = pill;
        }

        private string FormatLaiziPill(string prefix)
        {
            string t = _tianLaiziRank >= 0 ? DdzCardRules.RankLabel(_tianLaiziRank) : "?";
            string d = _diLaiziRank >= 0 ? DdzCardRules.RankLabel(_diLaiziRank) : "待定";
            return $"{prefix}天:{t} 地:{d}";
        }

        private void OnCardsDealt(DealCardsNotify deal)
        {
            _mySeat = deal.MySeat;
            _phase = deal.Phase != TablePhase.PhaseWaiting ? deal.Phase : TablePhase.PhaseBidding;
            if (deal.RequiredSeats > 0) _requiredSeats = deal.RequiredSeats;
            _landlordSeat = -1;
            _highestBid = 0;
            _grabCallerSeat = -1;
            _grabCount = 0;
            _letCards = 0;
            _mySwapSubmitted = false;
            _bottomBonusMult = 1;
            _bottomBonusLabel = "";
            _tianLaiziRank = (_activeMode == RoomMode.TiandiLaizi) ? deal.TianLaiziRank : -1;
            _diLaiziRank = -1;
            _myOpenHand = false;
            _lastPlaySeat = -1;
            _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
            _currentTurnSeat = (_phase == TablePhase.PhaseSwapThree || _phase == TablePhase.PhaseDoubling) ? -1 : deal.FirstBidSeat;
            _turnDeadlineMs = deal.TurnDeadlineUnixMs;
            _playedHistory.Clear();
            _myHand.Clear();
            _myHand.AddRange(deal.MyHand);
            SortMyHand();
            _selectedCards.Clear();
            _currentHints.Clear();
            if (_settleModal != null) _settleModal.SetActive(false);

            UpdateSeatLayoutForCapacity();
            for (int i = 0; i < _seatWidgets.Length; i++)
            {
                if (_seatWidgets[i] == null) continue;
                _seatWidgets[i].Rig.SetRole(false, false);
                _seatWidgets[i].Rig.PlayAction("idle");
                if (_seatWidgets[i].OpenHandBadge != null) _seatWidgets[i].OpenHandBadge.enabled = false;
                ClearPlayedZone(_seatWidgets[i]);
                ClearOpenHandZone(_seatWidgets[i]);
            }
            RefreshBottomCards(null);
            UpdatePotDisplay(0);
            RefreshModePillBadge();
            RebuildHandCards();
            RefreshActionBars();
            RefreshCardCounter();
            _sfx.Play(DdzSfx.Deal);
            _fxPlayer?.PlayFx("deal-trail", new Vector2(0f, -60f), 320f);

            if (_phase == TablePhase.PhaseSwapThree)
                ShowToast($"第 {deal.RoundNo} 局疯狂换三张 · 请选 3 张手牌与下家交换！");
            else if (_activeMode == RoomMode.Team2V2)
                ShowToast($"第 {deal.RoundNo} 局 2v2 组队开黑 · 已自动共享队友手牌，请选择是否加倍！");
            else if (_activeMode == RoomMode.FourPlayer)
                ShowToast($"第 {deal.RoundNo} 局四人两副牌（108 张 · 5~8 炸/四王天王炸）· 请叫地主");
            else if (_activeMode == RoomMode.TiandiLaizi && _tianLaiziRank >= 0)
                ShowToast($"第 {deal.RoundNo} 局发牌 · 天癞子：【{DdzCardRules.RankLabel(_tianLaiziRank)}】已揭晓！");
            else if (_activeMode == RoomMode.TwoPlayer)
                ShowToast($"第 {deal.RoundNo} 局二人极速开牌（去3/4共46张）· 请叫地主");
            else
                ShowToast($"第 {deal.RoundNo} 局发牌完成 · 请叫地主");
        }

        private void OnSwapThreeUpdated(SwapThreeNotify sn)
        {
            if (sn.SeatIndex == _mySeat) _mySwapSubmitted = true;
            _phase = sn.Phase;
            _currentTurnSeat = sn.NextTurnSeat;
            _turnDeadlineMs = sn.TurnDeadlineUnixMs;
            if (sn.AllDone)
            {
                _selectedCards.Clear();
                _sfx.Play(DdzSfx.Deal);
                if (!_isSpectator && sn.ReceivedCards.Count > 0)
                {
                    var labels = new List<string>(sn.ReceivedCards.Count);
                    foreach (uint c in sn.ReceivedCards) labels.Add(DdzCardRules.CardLabel(c));
                    ShowToast($"换三张完成！收到上家手牌：{string.Join(" ", labels)} · 开始叫地主");
                }
                else
                {
                    ShowToast("换三张完成！开始叫地主");
                }
            }
            RefreshModePillBadge();
            UpdateTurnRings();
            RefreshActionBars();
        }

        private void OnBidUpdated(BidNotify bid)
        {
            _highestBid = bid.HighestBid;
            _phase = bid.Phase;
            _currentTurnSeat = bid.NextTurnSeat;
            _turnDeadlineMs = bid.TurnDeadlineUnixMs;
            _letCards = bid.LetCards;
            _grabCount = bid.GrabCount;
            if (_grabMode && !bid.IsGrabAction && bid.Score > 0)
                _grabCallerSeat = bid.SeatIndex;
            _sfx.Play(bid.Score > 0 ? DdzSfx.Bid : DdzSfx.Pass);

            int rel = RelativeSlot(bid.SeatIndex);
            string bidText;
            if (_grabMode)
            {
                if (!bid.IsGrabAction) bidText = bid.Score > 0 ? "叫地主！" : "不叫";
                else bidText = bid.Score > 0 ? (_activeMode == RoomMode.TwoPlayer ? $"抢地主(让{bid.LetCards}牌)" : "抢地主 ×2！") : "不抢";
            }
            else
            {
                bidText = bid.Score == 0 ? "不叫" : $"叫 {bid.Score} 分";
            }
            _seatWidgets[rel].Rig.ShowChatAndExpression(bid.Score > 0 ? "smug" : "thinking", bidText, 2.2f);

            if (bid.LandlordConfirmed)
            {
                _landlordSeat = bid.LandlordSeat;
                _bottomBonusMult = bid.BottomBonusMult > 0 ? bid.BottomBonusMult : 1;
                _bottomBonusLabel = bid.BottomBonusLabel ?? "";
                if (_activeMode == RoomMode.Laizi || _activeMode == RoomMode.TiandiLaizi)
                    _diLaiziRank = bid.DiLaiziRank;
                RefreshBottomCards(bid.BottomCards);
                if (!_isSpectator && _landlordSeat == _mySeat)
                {
                    foreach (uint c in bid.BottomCards)
                        if (!_myHand.Contains(c)) _myHand.Add(c);
                    SortMyHand();
                }
                // Always rebuild hand on landlord confirm so newly revealed Laizi badges light up!
                RebuildHandCards();
                for (int s = 0; s < _requiredSeats; s++)
                {
                    int slot = RelativeSlot(s);
                    _seatWidgets[slot].Rig.SetRole(true, s == _landlordSeat);
                }
                string extra = "";
                if (_bottomBonusMult > 1 && !string.IsNullOrEmpty(_bottomBonusLabel))
                {
                    extra += $" · 掀底牌奇缘：【{_bottomBonusLabel}】";
                    _sfx.Play(DdzSfx.Win);
                    _fxPlayer?.PlayFx("reward-sparkle", new Vector2(0f, 80f), 380f);
                    TriggerSplashBadge("badge-cny-pot-claim", _bottomBonusLabel);
                }
                if ((_activeMode == RoomMode.Laizi || _activeMode == RoomMode.TiandiLaizi) && _diLaiziRank >= 0)
                    extra += $" · 地癞子：【{DdzCardRules.RankLabel(_diLaiziRank)}】";
                else if (_activeMode == RoomMode.TwoPlayer)
                    extra += $" · 地主让 {_letCards} 张牌";
                ShowToast($"地主已定 · 倍数 ×{bid.Multiplier}{extra} · 请选择是否加倍");
            }
            RefreshModePillBadge();
            UpdateTurnRings();
            RefreshActionBars();
            RefreshCardCounter();
        }

        private void OnDoubleUpdated(DoubleNotify dn)
        {
            _phase = dn.Phase;
            _currentTurnSeat = dn.NextTurnSeat;
            _turnDeadlineMs = dn.TurnDeadlineUnixMs;
            _sfx.Play(dn.Choice != DoubleChoice.DoubleNone ? DdzSfx.Bid : DdzSfx.Click);

            int rel = RelativeSlot(dn.SeatIndex);
            string lbl = dn.Choice == DoubleChoice.DoubleRedoubleX2 ? "回敬反加倍 ×2！！"
                : dn.Choice == DoubleChoice.DoubleSuperX4 ? "超级加倍 ×4！"
                : dn.Choice == DoubleChoice.DoubleX2 ? "加倍 ×2！" : "不加倍";
            _seatWidgets[rel].Rig.ShowChatAndExpression(dn.Choice != DoubleChoice.DoubleNone ? "laugh" : "calm", lbl, 2.4f);

            if (dn.Choice == DoubleChoice.DoubleRedoubleX2)
            {
                _fxPlayer?.PlayFx("reward-sparkle", new Vector2(0f, 40f), 360f);
                TriggerSplashBadge("icon-redouble-counter", $"地主反加倍 ×2 → 总倍×{dn.Multiplier}");
                ShowToast($"地主回敬反加倍 ×2！当前总倍数 ×{dn.Multiplier}");
            }
            else if (_phase == TablePhase.PhaseRedoubling)
            {
                ShowToast(_landlordSeat == _mySeat
                    ? "农民已加倍挑衅！是否回敬「反加倍 ×2」？"
                    : "农民已加倍，等待地主决定是否回敬反加倍...");
            }
            else if (dn.AllDone)
            {
                _lastPlaySeat = -1;
                _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
                ShowToast(_activeMode == RoomMode.Team2V2
                    ? $"2v2 组队开局（青龙 vs 朱雀 · 当前倍数 ×{dn.Multiplier}）"
                    : $"牌局开始 · 地主先出牌（当前倍数 ×{dn.Multiplier}）");
            }
            UpdateTurnRings();
            RefreshActionBars();
        }

        private void OnOpenHandUpdated(OpenHandNotify oh)
        {
            if (oh.SeatIndex == _mySeat)
            {
                _myOpenHand = true;
                _myPreOpenHand = false;
            }
            int ohMult = oh.OpenHandMult > 0 ? oh.OpenHandMult : 2;
            string ohTag = ohMult >= 5 ? "明牌开始 ×5！！" : (ohMult == 3 ? "明牌抢攻 ×3！" : "明牌 ×2！");
            int rel = RelativeSlot(oh.SeatIndex);
            if (_seatWidgets[rel]?.OpenHandBadge != null)
            {
                Sprite smallSp = _art?.GetAtlasSprite("badge-openhand-small");
                if (smallSp != null) _seatWidgets[rel].OpenHandBadge.sprite = smallSp;
                _seatWidgets[rel].OpenHandBadge.enabled = true;
            }
            _seatWidgets[rel].Rig.ShowChatAndExpression("smug", $"{ohTag}（总倍 ×{oh.Multiplier}）", 2.8f);
            ShowOpenHandCards(_seatWidgets[rel], oh.Cards);
            UpdatePotDisplay(oh.PotBeans);
            TriggerSplashBadge("badge-openhand-banner", ohMult > 2 ? ohTag : null);
            _sfx.Play(DdzSfx.Bid);
            RefreshActionBars();
        }

        private void OnUndoPuzzleResponded(UndoPuzzleMoveResp resp)
        {
            if (resp.Ok)
            {
                _puzzleUndoCount = resp.RemainingHistory;
                _selectedCards.Clear();
                _sfx.Play(DdzSfx.Deal);
                ShowToast($"免费悔牌成功！已退回上一步（可继续悔牌 {resp.RemainingHistory} 步）");
                RefreshActionBars();
            }
            else
            {
                ShowToast(resp.ErrMsg ?? "当前无法悔牌");
            }
        }

        private void OnPlayResponded(PlayCardsResp resp)
        {
            if (!resp.Ok) ShowToast($"出牌无效：{resp.ErrMsg}");
        }

        private void OnCardsPlayed(PlayCardsNotify pn)
        {
            _currentTurnSeat = pn.NextTurnSeat;
            _turnDeadlineMs = pn.TurnDeadlineUnixMs;
            int rel = RelativeSlot(pn.SeatIndex);

            if (pn.Pass)
            {
                _sfx.Play(DdzSfx.Pass);
                ShowPlayedPass(_seatWidgets[rel]);
                _seatWidgets[rel].Rig.ShowChatAndExpression("calm", "不出", 1.5f);
                if (pn.IsNewTrick)
                {
                    _lastPlaySeat = -1;
                    _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
                    for (int i = 0; i < _seatWidgets.Length; i++)
                        if (_seatWidgets[i] != null) ClearPlayedZone(_seatWidgets[i]);
                }
                if (pn.IsJiefeng)
                {
                    _sfx.Play(DdzSfx.Bid);
                    _fxPlayer?.PlayFx("play-glow", Vector2.zero, 360f);
                    ShowToast("★ 队友接风成功！无人压过，队友获得自由出牌权！★");
                }
            }
            else
            {
                _lastPlaySeat = pn.SeatIndex;
                var played = new List<uint>(pn.Cards);
                var prevEvalForPlay = _lastPlayEval;
                if (_activeMode == RoomMode.FourPlayer)
                {
                    _lastPlayEval = DdzCardRules.ClassifyTwoDeck(played);
                }
                else
                {
                    _lastPlayEval = DdzCardRules.ClassifyForBeatWithLaizi(played, prevEvalForPlay, GetActiveLaiziRanks());
                    if (_lastPlayEval.Type == HandType.HandInvalid)
                        _lastPlayEval = DdzCardRules.ClassifyWithLaizi(played, GetActiveLaiziRanks());
                }
                _playedHistory.AddRange(played);

                if (!_isSpectator && pn.SeatIndex == _mySeat)
                {
                    foreach (uint c in played)
                    {
                        _myHand.Remove(c);
                        _selectedCards.Remove(c);
                    }
                    RebuildHandCards();
                }

                ShowPlayedCards(_seatWidgets[rel], played, pn.HandType);
                UpdateSeatCountLabel(_seatWidgets[rel], pn.RemainingCount);
                _seatWidgets[rel].Rig.PlayAction("play");

                // Low-card dramatic alert ("报单！/ 报双！") — authentic Huanle & JJ tension!
                if (pn.RemainingCount == 1 || pn.RemainingCount == 2)
                {
                    _sfx.Play(DdzSfx.AlertLowCards);
                    string alertTag = pn.RemainingCount == 1 ? "⚠ 警报：报单（仅剩 1 张）！" : "⚠ 警报：报双（仅剩 2 张）！";
                    _seatWidgets[rel].Rig.ShowChatAndExpression("surprise", alertTag, 3.0f);
                    var sPos = _seatWidgets[rel].Root.GetComponent<RectTransform>().anchoredPosition;
                    _fxPlayer?.PlayFx("turn-ring", sPos, 240f);
                    if (pn.SeatIndex != _mySeat) ShowToast($"{_seatWidgets[rel].NameText.text} {alertTag}");
                }
                if (_activeMode == RoomMode.Puzzle && pn.SeatIndex == _mySeat) _puzzleUndoCount++;

                if (pn.HandType == HandType.HandHeavenRocket)
                {
                    _sfx.Play(DdzSfx.Rocket);
                    _fxPlayer?.PlayFx("rocket-trail", Vector2.zero, 440f);
                    TriggerTableShake(1.0f);
                    TriggerSplashBadge("ui.cards-source.rocket.png", "四王天王炸 ×4");
                    ShowToast($"四王天王炸！！！倍数 ×4 → ×{pn.Multiplier}");
                    if (!_isSpectator && pn.SeatIndex == _mySeat) _platform?.UnlockAchievement("ddz_heaven_rocket", "四王天王炸");
                }
                else if (pn.HandType == HandType.HandRocket)
                {
                    _sfx.Play(DdzSfx.Rocket);
                    _fxPlayer?.PlayFx("rocket-trail", Vector2.zero, 384f);
                    if (_equippedFxSkin == "fx_cny_ingot_bomb")
                        _fxPlayer?.PlayFx("win-gold", Vector2.zero, 440f);
                    else if (_equippedFxSkin == "fx_thunder_sword")
                        _fxPlayer?.PlayFx("bomb-burst", Vector2.zero, 420f);
                    TriggerTableShake(0.88f);
                    TriggerSplashBadge("ui.cards-source.rocket.png");
                    ShowToast($"王炸！！倍数翻倍 → ×{pn.Multiplier}");
                    if (!_isSpectator && pn.SeatIndex == _mySeat) _platform?.UnlockAchievement("ddz_rocket", "天雷王炸");
                }
                else if (pn.HandType == HandType.HandBomb7 || pn.HandType == HandType.HandBomb8)
                {
                    _sfx.Play(DdzSfx.Rocket);
                    _fxPlayer?.PlayFx("bomb-burst", Vector2.zero, 440f);
                    TriggerTableShake(0.92f);
                    string bLabel = pn.HandType == HandType.HandBomb8 ? "八炸核爆 ×4" : "七炸 ×4";
                    TriggerSplashBadge("ui.cards-source.bomb.png", bLabel);
                    ShowToast($"{DdzCardRules.HandTypeDisplayName(pn.HandType)} 倍数 ×4 → ×{pn.Multiplier}");
                    if (!_isSpectator && pn.SeatIndex == _mySeat) _platform?.UnlockAchievement("ddz_mega_bomb", "七八连环神炸");
                }
                else if (pn.HandType == HandType.HandBomb6)
                {
                    _sfx.Play(DdzSfx.Bomb);
                    _fxPlayer?.PlayFx("bomb-burst", Vector2.zero, 410f);
                    TriggerTableShake(0.75f);
                    TriggerSplashBadge("ui.cards-source.bomb.png", "六炸 ×3");
                    ShowToast($"六炸！！倍数 ×3 → ×{pn.Multiplier}");
                }
                else if (pn.HandType == HandType.HandBomb5)
                {
                    _sfx.Play(DdzSfx.Bomb);
                    _fxPlayer?.PlayFx("bomb-burst", Vector2.zero, 396f);
                    TriggerTableShake(0.68f);
                    TriggerSplashBadge("ui.cards-source.bomb.png", "五炸 ×2");
                    ShowToast($"五炸！倍数翻倍 → ×{pn.Multiplier}");
                }
                else if (pn.HandType == HandType.HandPureLaiziBomb)
                {
                    _sfx.Play(DdzSfx.Rocket);
                    _fxPlayer?.PlayFx("bomb-burst", Vector2.zero, 420f);
                    TriggerTableShake(0.85f);
                    TriggerSplashBadge("ui.cards-source.bomb.png", "纯癞子炸 ×4");
                    ShowToast($"纯癞子炸弹！！倍数 ×4 → ×{pn.Multiplier}");
                    if (!_isSpectator && pn.SeatIndex == _mySeat) _platform?.UnlockAchievement("ddz_pure_laizi_bomb", "纯癞子神炸");
                }
                else if (pn.HandType == HandType.HandBomb || pn.HandType == HandType.HandSoftBomb)
                {
                    _sfx.Play(DdzSfx.Bomb);
                    _fxPlayer?.PlayFx("bomb-burst", Vector2.zero, 384f);
                    TriggerTableShake(0.58f);
                    TriggerSplashBadge("ui.cards-source.bomb.png", pn.HandType == HandType.HandSoftBomb ? "软炸 ×2" : null);
                    ShowToast($"{(pn.HandType == HandType.HandSoftBomb ? "软炸弹！" : "硬炸弹！")}倍数翻倍 → ×{pn.Multiplier}");
                    if (!_isSpectator && pn.SeatIndex == _mySeat) _platform?.UnlockAchievement("ddz_bomb", "雷霆四炸");
                }
                else if (pn.HandType == HandType.HandStraight || pn.HandType == HandType.HandDoubleStraight ||
                         pn.HandType == HandType.HandAirplane || pn.HandType == HandType.HandAirplaneSingles || pn.HandType == HandType.HandAirplanePairs)
                {
                    _sfx.Play(DdzSfx.PlayCard);
                    _fxPlayer?.PlayFx("deal-trail", new Vector2(0f, 18f), 320f);
                    _fxPlayer?.PlayFx("play-glow", new Vector2(0f, 10f), 280f);
                    TriggerTableShake(0.22f);
                }
                else
                {
                    _sfx.Play(DdzSfx.PlayCard);
                    _fxPlayer?.PlayFx("play-glow", new Vector2(0f, 10f), 260f);
                }
            }

            _currentHints.Clear();
            _hintCursor = 0;
            UpdatePotDisplay(pn.PotBeans);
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
            bool iRankedUp = false;
            string promotedTitle = "";
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(settle.PuzzleId))
            {
                sb.AppendLine(settle.LandlordWon
                    ? $"残局通关成功！首通奖励 +{settle.PuzzleBonusBeans} 欢乐豆"
                    : "残局惜败，可重新挑战该残局！");
            }
            else
            {
                string capTxt = settle.MultiplierCapped && settle.MaxMultiplier > 0 ? $"（已触本场封顶 ×{settle.MaxMultiplier}）" : "";
                sb.AppendLine($"第 {settle.RoundNo} 局 · 底分 {settle.BaseScore} · 终局倍数 ×{settle.FinalMultiplier}{capTxt}");
                if (settle.Spring) sb.AppendLine(_activeMode == RoomMode.Team2V2 ? "【双游完胜 ×2】" : "【春天 ×2】");
                if (settle.AntiSpring) sb.AppendLine("【反春 ×2】");
                if (_bottomBonusMult > 1 && !string.IsNullOrEmpty(_bottomBonusLabel))
                    sb.AppendLine($"【掀底牌：{_bottomBonusLabel}】");
                if (settle.BombCount > 0 || settle.RocketCount > 0)
                    sb.AppendLine($"炸弹 {settle.BombCount} · 王炸 {settle.RocketCount}");
                if (settle.PotBeans > 0)
                    sb.AppendLine($"【新春聚宝盆彩金 +{settle.PotBeans} 豆】");
                if (!string.IsNullOrEmpty(settle.JjCupId))
                {
                    string cutTxt = settle.JjCupCutLine > 0 ? $" · 淘汰线 {settle.JjCupCutLine}" : "";
                    sb.AppendLine($"【{settle.JjCupStageLabel}】实时赛分 {settle.JjCupScore} · 暂列第 {settle.JjCupRank} 名{cutTxt}");
                    if (settle.JjCupRewardBeans > 0 || settle.JjCupRewardTickets > 0)
                        sb.AppendLine($"★ JJ定局决赛嘉奖：+{settle.JjCupRewardBeans} 豆 · +{settle.JjCupRewardTickets} 奖券 · +{settle.JjCupRewardMasterPts} 大师分 ★");
                }
                if (!string.IsNullOrEmpty(settle.TournamentId))
                {
                    string stLabel = !string.IsNullOrEmpty(settle.TournamentStageName) ? settle.TournamentStageName : $"第{settle.TournamentStage}轮";
                    if (settle.TournamentIsChampion)
                    {
                        sb.AppendLine($"★ 仙门夺冠（{stLabel} ×{settle.TournamentStageMult}）！立得 +{settle.TournamentPendingBeans} 豆 · +{settle.TournamentPendingTickets} 仙门奖券 · +{settle.TournamentPendingMasterPts} 大师分 ★");
                    }
                    else if (settle.TournamentCanAdvance)
                    {
                        sb.AppendLine($"★ {stLabel}晋级成功！当前锁定：+{settle.TournamentPendingBeans} 豆 · +{settle.TournamentPendingTickets} 奖券 · +{settle.TournamentPendingMasterPts} 大师分");
                        sb.AppendLine($"→ 晋级下一轮底分/奖池/奖券再 ×2（若失利仍享保底 +{settle.TournamentGuaranteedBeans} 豆 / +{settle.TournamentGuaranteedTickets} 券），也可立即「见好就收」！");
                    }
                    else if (settle.TournamentGuaranteedBeans > 0 || settle.TournamentGuaranteedTickets > 0)
                    {
                        sb.AppendLine($"【{stLabel}止步 · 晋级保底奖励已发放：+{settle.TournamentGuaranteedBeans} 豆 · +{settle.TournamentGuaranteedTickets} 奖券】");
                    }
                    else if (settle.TournamentPrizeBeans > 0)
                    {
                        sb.AppendLine($"【仙门大奖赛 · {stLabel}({settle.TournamentStage}/{settle.TournamentTotalStages}) · 冠军终极奖池 {settle.TournamentPrizeBeans} 豆】");
                    }
                }
            }
            sb.AppendLine();

            long myPotBonus = 0;
            foreach (var r in settle.Results)
            {
                int rel = RelativeSlot(r.SeatIndex);
                _seatWidgets[rel].Rig.PlayAction(r.IsWinner ? "win" : "lose");
                _seatWidgets[rel].BeansText.text = $"豆 {r.FinalBeans}";
                if (r.SeatIndex == _mySeat)
                {
                    iWon = r.IsWinner;
                    _myBeans = r.FinalBeans;
                    myPotBonus = r.PotBonusBeans;
                    if (!string.IsNullOrEmpty(r.NewRankTitle)) _myRankTitle = r.NewRankTitle;
                    _myRankPoints = r.RankPoints;
                    _myWinStreak = r.WinStreak;
                    if (r.RankUp)
                    {
                        iRankedUp = true;
                        promotedTitle = r.NewRankTitle;
                    }
                }
                string role = _activeMode == RoomMode.Team2V2
                    ? (r.SeatIndex % 2 == 0 ? "青龙队" : "朱雀队")
                    : (r.IsLandlord ? "地主" : "农民");
                string sign = r.DeltaBeans >= 0 ? "+" : "";
                string potTxt = r.PotBonusBeans > 0 ? $" +聚宝盆{r.PotBonusBeans}" : "";
                string streakTxt = r.WinStreak >= 2 ? $" · {r.WinStreak}连胜" : "";
                string realmTxt = string.IsNullOrEmpty(r.NewRankTitle) ? "" : $" ({r.NewRankTitle})";
                sb.AppendLine($"{r.Nickname} [{role}]{realmTxt}  {sign}{r.DeltaBeans}{potTxt} 豆  (余 {r.FinalBeans}){streakTxt}");
            }
            if (myPotBonus > 0)
            {
                _fxPlayer?.PlayFx("reward-sparkle", new Vector2(0f, 30f), 360f);
            }
            if (iRankedUp)
            {
                sb.AppendLine();
                sb.AppendLine($"★ 境界突破！恭喜晋升【{promotedTitle}】★");
                _fxPlayer?.PlayFx("rank-up", new Vector2(0f, 120f), 384f);
                ShowToast($"恭喜境界突破：晋升【{promotedTitle}】！");
            }

            if (settle.Spring)
            {
                _sfx.Play(DdzSfx.Spring);
                _fxPlayer?.PlayFx("spring-petals", Vector2.zero, 384f);
                TriggerTableShake(0.65f);
                TriggerSplashBadge("ui.cards-source.spring.png");
            }
            else if (settle.AntiSpring)
            {
                _sfx.Play(DdzSfx.Spring);
                _fxPlayer?.PlayFx("counter-spring-leaves", Vector2.zero, 384f);
                TriggerTableShake(0.65f);
                TriggerSplashBadge("ui.cards-source.counter-spring.png");
            }
            else if (myPotBonus > 0)
            {
                TriggerSplashBadge("badge-cny-pot-claim", $"聚宝盆彩金 +{myPotBonus}");
            }
            _sfx.Play(iWon ? DdzSfx.Win : DdzSfx.Lose);
            _fxPlayer?.PlayFx(iWon ? "win-gold" : "lose-cloud", new Vector2(0f, 60f), 360f);
            if (!_isSpectator && iWon)
            {
                _platform?.UnlockAchievement("ddz_first_win", "初登仙桌");
                if (settle.Spring || settle.AntiSpring) _platform?.UnlockAchievement("ddz_spring", "一气春天");
                if (iRankedUp) _platform?.UnlockAchievement("ddz_realm_up", $"境界突破：{promotedTitle}");
            }

            if (_settleWinBannerImg != null)
            {
                Sprite wSp = _art?.GetAtlasSprite("badge-cny-win");
                if (wSp != null) _settleWinBannerImg.sprite = wSp;
                _settleWinBannerImg.enabled = !_isSpectator && iWon && wSp != null;
            }
            _settleCanAdvance = !_isSpectator && !string.IsNullOrEmpty(settle.TournamentId) && settle.TournamentCanAdvance;
            _settleJjCanContinue = !_isSpectator && !string.IsNullOrEmpty(settle.JjCupId) && settle.JjCupCanContinue;
            if (_settleTitleText != null)
            {
                if (_isSpectator)
                {
                    _settleTitleText.text = _activeMode == RoomMode.Team2V2
                        ? (settle.LandlordWon ? "观战结束：青龙队胜" : "观战结束：朱雀队胜")
                        : (settle.LandlordWon ? "观战结束：地主胜" : "观战结束：农民胜");
                }
                else if (!string.IsNullOrEmpty(settle.JjCupId) && settle.JjCupFinished)
                    _settleTitleText.text = settle.JjCupStageLabel;
                else if (_settleJjCanContinue)
                    _settleTitleText.text = $"{settle.JjCupStageLabel} · 晋级成功！";
                else if (settle.TournamentIsChampion)
                    _settleTitleText.text = "仙门夺冠 · 大获全胜！";
                else if (_settleCanAdvance)
                    _settleTitleText.text = "晋级成功 · 奖池翻倍！";
                else
                    _settleTitleText.text = iWon ? "道友大胜！" : "惜败一局，再战！";
            }
            if (_settleAgainBtnText != null)
                _settleAgainBtnText.text = _settleJjCanContinue ? "进入下一副(JJ赛)"
                    : (_settleCanAdvance ? "晋级下轮(再×2!)" : "再来一局");
            if (_settleExitBtnText != null)
                _settleExitBtnText.text = _settleCanAdvance ? "见好就收(落袋)" : "返回大厅";
            if (_settleRankBadgeImg != null)
            {
                Sprite rSp = _art?.GetAtlasSprite(RankTierAtlasIdFromTitle(_myRankTitle));
                _settleRankBadgeImg.sprite = rSp;
                _settleRankBadgeImg.enabled = rSp != null;
            }
            if (_settleDetailText != null) _settleDetailText.text = sb.ToString();
            if (_settleModal != null) _settleModal.SetActive(true);
            RefreshLobbyProfile();
        }

        private void OnChatReceived(ChatNotify chat)
        {
            int rel = RelativeSlot(chat.SeatIndex);
            _seatWidgets[rel].Rig.ShowChatAndExpression(chat.Expression, chat.Text, 3.2f);
            if (!string.IsNullOrEmpty(chat.EmoteId) && chat.EmoteId.StartsWith("celeb_", StringComparison.Ordinal))
            {
                _sfx.Play(DdzSfx.Win);
                string fx = chat.EmoteId == "celeb_ingot_rain" ? "win-gold" : (chat.EmoteId == "celeb_firecracker" ? "bomb-burst" : "reward-sparkle");
                _fxPlayer?.PlayFx(fx, Vector2.zero, 420f);
                int hashIdx = chat.Text != null ? chat.Text.LastIndexOf("#celeb_", StringComparison.Ordinal) : -1;
                if (hashIdx >= 0)
                {
                    _lastCelebrationId = chat.Text.Substring(hashIdx + 1).Trim();
                    if (_claimCelebrationBtn != null) _claimCelebrationBtn.gameObject.SetActive(true);
                }
                ShowToast(chat.Text ?? "全桌同乐喜气特效！");
                return;
            }
            if (!string.IsNullOrEmpty(chat.EmoteId))
            {
                _sfx.Play(DdzSfx.Emote);
                int targetSeat = chat.TargetSeat >= 0 ? chat.TargetSeat : ((chat.SeatIndex + 1) % Mathf.Max(2, _requiredSeats));
                int targetRel = RelativeSlot(targetSeat);
                StartCoroutine(AnimateFlyingEmote(rel, targetRel, chat.EmoteId));
            }
            else
            {
                _sfx.Play(DdzSfx.Click);
            }
        }

        private System.Collections.IEnumerator AnimateFlyingEmote(int fromRel, int toRel, string emoteId)
        {
            if (_tableLayer == null || fromRel < 0 || fromRel >= _seatWidgets.Length || toRel < 0 || toRel >= _seatWidgets.Length)
                yield break;
            if (_seatWidgets[fromRel]?.Root == null || _seatWidgets[toRel]?.Root == null) yield break;

            string iconId = "icon-emote-ingot", fallbackId = "icon-cny-treasure-bowl", fxId = "reward-sparkle";
            for (int i = 0; i < TableEmotes.Length; i++)
            {
                if (TableEmotes[i].Id == emoteId)
                {
                    iconId = TableEmotes[i].IconId;
                    fallbackId = TableEmotes[i].FallbackIcon;
                    fxId = TableEmotes[i].FxId;
                    break;
                }
            }
            Sprite sp = _art?.GetAtlasSprite(iconId) ?? _art?.GetAtlasSprite(fallbackId);
            if (sp == null) yield break;

            var go = new GameObject($"FlyingEmote_{emoteId}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_tableLayer.transform, false);
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(96f, 96f);

            var fromRt = _seatWidgets[fromRel].Root.GetComponent<RectTransform>();
            var toRt = _seatWidgets[toRel].Root.GetComponent<RectTransform>();
            Vector2 startAnchor = fromRt.anchorMin;
            Vector2 endAnchor = toRt.anchorMin;
            float dur = 0.52f;
            float t = 0f;
            while (t < dur && go != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                Vector2 a = Vector2.Lerp(startAnchor, endAnchor, ease);
                a.y += Mathf.Sin(u * Mathf.PI) * 0.10f;
                rt.anchorMin = a;
                rt.anchorMax = a;
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.one * (0.85f + 0.35f * Mathf.Sin(u * Mathf.PI));
                yield return null;
            }
            if (go != null) Destroy(go);
            Vector2 fxOffset = new Vector2((endAnchor.x - 0.5f) * 1400f, (endAnchor.y - 0.5f) * 760f);
            _fxPlayer?.PlayFx(fxId, fxOffset, 240f);
        }

        private void ApplySnapshot(TableSnapshotNotify snap)
        {
            _mySeat = snap.MySeat;
            _isSpectator = snap.IsSpectator;
            _activeRoomCode = snap.RoomCode ?? "";
            _activePuzzleId = snap.PuzzleId ?? "";
            _activeTournamentId = snap.TournamentId ?? "";
            _tournamentStage = snap.TournamentStage;
            _tournamentTotalStages = snap.TournamentTotalStages;
            _tournamentStageName = snap.TournamentStageName ?? "";
            _tournamentStageMult = snap.TournamentStageMult > 0 ? snap.TournamentStageMult : 1;
            _activeMode = snap.Mode;
            _requiredSeats = snap.RequiredSeats > 0
                ? snap.RequiredSeats
                : (snap.Mode == RoomMode.TwoPlayer ? 2 : ((snap.Mode == RoomMode.Team2V2 || snap.Mode == RoomMode.FourPlayer) ? 4 : 3));
            _tianLaiziRank = (_activeMode == RoomMode.Laizi || _activeMode == RoomMode.TiandiLaizi) ? snap.TianLaiziRank : -1;
            _diLaiziRank = (_activeMode == RoomMode.Laizi || _activeMode == RoomMode.TiandiLaizi) ? snap.DiLaiziRank : -1;
            _letCards = snap.LetCards;
            _grabMode = snap.GrabMode || snap.Mode == RoomMode.GrabLandlord || snap.Mode == RoomMode.TwoPlayer;
            _grabCount = snap.GrabCount;
            _grabCallerSeat = snap.GrabCallerSeat;
            _mySwapSubmitted = snap.MySwapSubmitted;
            _bottomBonusMult = snap.BottomBonusMult > 0 ? snap.BottomBonusMult : 1;
            _bottomBonusLabel = snap.BottomBonusLabel ?? "";
            _maxMultiplier = snap.MaxMultiplier;
            _activeJJCupId = snap.JjCupId ?? "";
            _jjCupStageLabel = snap.JjCupStageLabel ?? "";
            _jjCupCutLine = snap.JjCupCutLine;
            _jjCupScore = snap.JjCupScore;
            _puzzleUndoCount = snap.PuzzleUndoCount;
            _phase = snap.Phase;
            _landlordSeat = snap.LandlordSeat;
            _currentTurnSeat = snap.CurrentTurnSeat;
            _lastPlaySeat = snap.LastPlaySeat;
            _turnDeadlineMs = snap.TurnDeadlineUnixMs;
            if (snap.LastPlayCards.Count > 0)
            {
                var lpList = new List<uint>(snap.LastPlayCards);
                var classified = _activeMode == RoomMode.FourPlayer
                    ? DdzCardRules.ClassifyTwoDeck(lpList)
                    : DdzCardRules.ClassifyWithLaizi(lpList, GetActiveLaiziRanks());
                if (snap.LastPlayType != HandType.HandInvalid && snap.LastPlayType != HandType.HandPass && classified.Type != snap.LastPlayType)
                    _lastPlayEval = new CardEvaluation(snap.LastPlayType, classified.MainRank, classified.SeqLen, lpList.Count);
                else
                    _lastPlayEval = classified;
            }
            else
            {
                _lastPlayEval = new CardEvaluation(HandType.HandInvalid);
            }

            _myHand.Clear();
            if (!_isSpectator)
            {
                _myHand.AddRange(snap.MyHand);
                SortMyHand();
                _selectedCards.IntersectWith(_myHand);
            }
            _playedHistory.Clear();
            _playedHistory.AddRange(snap.PlayedCardsHistory);

            string modeTag = $"{ModeDisplayName(snap.Mode)} · ";
            string tourLabel = string.IsNullOrEmpty(snap.TournamentStageName) ? "仙门大奖赛" : $"{snap.TournamentStageName}({snap.TournamentStage}/{snap.TournamentTotalStages})";
            string roomTag = !string.IsNullOrEmpty(snap.PuzzleId) ? $"残局 {snap.PuzzleId}"
                : (!string.IsNullOrEmpty(snap.JjCupId) ? $"{snap.JjCupStageLabel} · 赛分{snap.JjCupScore}"
                : (!string.IsNullOrEmpty(snap.RoomCode) ? $"{modeTag}房 {snap.RoomCode}"
                : (!string.IsNullOrEmpty(snap.TournamentId) ? $"{tourLabel} · 桌 #{snap.TableId}" : $"{modeTag}桌 #{snap.TableId}")));
            string capTag = _maxMultiplier > 0 ? $"/封顶×{_maxMultiplier}" : "";
            string specTag = snap.SpectatorCount > 0 ? $"  |  观战 {snap.SpectatorCount}" : "";
            if (_tableMetaText != null)
                _tableMetaText.text = $"{roomTag}  |  底分 {snap.BaseScore}  |  倍 ×{snap.Multiplier}{capTag}{specTag}";
            RefreshModePillBadge();
            if (_spectatorTopBadge != null) _spectatorTopBadge.SetActive(_isSpectator);
            if (_spectatorBanner != null) _spectatorBanner.SetActive(_isSpectator);
            UpdatePotDisplay(snap.PotBeans);

            // Multiplayer room visual theme sharing (any seated owner shares table ambiance with everyone!)
            string nextSharedTheme = snap.SharedTableTheme ?? "";
            string nextSharedOwner = snap.SharedThemeOwner ?? "";
            if (nextSharedTheme != _roomSharedTableTheme || nextSharedOwner != _roomSharedThemeOwner)
            {
                _roomSharedTableTheme = nextSharedTheme;
                _roomSharedThemeOwner = nextSharedOwner;
                RefreshTableBackdrop();
                if (!string.IsNullOrEmpty(_roomSharedTableTheme) && !string.IsNullOrEmpty(_roomSharedThemeOwner) && _roomSharedThemeOwner != _lastAnnouncedSharedOwner)
                {
                    _lastAnnouncedSharedOwner = _roomSharedThemeOwner;
                    string themeName = _roomSharedTableTheme == "theme_cny_fortune" ? "新春招财道场" : "桃花仙苑";
                    ShowToast($"道友 {_roomSharedThemeOwner} 共享了【{themeName}】牌桌主题，全房同享！");
                }
            }

            UpdateSeatLayoutForCapacity();
            RefreshBottomCards(snap.BottomCards.Count > 0 ? snap.BottomCards : null);

            for (int i = 0; i < _seatWidgets.Length; i++)
            {
                if (_seatWidgets[i] == null) continue;
                _seatWidgets[i].Root.SetActive(false);
                if (_seatWidgets[i].OpenHandBadge != null) _seatWidgets[i].OpenHandBadge.enabled = false;
                if (_seatWidgets[i].RankBadge != null) _seatWidgets[i].RankBadge.enabled = false;
                ClearOpenHandZone(_seatWidgets[i]);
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
                string teamTag = "";
                if (_activeMode == RoomMode.Team2V2)
                {
                    bool isMate = !_isSpectator && _mySeat >= 0 && seat.SeatIndex != _mySeat && (seat.SeatIndex % 2) == (_mySeat % 2);
                    teamTag = seat.TeamId == 0 ? (isMate ? "[青龙·队友] " : "[青龙] ") : (isMate ? "[朱雀·队友] " : "[朱雀] ");
                }
                string rankLabel = string.IsNullOrEmpty(seat.RankTitle) ? "" : $"[{seat.RankTitle}] ";
                w.NameText.text = string.IsNullOrEmpty(teamTag) ? $"{rankLabel}{seat.Nickname}" : $"{teamTag}{seat.Nickname}";
                w.BeansText.text = $"豆 {seat.Beans}";
                UpdateSeatCountLabel(w, seat.HandCount);
                if (w.RankBadge != null)
                {
                    Sprite rSp = _art?.GetAtlasSprite(RankTierAtlasIdFromTitle(seat.RankTitle));
                    w.RankBadge.sprite = rSp;
                    w.RankBadge.enabled = rSp != null;
                }
                if (w.OpenHandBadge != null)
                {
                    Sprite ohSp = _art?.GetAtlasSprite("badge-openhand-small");
                    if (ohSp != null) w.OpenHandBadge.sprite = ohSp;
                    w.OpenHandBadge.enabled = seat.OpenHand && ohSp != null;
                }
                string streakLabel = seat.WinStreak >= 2 ? $" · {seat.WinStreak}连胜" : "";
                bool isPartnerVisible = _activeMode == RoomMode.Team2V2 && !seat.OpenHand && seat.OpenHandCards.Count > 0 && seat.SeatIndex != _mySeat;
                string ohStatus = seat.OpenHandMult >= 5 ? "明牌开始 ×5" : (seat.OpenHandMult == 3 ? "明牌抢攻 ×3" : "明牌 ×2");
                w.StatusText.text = (!seat.Online ? "离线托管"
                    : (seat.Trusteeship ? "托管中"
                    : (seat.OpenHand ? ohStatus
                    : (seat.PreOpenHand && _phase == TablePhase.PhaseWaiting ? "已预约明牌×5"
                    : (isPartnerVisible ? "队友手牌可见"
                    : (seat.Ready && _phase == TablePhase.PhaseWaiting ? "已准备" : "")))))) + streakLabel;

                if (seat.OpenHandCards.Count > 0 && seat.SeatIndex != _mySeat)
                {
                    ShowOpenHandCards(w, seat.OpenHandCards);
                }

                if (!_isSpectator && seat.SeatIndex == _mySeat)
                {
                    _myTrusteeship = seat.Trusteeship;
                    _myReady = seat.Ready;
                    _myOpenHand = seat.OpenHand;
                    _myPreOpenHand = seat.PreOpenHand;
                    _myBeans = seat.Beans;
                    if (_trusteeshipBtnText != null) _trusteeshipBtnText.text = _myTrusteeship ? "取消托管" : "托管";
                    if (_readyBtnText != null) _readyBtnText.text = _myReady ? "取消准备" : "准备";
                }
            }
            _highestBid = highest;

            if (_waitingStatusText != null)
                _waitingStatusText.text = $"等待道友入座 ({snap.Seats.Count}/{_requiredSeats}) · {ModeDisplayName(_activeMode)} · 房号 {(string.IsNullOrEmpty(snap.RoomCode) ? snap.TableId.ToString() : snap.RoomCode)}";
            if (_inviteFriendBtn != null)
                _inviteFriendBtn.gameObject.SetActive(!string.IsNullOrEmpty(_activeRoomCode) || snap.TableId > 0);

            RebuildHandCards();
            UpdateTurnRings();
            RefreshActionBars();
            RefreshCardCounter();
        }

        #endregion

        #region Lobby HTTP Feature Modals

        private DdzHttpClient CreateHttp()
        {
            SyncInputsToConfig();
            return new DdzHttpClient(_session.httpBaseUrl);
        }

        private void RefreshLobbyProfile()
        {
            var http = CreateHttp();
            StartCoroutine(http.GetProfile(_playerId, (prof, err) =>
            {
                if (prof != null)
                {
                    _myBeans = prof.Beans;
                    _myGames = prof.Games;
                    _myWins = prof.Wins;
                    if (!string.IsNullOrEmpty(prof.RankTitle)) _myRankTitle = prof.RankTitle;
                    _myRankPoints = prof.RankPoints;
                    _myWinStreak = prof.WinStreak;
                    _permanentAdFree = prof.PermanentAdFree;
                    _journeyDeluxeUnlocked = prof.JourneyDeluxeUnlocked;
                    _journeyXp = prof.JourneyXp;
                    _myTournamentTickets = prof.TournamentTickets;
                    _myMasterPoints = prof.MasterPoints;
                    if (!string.IsNullOrEmpty(prof.EquippedTheme)) _equippedTheme = prof.EquippedTheme;
                    if (!string.IsNullOrEmpty(prof.EquippedCardBack)) _equippedCardBack = prof.EquippedCardBack;
                    _equippedFxSkin = prof.EquippedFxSkin ?? "";
                    _equippedShareCard = prof.EquippedShareCard ?? "";
                    if (!string.IsNullOrEmpty(prof.ActiveJourneyPassId)) _activeJourneyPassId = prof.ActiveJourneyPassId;
                    if (prof.WeeklyRolloverBeanCap > 0) _weeklyRolloverCap = prof.WeeklyRolloverBeanCap;
                    _weeklyRolloverEarned = prof.WeeklyRolloverBeansEarned;
                    _celebrationBag.Clear();
                    if (prof.CelebrationBag != null)
                        foreach (var kv in prof.CelebrationBag) _celebrationBag[kv.Key] = kv.Value;
                    if (!string.IsNullOrEmpty(prof.CharacterId)) _characterId = prof.CharacterId;
                    if (!string.IsNullOrEmpty(prof.CostumeId)) _costumeId = prof.CostumeId;
                    _lobbyHeroRig?.SetActor(_characterId, _costumeId);
                    RefreshThemeAndCardBacks();
                }
                UpdateProfileBarText();
            }));
            StartCoroutine(http.GetTiersFull((tr, terr) =>
            {
                if (tr != null && tr.WeeklyFeaturedTierId > 0)
                {
                    _weeklyFeaturedTierId = tr.WeeklyFeaturedTierId;
                    if (_weeklyFeaturedTierLabel != null && tr.PublicPools != null)
                    {
                        foreach (var pool in tr.PublicPools)
                        {
                            if (pool.IsWeeklyFeatured)
                            {
                                _weeklyFeaturedTierLabel.text = $"{pool.Title}\n每周自动轮换";
                                break;
                            }
                        }
                    }
                }
            }));
        }

        private static string RankTierAtlasIdFromTitle(string rankTitle)
        {
            switch (rankTitle)
            {
                case "筑基境": return "rank-tier-2";
                case "金丹境": return "rank-tier-3";
                case "元婴境": return "rank-tier-4";
                case "化神境": return "rank-tier-5";
                case "炼虚境": return "rank-tier-6";
                case "渡劫境": return "rank-tier-7";
                case "大乘仙尊": return "rank-tier-8";
                default: return "rank-tier-1";
            }
        }

        private void UpdateProfileBarText()
        {
            string streakTxt = _myWinStreak >= 2 ? $" | {_myWinStreak}连胜" : "";
            string tourTxt = (_myTournamentTickets > 0 || _myMasterPoints > 0) ? $" | 奖券:{_myTournamentTickets} 大师分:{_myMasterPoints}" : "";
            if (_profileBarText != null)
                _profileBarText.text = $"{_nickname}【{_myRankTitle}】| 豆:{_myBeans}{tourTxt} | {_myWins}胜/{_myGames}局{streakTxt}";
            if (_lobbyRankBadgeImg != null)
            {
                Sprite rSp = _art?.GetAtlasSprite(RankTierAtlasIdFromTitle(_myRankTitle));
                _lobbyRankBadgeImg.sprite = rSp;
                _lobbyRankBadgeImg.enabled = rSp != null;
            }
            if (_reliefBtn != null)
                _reliefBtn.gameObject.SetActive(_myBeans < 1000);
            if (_voluntaryAdBtn != null)
            {
                bool showAdBtn = _platform != null && _platform.SupportsVoluntaryRewardedAd;
                _voluntaryAdBtn.gameObject.SetActive(showAdBtn);
                if (showAdBtn && _voluntaryAdBtnText != null)
                    _voluntaryAdBtnText.text = _permanentAdFree ? "免广瞬领+600" : "自愿激励+600";
            }
        }

        private void TriggerVoluntaryRewardedBonus()
        {
            _sfx.Play(DdzSfx.Click);
            if (_permanentAdFree)
            {
                StartCoroutine(CreateHttp().ClaimVoluntaryRewardedBonus(_playerId, "lobby_voluntary", adCompleted: false, (resp, err) =>
                {
                    if (resp != null && resp.Ok)
                    {
                        if (resp.Profile != null) { _myBeans = resp.Profile.Beans; UpdateProfileBarText(); }
                        _sfx.Play(DdzSfx.Win);
                        _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero, 320f);
                        ShowToast($"永久免广告特权生效！已跳过广告直接领取 +{resp.RewardBeans} 欢乐豆");
                    }
                    else ShowToast(resp?.Err ?? err ?? "领取失败");
                }));
                return;
            }
            if (_platform == null || !_platform.SupportsVoluntaryRewardedAd)
            {
                ShowToast("PC/主机买断端零广告，纯净畅玩！");
                return;
            }
            _platform.ShowRewardedAd("lobby_voluntary", completed =>
            {
                if (!completed) { ShowToast("未完成自愿激励视频，未发放奖励"); return; }
                StartCoroutine(CreateHttp().ClaimVoluntaryRewardedBonus(_playerId, "lobby_voluntary", adCompleted: true, (resp, err) =>
                {
                    if (resp != null && resp.Ok)
                    {
                        if (resp.Profile != null) { _myBeans = resp.Profile.Beans; UpdateProfileBarText(); }
                        _sfx.Play(DdzSfx.Win);
                        _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero, 320f);
                        ShowToast($"感谢支持！已领取自愿激励奖励 +{resp.RewardBeans} 欢乐豆");
                    }
                    else ShowToast(resp?.Err ?? err ?? "领取失败");
                }));
            });
        }

        private void TriggerFairProductCheckout(string productId, string displayName, int priceCents, Action onSuccess, string chosenOption = "")
        {
            if (_platform == null) { ShowToast("平台渠道未初始化"); return; }
            if (!_platform.AllowInAppPurchase)
            {
                ShowToast("当前国内无版号小游戏渠道已合规关闭内购，请通过游历/奖券免费获取外观");
                return;
            }
            _platform.PurchaseProductAsync(productId, displayName, priceCents, (ok, token, msg) =>
            {
                if (!ok) { ShowToast(msg ?? "已取消直购"); return; }
                StartCoroutine(CreateHttp().UnlockPlatformProduct(_playerId, productId, _platform.Channel.ToString(), token, (resp, err) =>
                {
                    if (resp != null && resp.Ok)
                    {
                        _sfx.Play(DdzSfx.Win);
                        _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero, 360f);
                        if (resp.Profile != null)
                        {
                            _myBeans = resp.Profile.Beans;
                            _permanentAdFree = resp.Profile.PermanentAdFree;
                            _journeyDeluxeUnlocked = resp.Profile.JourneyDeluxeUnlocked;
                            if (!string.IsNullOrEmpty(resp.Profile.EquippedTheme)) _equippedTheme = resp.Profile.EquippedTheme;
                            if (!string.IsNullOrEmpty(resp.Profile.EquippedCardBack)) _equippedCardBack = resp.Profile.EquippedCardBack;
                            _equippedFxSkin = resp.Profile.EquippedFxSkin ?? "";
                            _equippedShareCard = resp.Profile.EquippedShareCard ?? "";
                            if (!string.IsNullOrEmpty(resp.Profile.CostumeId)) _costumeId = resp.Profile.CostumeId;
                            _celebrationBag.Clear();
                            if (resp.Profile.CelebrationBag != null)
                                foreach (var kv in resp.Profile.CelebrationBag) _celebrationBag[kv.Key] = kv.Value;
                            _lobbyHeroRig?.SetActor(_characterId, _costumeId);
                            RefreshThemeAndCardBacks();
                            UpdateProfileBarText();
                        }
                        ShowToast($"解锁成功：{displayName}（0数值纯外观/良心特权）！");
                        onSuccess?.Invoke();
                    }
                    else ShowToast(resp?.Err ?? err ?? "服务端校验失败");
                }, chosenOption));
            });
        }

        private void OpenJourneyPassModal()
        {
            OpenFeatureModal("道途游历书架（多卷永不过期 · 先玩后买绝不清零）", "正在读取游历书架进度...", "icon-journey-pass");
            StartCoroutine(CreateHttp().GetJourneyPass(_playerId, (resp, err) =>
            {
                ClearFeatureRows();
                if (!string.IsNullOrEmpty(err) || resp?.Journey == null)
                {
                    _featureModalFooter.text = $"读取失败：{err}";
                    return;
                }
                var jp = resp.Journey;
                _journeyXp = jp.Xp;
                _journeyDeluxeUnlocked = jp.DeluxeUnlocked;
                if (!string.IsNullOrEmpty(jp.ActivePassId)) _activeJourneyPassId = jp.ActivePassId;
                bool allowIap = _platform == null || _platform.AllowInAppPurchase;
                float y = 0.90f;

                // Row 0: Evergreen Bookshelf Volume Switcher (0-cost instant switch across all permanent volumes!)
                if (jp.Bookshelf != null && jp.Bookshelf.Count > 1)
                {
                    int curIdx = 0;
                    for (int bi = 0; bi < jp.Bookshelf.Count; bi++)
                        if (jp.Bookshelf[bi].PassId == jp.PassId) { curIdx = bi; break; }
                    var nextVol = jp.Bookshelf[(curIdx + 1) % jp.Bookshelf.Count];
                    AddModalRow($"当前研读【{curIdx + 1}/{jp.Bookshelf.Count}】{jp.Title}（{jp.Xp}/{Mathf.Max(1, jp.MaxXp)} XP）", $"切→{nextVol.ThemeTag}", true, () =>
                    {
                        StartCoroutine(CreateHttp().SelectJourneyPass(_playerId, nextVol.PassId, (sr, serr) =>
                        {
                            if (sr != null && sr.Ok) { ShowToast($"已切换在研手记：{nextVol.Title}（进度永久保留）"); OpenJourneyPassModal(); }
                            else ShowToast(sr?.Err ?? serr ?? "切换失败");
                        }));
                    }, y, "icon-journey-pass");
                    y -= 0.128f;
                }

                if (!jp.DeluxeUnlocked && allowIap)
                {
                    string prodId = string.IsNullOrEmpty(jp.ProductId) ? "pass_journey_deluxe" : jp.ProductId;
                    AddModalRow($"Lv.{jp.Level}（{jp.Xp} XP）· 支持先打满再补票，解锁后永不过期", $"¥{jp.DeluxePriceCents / 100f:0.##} 解锁本卷典藏", true, () =>
                    {
                        TriggerFairProductCheckout(prodId, jp.Title, jp.DeluxePriceCents, OpenJourneyPassModal);
                    }, y, "icon-journey-pass");
                    y -= 0.128f;
                }
                else
                {
                    string statusDesc = jp.DeluxeUnlocked ? "已永久解锁本卷典藏轨（0数值纯外观）" : "免费轨全开放（合规期已隐藏直购）";
                    AddModalRow($"Lv.{jp.Level}（{jp.Xp} XP）· {statusDesc}", jp.DeluxeUnlocked ? "永久生效" : "免费畅领", false, null, y, "icon-journey-pass");
                    y -= 0.128f;
                }

                int shown = Math.Min(5, jp.Milestones.Count);
                for (int i = 0; i < shown; i++)
                {
                    var m = jp.Milestones[i];
                    int tier = m.Tier;
                    string passId = jp.PassId;
                    string track = m.CanClaimFree ? "free" : (m.CanClaimDeluxe ? "deluxe" : "");
                    string btnText = m.CanClaimFree ? "领免费礼" : (m.CanClaimDeluxe ? "领典藏礼" : (!m.Unlocked ? $"{jp.Xp}/{m.RequiredXp}XP" : (m.DeluxeClaimed ? "全已领" : (allowIap ? "需典藏轨" : "免费已领"))));
                    bool clickable = !string.IsNullOrEmpty(track);
                    AddModalRow($"Lv.{m.Tier}({m.RequiredXp}XP)  免费:{m.FreeLabel}  |  典藏:{m.DeluxeLabel}", btnText, clickable, () =>
                    {
                        StartCoroutine(CreateHttp().ClaimJourneyMilestone(_playerId, tier, track, (cr, cerr) =>
                        {
                            if (cr != null && cr.Ok)
                            {
                                _sfx.Play(DdzSfx.Win);
                                _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero, 340f);
                                if (cr.Profile != null) { _myBeans = cr.Profile.Beans; UpdateProfileBarText(); }
                                string extra = string.IsNullOrEmpty(cr.GrantedItem) ? "" : $" + {cr.GrantedItem}";
                                ShowToast($"领取游历 Lv.{tier} 奖励：+{cr.RewardBeans}豆{extra}");
                                OpenJourneyPassModal();
                            }
                            else ShowToast(cr?.Err ?? cerr ?? "领取失败");
                        }, passId));
                    }, y);
                    y -= 0.128f;
                }
                _featureModalFooter.text = "永不绝版书架制：同时仅1卷积点、满卷自动顺延、永不赛季清零，什么时候回来都能接着领！";
            }));
        }

        private void TriggerDailySignIn()
        {
            _sfx.Play(DdzSfx.Click);
            StartCoroutine(CreateHttp().ClaimSignIn(_playerId, (resp, err) =>
            {
                if (!string.IsNullOrEmpty(err) || resp == null) { ShowToast(err ?? "签到失败"); return; }
                if (resp.Profile != null) { _myBeans = resp.Profile.Beans; UpdateProfileBarText(); }
                if (resp.Ok)
                {
                    _sfx.Play(DdzSfx.Win);
                    _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero, 340f);
                    ShowToast($"第 {resp.Streak} 天道观签到成功！获得 +{resp.RewardBeans} 欢乐豆");
                }
                else ShowToast(resp.Err ?? "今日已签到");
            }));
        }

        private void OpenReliefModal()
        {
            OpenFeatureModal("道观补豆 · 破产救济", "欢乐豆低于 1000 时，每日可免费领取道观补豆继续畅玩。", "icon-relief-beans");
            ClearFeatureRows();
            AddModalRow($"当前欢乐豆：{_myBeans}  |  每次补发 +2000 欢乐豆", "立即领取 +2000豆", true, () =>
            {
                TriggerReliefBeans();
                if (_featureModal != null) _featureModal.SetActive(false);
            }, 0.36f);
        }

        private void TriggerReliefBeans()
        {
            _sfx.Play(DdzSfx.Click);
            StartCoroutine(CreateHttp().ClaimRelief(_playerId, (resp, err) =>
            {
                if (!string.IsNullOrEmpty(err) || resp == null) { ShowToast(err ?? "领取失败"); return; }
                if (resp.Profile != null) { _myBeans = resp.Profile.Beans; UpdateProfileBarText(); }
                if (resp.Ok)
                {
                    _sfx.Play(DdzSfx.Win);
                    _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero, 340f);
                    ShowToast($"已领取道观救济金 +{resp.GrantBeans} 豆（今日剩余 {resp.RemainingToday} 次）");
                }
                else ShowToast(resp.Err ?? "暂不满足救济条件");
            }));
        }

        private void OpenTasksModal()
        {
            OpenFeatureModal("周游历里程碑（3周滚存蓄水池 · 绝不上班打卡）", "正在读取本周滚存进度...");
            StartCoroutine(CreateHttp().GetTasks(_playerId, (tasks, err) =>
            {
                ClearFeatureRows();
                if (!string.IsNullOrEmpty(err) || tasks == null)
                {
                    _featureModalFooter.text = $"读取失败：{err}";
                    return;
                }
                float y = 0.84f;
                foreach (var t in tasks)
                {
                    string tid = t.TaskId;
                    string status = t.Claimed ? "已领取" : (t.CanClaim ? $"领取 +{t.RewardBeans}豆" : $"{t.Progress}/{t.Target}");
                    AddModalRow($"{t.Title}  （奖励 {t.RewardBeans} 豆）", status, t.CanClaim, () =>
                    {
                        StartCoroutine(CreateHttp().ClaimTask(_playerId, tid, (cr, cerr) =>
                        {
                            if (cr != null && cr.Ok)
                            {
                                _sfx.Play(DdzSfx.Win);
                                _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero);
                                if (cr.Profile != null)
                                {
                                    _myBeans = cr.Profile.Beans;
                                    _weeklyRolloverCap = cr.Profile.WeeklyRolloverBeanCap;
                                    _weeklyRolloverEarned = cr.Profile.WeeklyRolloverBeansEarned;
                                    UpdateProfileBarText();
                                }
                                ShowToast($"周游历里程碑领奖 +{cr.RewardBeans} 欢乐豆！");
                                OpenTasksModal();
                            }
                            else ShowToast(cr?.Err ?? cerr ?? "领取失败");
                        }));
                    }, y);
                    y -= 0.19f;
                }
                _featureModalFooter.text = $"反上班承诺：零日清打卡！未领额度自动滚存至多3周（当前蓄水池已领 {_weeklyRolloverEarned}/{_weeklyRolloverCap} 豆）。";
            }));
        }

        private void OpenShopWardrobeModal()
        {
            bool isBuyoutTier = _platform != null && _platform.MonetizationTier == PlatformMonetizationTier.BuyoutPlusDlc;
            bool allowIap = _platform == null || _platform.AllowInAppPurchase;
            string[] tabLabels = { "排面精选", "牌背与王炸特效", "共享主题与喜气", "节庆礼盒", "套装8.5折补齐" };
            string[] tabKeys = { "all", "showcase", "room_shared", "festival", "series" };
            _shopTabIdx = Mathf.Clamp(_shopTabIdx, 0, tabKeys.Length - 1);
            string curTab = tabKeys[_shopTabIdx];
            string nextLabel = tabLabels[(_shopTabIdx + 1) % tabLabels.Length];

            string tierHint = !allowIap
                ? "无版号小游戏合规模式 · 已物理关闭内购（可用豆/奖券/免费试穿）"
                : (isBuyoutTier ? "PC/主机买断端 · 纯外观直购 + 内容扩展 DLC（零广告）" : "小游戏/移动端 · 纯外观直购 + 永久免广告特权卡（绝无强制插屏）");
            OpenFeatureModal($"良心纯外观衣柜 & 牌桌排面（{tabLabels[_shopTabIdx]} · 0数值）", "正在读取全平台明码标价外观清单...");

            if (curTab == "series")
            {
                StartCoroutine(CreateHttp().GetSeriesBundles(_playerId, (sresp, serr) =>
                {
                    ClearFeatureRows();
                    AddModalRow($"当前分类：【{tabLabels[_shopTabIdx]}】 · Steam 式缺几件补几件 8.5 折", $"切→{nextLabel}", true, () =>
                    {
                        _shopTabIdx = (_shopTabIdx + 1) % tabLabels.Length;
                        OpenShopWardrobeModal();
                    }, 0.89f);
                    if (sresp?.Series == null) { _featureModalFooter.text = $"读取套装失败：{serr}"; return; }
                    float sy = 0.72f;
                    foreach (var sb in sresp.Series)
                    {
                        var cap = sb;
                        string bTxt = cap.Completed ? "已全部集齐" : (!allowIap ? "合规期隐藏直购" : $"¥{cap.DiscountPriceCents / 100f:0.##}(原¥{cap.OriginalPriceCents / 100f:0.##})");
                        bool canBuy = !cap.Completed && allowIap;
                        AddModalRow($"{cap.Name}（{cap.OwnedCount}/{cap.TotalCount}）— {cap.Description}", bTxt, canBuy, () =>
                        {
                            _platform.PurchaseProductAsync(cap.SeriesId, cap.Name, cap.DiscountPriceCents, (ok, token, msg) =>
                            {
                                if (!ok) { ShowToast(msg ?? "已取消"); return; }
                                StartCoroutine(CreateHttp().BuySeriesBundle(_playerId, cap.SeriesId, cap.MissingIds, cap.DiscountPriceCents, _platform.Channel.ToString(), token, (br, berr) =>
                                {
                                    if (br != null && br.Ok) { _sfx.Play(DdzSfx.Win); ShowToast($"8.5折补齐套装成功：{cap.Name}！"); OpenShopWardrobeModal(); }
                                    else ShowToast(br?.Err ?? berr ?? "补齐失败");
                                }));
                            });
                        }, sy);
                        sy -= 0.18f;
                    }
                    _featureModalFooter.text = $"{tierHint} | 当前欢乐豆：{_myBeans}";
                }));
                return;
            }

            StartCoroutine(CreateHttp().GetShop(_playerId, (items, err) =>
            {
                ClearFeatureRows();
                float y = 0.90f;
                AddModalRow($"当前分类：【{tabLabels[_shopTabIdx]}】 · 角色/牌背/特效支持免费试穿 3 局", $"切→{nextLabel}", true, () =>
                {
                    _shopTabIdx = (_shopTabIdx + 1) % tabLabels.Length;
                    OpenShopWardrobeModal();
                }, y);
                y -= 0.132f;

                if (items == null)
                {
                    _featureModalFooter.text = $"商城暂不可用：{err}";
                    return;
                }

                var featured = new List<ShopItemDto>();
                foreach (var it in items)
                {
                    if (isBuyoutTier && it.PlatformScope == "minigame_mobile") continue;
                    if (!isBuyoutTier && it.PlatformScope == "pc_console") continue;
                    bool isDirectCash = it.PriceBeans == 0 && it.PriceCents > 0;
                    if (!allowIap && isDirectCash && it.PriceTickets <= 0) continue;
                    if (curTab == "showcase" && it.Kind != "card_back" && it.Kind != "fx_skin" && it.Kind != "share_card") continue;
                    if (curTab == "room_shared" && it.Kind != "theme" && it.Kind != "room_bundle" && it.Kind != "celebration") continue;
                    if (curTab == "festival" && it.Kind != "festival" && it.Kind != "dlc") continue;
                    if (curTab == "all" && it.Kind != "card_back" && it.Kind != "fx_skin" && it.Kind != "room_bundle" && it.Kind != "perk" && it.Kind != "dlc" && it.Kind != "theme") continue;
                    featured.Add(it);
                }

                int shown = Math.Min(5, featured.Count);
                for (int i = 0; i < shown; i++)
                {
                    var captured = featured[i];
                    bool isDirectCash = captured.PriceBeans == 0 && captured.PriceCents > 0;
                    bool isEquipped = (captured.Kind == "costume" && _costumeId == captured.TargetId) ||
                                      (captured.Kind == "theme" && _equippedTheme == captured.TargetId) ||
                                      (captured.Kind == "card_back" && _equippedCardBack == captured.TargetId) ||
                                      (captured.Kind == "fx_skin" && _equippedFxSkin == captured.TargetId) ||
                                      (captured.Kind == "share_card" && _equippedShareCard == captured.TargetId);
                    string btnLabel;
                    bool clickable;
                    if (captured.Kind == "celebration")
                    {
                        btnLabel = allowIap ? $"¥{captured.PriceCents / 100f:0.##}(余{captured.OwnedCount})" : $"背包余{captured.OwnedCount}";
                        clickable = allowIap;
                    }
                    else if (captured.Owned)
                    {
                        if (captured.Kind == "perk" || captured.Kind == "dlc" || captured.Kind == "pass" || captured.Kind == "room_bundle" || captured.Kind == "festival")
                        {
                            btnLabel = "已永久拥有";
                            clickable = false;
                        }
                        else
                        {
                            btnLabel = isEquipped ? "已装备" : (captured.SharesInRoom ? "装备共享" : "穿戴");
                            clickable = !isEquipped;
                        }
                    }
                    else
                    {
                        bool canFreeTicketRedeem = captured.PriceTickets > 0 && _myTournamentTickets >= captured.PriceTickets;
                        bool canFreeTrial = captured.TrialRounds > 0 && captured.TrialRemaining <= 0 && isDirectCash && !allowIap;
                        if (canFreeTrial)
                            btnLabel = "免费试穿3局";
                        else if (canFreeTicketRedeem)
                            btnLabel = $"{captured.PriceTickets}奖券免费兑";
                        else if (isDirectCash)
                            btnLabel = captured.TrialRounds > 0 && captured.TrialRemaining <= 0
                                ? $"试3局/¥{captured.PriceCents / 100f:0.##}"
                                : $"¥{captured.PriceCents / 100f:0.##} 直购";
                        else
                            btnLabel = $"{captured.PriceBeans}豆兑换";
                        clickable = true;
                    }
                    string origTag = captured.OriginalPriceCents > captured.PriceCents ? $"（原¥{captured.OriginalPriceCents / 100f:0.##}）" : "";
                    string trialTag = captured.TrialRemaining > 0 ? $" [试穿余{captured.TrialRemaining}局]" : "";
                    string leadIcon = captured.ItemId == "perk_ad_free" ? "icon-ad-free-card"
                        : (captured.ItemId == "pass_journey_deluxe" ? "icon-journey-pass"
                        : (!captured.Owned && captured.PriceTickets > 0 && _myTournamentTickets >= captured.PriceTickets ? "icon-tournament-ticket" : null));
                    AddModalRow($"{captured.Name}{origTag}{trialTag} — {captured.Description}", btnLabel, clickable, () =>
                    {
                        if (captured.Owned)
                        {
                            StartCoroutine(CreateHttp().EquipCosmetic(_playerId, captured.Kind, captured.TargetId, (er, eerr) =>
                            {
                                if (er != null && er.Ok)
                                {
                                    if (captured.Kind == "costume") { _characterId = "daotong"; _costumeId = captured.TargetId; _lobbyHeroRig.SetActor(_characterId, _costumeId); }
                                    else if (captured.Kind == "theme") { _equippedTheme = captured.TargetId; _cnyTheme = captured.TargetId == "theme_cny_fortune"; _peachTable = captured.TargetId == "theme_peach_garden"; RefreshThemeAndCardBacks(); }
                                    else if (captured.Kind == "card_back") { _equippedCardBack = captured.TargetId; RefreshThemeAndCardBacks(); }
                                    else if (captured.Kind == "fx_skin") { _equippedFxSkin = captured.TargetId; }
                                    else if (captured.Kind == "share_card") { _equippedShareCard = captured.TargetId; }
                                    SaveCosmeticPrefs();
                                    ShowToast($"已装备：{captured.Name}");
                                    OpenShopWardrobeModal();
                                }
                                else ShowToast(er?.Err ?? eerr ?? "装备失败");
                            }));
                        }
                        else if (captured.PriceTickets > 0 && _myTournamentTickets >= captured.PriceTickets)
                        {
                            StartCoroutine(CreateHttp().RedeemShopWithTickets(_playerId, captured.ItemId, (br, berr) =>
                            {
                                if (br != null && br.Ok)
                                {
                                    _sfx.Play(DdzSfx.Win);
                                    _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero);
                                    if (br.Profile != null) { _myBeans = br.Profile.Beans; _myTournamentTickets = br.Profile.TournamentTickets; UpdateProfileBarText(); }
                                    ShowToast($"仙门奖券免费兑换成功：{captured.Name}！");
                                    OpenShopWardrobeModal();
                                }
                                else ShowToast(br?.Err ?? berr ?? "奖券兑换失败");
                            }));
                        }
                        else if (isDirectCash && captured.TrialRounds > 0 && captured.TrialRemaining <= 0 && !allowIap)
                        {
                            StartCoroutine(CreateHttp().StartCosmeticTrial(_playerId, captured.ItemId, false, false, (tr, terr) =>
                            {
                                if (tr != null && tr.Ok) { ShowToast($"已开启【{captured.Name}】免费试穿 {tr.TrialRounds} 局！"); OpenShopWardrobeModal(); }
                                else ShowToast(tr?.Err ?? terr ?? "试穿不可用");
                            }));
                        }
                        else if (isDirectCash)
                        {
                            if (captured.GrantMode == "choose_one" && captured.ChoiceOptions != null && captured.ChoiceOptions.Count > 0)
                            {
                                TriggerFairProductCheckout(captured.ItemId, captured.Name, captured.PriceCents, OpenShopWardrobeModal, captured.ChoiceOptions[0]);
                            }
                            else
                            {
                                TriggerFairProductCheckout(captured.ItemId, captured.Name, captured.PriceCents, OpenShopWardrobeModal);
                            }
                        }
                        else
                        {
                            StartCoroutine(CreateHttp().BuyShopItem(_playerId, captured.ItemId, (br, berr) =>
                            {
                                if (br != null && br.Ok)
                                {
                                    _sfx.Play(DdzSfx.Win);
                                    _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero);
                                    if (br.Profile != null) { _myBeans = br.Profile.Beans; UpdateProfileBarText(); }
                                    ShowToast($"兑换并装备成功：{captured.Name}！");
                                    OpenShopWardrobeModal();
                                }
                                else ShowToast(br?.Err ?? berr ?? "兑换失败");
                            }));
                        }
                    }, y, leadIcon);
                    y -= 0.145f;
                }
                _featureModalFooter.text = $"{tierHint} | 当前欢乐豆：{_myBeans}";
            }));
        }

        private void OpenPuzzlesModal()
        {
            OpenFeatureModal("道门残局塔（20 关精选残局 · 免费无限悔牌）", "正在读取 20 关残局塔...", "icon-puzzle-tower");
            StartCoroutine(CreateHttp().GetPuzzles(_playerId, (resp, err) =>
            {
                ClearFeatureRows();
                if (!string.IsNullOrEmpty(err) || resp?.Puzzles == null)
                {
                    _featureModalFooter.text = $"读取残局失败：{err}";
                    return;
                }
                int total = resp.Puzzles.Count;
                int cleared = 0;
                foreach (var p in resp.Puzzles) if (p.Cleared) cleared++;
                int totalPages = Mathf.Max(1, (total + 4) / 5);
                _puzzlePageIdx = Mathf.Clamp(_puzzlePageIdx, 0, totalPages - 1);
                string[] tierTabs = { "初窥(1-5)", "精妙(6-10)", "宗师(11-15)", "仙尊(16-20)" };
                string curTab = _puzzlePageIdx < tierTabs.Length ? tierTabs[_puzzlePageIdx] : $"第{_puzzlePageIdx + 1}页";
                string nextTab = ((_puzzlePageIdx + 1) % totalPages) < tierTabs.Length ? tierTabs[(_puzzlePageIdx + 1) % totalPages] : "下一页";

                AddModalRow($"当前阶梯：【{curTab}】 · 已通关 {cleared}/{total} 关 · 局内支持免费无限「悔牌一步」", $"切换→{nextTab}", true, () =>
                {
                    _puzzlePageIdx = (_puzzlePageIdx + 1) % totalPages;
                    OpenPuzzlesModal();
                }, 0.90f, "icon-puzzle-tower");

                int start = _puzzlePageIdx * 5;
                int end = Math.Min(total, start + 5);
                float y = 0.74f;
                for (int i = start; i < end; i++)
                {
                    var pz = resp.Puzzles[i];
                    string pid = pz.PuzzleId;
                    string tag = pz.Cleared ? "已通关 · 重玩" : $"挑战 (+{pz.RewardBeans}豆)";
                    AddModalRow($"{pz.Title}（★×{pz.Difficulty}）— {pz.Description}", tag, true, () =>
                    {
                        SyncInputsToConfig();
                        _session.StartPuzzleAndConnect(_playerId, _nickname, pid, _characterId, _costumeId);
                    }, y);
                    y -= 0.145f;
                }
                _featureModalFooter.text = $"20 关道门残局塔（零体力锁 / 免费无限悔牌 / 首通发豆）· 已通关 {cleared}/{total}";
            }));
        }

        private void OpenJJCupModal()
        {
            OpenFeatureModal("JJ 斗地主 · 打立出局 + 定局3副决赛（满人即开）", "正在读取 JJ 公平锦标赛榜...", "icon-jj-swiss-cup");
            StartCoroutine(CreateHttp().GetJJCupState(_playerId, (resp, err) =>
            {
                ClearFeatureRows();
                if (!string.IsNullOrEmpty(err) || resp?.Cups == null)
                {
                    _featureModalFooter.text = $"读取 JJ 赛失败：{err}";
                    return;
                }
                float y = 0.89f;
                if (resp.ActiveRun != null && resp.ActiveRun.CanContinue && !resp.ActiveRun.Finished)
                {
                    var r = resp.ActiveRun;
                    string cutTxt = r.CutLine > 0 ? $" · 淘汰线{r.CutLine}" : "";
                    AddModalRow($"【进行中】{r.CupName} · {r.StageLabel} · 赛分{r.PlayerScore}（第{r.PlayerRank}名{cutTxt}）", "继续下一副", true, () =>
                    {
                        SyncInputsToConfig();
                        _session.NextJJCupHandAndConnect(_playerId, _nickname, _characterId, _costumeId);
                    }, y, "icon-jj-swiss-cup");
                    y -= 0.145f;

                    // Show top 3 live bracket standings!
                    int topN = Math.Min(3, r.Standings.Count);
                    var sb = new StringBuilder("实时积分榜：");
                    for (int i = 0; i < topN; i++)
                    {
                        var c = r.Standings[i];
                        if (i > 0) sb.Append("  |  ");
                        sb.Append($"#{c.Rank} {c.Nickname}({c.Score}分{(c.Alive ? "" : "·淘汰")})");
                    }
                    AddModalRow(sb.ToString(), "返回大奖赛", true, OpenTournamentsModal, y);
                    y -= 0.145f;
                }

                foreach (var cup in resp.Cups)
                {
                    string cid = cup.Id;
                    string fee = cup.EntryFee > 0 ? $"报名{cup.EntryFee}豆" : "0豆免费";
                    AddModalRow($"{cup.Name} — {cup.Subtitle}", $"{fee}·秒开", true, () =>
                    {
                        SyncInputsToConfig();
                        _session.JoinJJCupAndConnect(_playerId, _nickname, cid, _characterId, _costumeId);
                    }, y, "icon-jj-swiss-cup");
                    y -= 0.155f;
                }

                if (resp.Champions != null && resp.Champions.Count > 0 && y >= 0.16f)
                {
                    var ch = resp.Champions[0];
                    AddModalRow($"最新 JJ 冠军：【{ch.CupName}】{ch.WinnerNickname}（{ch.FinalScore}分）夺得 +{ch.RewardBeans}豆 +{ch.RewardTickets}奖券！", "JJ荣耀", false, null, y, "rank");
                }
                else if (y >= 0.16f)
                {
                    AddModalRow("满人即开不逼定点打卡 · 初赛打立出局 → 3强定局3副轮庄决胜！", "返回大奖赛", true, OpenTournamentsModal, y);
                }
                _featureModalFooter.text = $"JJ 公平竞技：0 数值加成 · 靠算牌赢大师分({_myMasterPoints})与仙门奖券({_myTournamentTickets})！";
            }));
        }

        private void OpenTournamentsModal()
        {
            OpenFeatureModal("仙门大奖赛 · JJ打立出局赛 & 多轮翻倍晋级", "正在读取赛场与晋级进度...", "tournament");
            StartCoroutine(CreateHttp().GetTournaments((resp, err) =>
            {
                ClearFeatureRows();
                if (!string.IsNullOrEmpty(err) || resp?.Tournaments == null)
                {
                    _featureModalFooter.text = $"读取大奖赛失败：{err}";
                    return;
                }
                float y = 0.90f;
                // Row 1: Dedicated JJ Sit & Go Cut-Line + 3-Hand Fixed Finals Cup Hub!
                AddModalRow("【JJ 斗地主招牌】6人/9人打立出局赛 → 3强定局3副轮庄决赛（满人即开 · 0等待）", "进入JJ赛场", true, OpenJJCupModal, y, "icon-jj-swiss-cup");
                y -= 0.140f;

                if (resp.ActiveRun != null && resp.ActiveRun.CanAdvance)
                {
                    var run = resp.ActiveRun;
                    AddModalRow($"【待晋级】{run.TournamentName} {run.StageName}已过关 · 已锁定 +{run.PendingBeans}豆 +{run.PendingTickets}奖券", $"晋级下轮(×{run.NextStageMult}!)", true, () =>
                    {
                        SyncInputsToConfig();
                        _session.AdvanceTournamentAndConnect(_playerId, _nickname, _characterId, _costumeId);
                    }, y, "icon-tournament-ticket");
                    y -= 0.140f;
                    AddModalRow($"也可立即落袋带走 +{run.PendingBeans}豆 +{run.PendingTickets}仙门奖券 +{run.PendingMasterPts}大师分", "见好就收", true, () =>
                    {
                        TriggerTournamentCashout(returnToLobby: false);
                    }, y, "icon-tournament-ticket");
                    y -= 0.140f;
                }

                int maxShown = resp.ActiveRun != null && resp.ActiveRun.CanAdvance ? 2 : 4;
                int shown = Math.Min(maxShown, resp.Tournaments.Count);
                for (int i = 0; i < shown; i++)
                {
                    var td = resp.Tournaments[i];
                    string tid = td.Id;
                    string feeTxt = td.EntryFee > 0 ? $"报名{td.EntryFee}豆" : "免费报名";
                    string ic = td.IsChallengeMode ? "icon-tournament-ticket" : "tournament";
                    AddModalRow($"{td.Name} — {td.Subtitle}", $"{feeTxt}·开赛", true, () =>
                    {
                        SyncInputsToConfig();
                        _session.JoinTournamentAndConnect(_playerId, _nickname, tid, _characterId, _costumeId);
                    }, y, ic);
                    y -= 0.145f;
                }
                _featureModalFooter.text = $"当前仙门奖券：{_myTournamentTickets}（可免费兑换商城外观） | 大师分：{_myMasterPoints} · JJ定局赛 & 多轮翻倍赛全开！";
            }, _playerId));
        }

        private void TriggerTournamentCashout(bool returnToLobby)
        {
            _sfx.Play(DdzSfx.Click);
            StartCoroutine(CreateHttp().CashoutTournament(_playerId, (resp, err) =>
            {
                if (resp != null && resp.Ok)
                {
                    _sfx.Play(DdzSfx.Win);
                    _settleCanAdvance = false;
                    if (resp.Profile != null)
                    {
                        _myBeans = resp.Profile.Beans;
                        _myTournamentTickets = resp.Profile.TournamentTickets;
                        _myMasterPoints = resp.Profile.MasterPoints;
                        UpdateProfileBarText();
                    }
                    if (returnToLobby)
                    {
                        if (_settleModal != null) _settleModal.SetActive(false);
                        _session.SendLeaveTable();
                        _session.Disconnect(notify: false);
                        ShowLayer(loading: false, lobby: true, table: false);
                        _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero, 360f);
                        RefreshLobbyProfile();
                    }
                    else
                    {
                        _lobbyFxPlayer?.PlayFx("reward-sparkle", Vector2.zero, 360f);
                        OpenTournamentsModal();
                    }
                    ShowToast($"见好就收！落袋 +{resp.RewardBeans} 欢乐豆 · +{resp.RewardTickets} 仙门奖券 · +{resp.MasterPoints} 大师分！");
                }
                else
                {
                    ShowToast(resp?.Err ?? err ?? "落袋结算失败");
                }
            }));
        }

        private void OpenActiveTablesModal()
        {
            OpenFeatureModal("在线实时牌桌 · 观战大厅", "正在扫描活跃联机牌桌...");
            StartCoroutine(CreateHttp().GetActiveTables((tables, err) =>
            {
                ClearFeatureRows();
                if (!string.IsNullOrEmpty(err) || tables == null)
                {
                    _featureModalFooter.text = $"读取失败：{err}";
                    return;
                }
                if (tables.Count == 0)
                {
                    _featureModalFooter.text = "当前暂无进行中的牌桌，快去经典场或好友房开一桌吧！";
                    return;
                }
                float y = 0.86f;
                int shown = Math.Min(5, tables.Count);
                for (int i = 0; i < shown; i++)
                {
                    var tbl = tables[i];
                    ulong tid = tbl.TableId;
                    int cap = tbl.Mode == "ROOM_MODE_TWO_PLAYER" ? 2
                        : ((tbl.Mode == "ROOM_MODE_TEAM_2V2" || tbl.Mode == "ROOM_MODE_FOUR_PLAYER") ? 4 : 3);
                    string room = string.IsNullOrEmpty(tbl.RoomCode) ? $"桌 #{tbl.TableId}" : $"好友房 {tbl.RoomCode}";
                    AddModalRow($"{room} | {tbl.Mode.Replace("ROOM_MODE_", "")} | 底分 {tbl.BaseScore} | {tbl.PlayerCount}/{cap} 人", "实时观战", true, () =>
                    {
                        SyncInputsToConfig();
                        _session.SpectateTableAndConnect(_playerId, _nickname, tid);
                    }, y);
                    y -= 0.165f;
                }
                _featureModalFooter.text = $"共 {tables.Count} 张在线牌桌（观战仅同步公开出牌与明牌，不泄露暗手牌）。";
            }));
        }

        private void OpenLeaderboardModal()
        {
            OpenFeatureModal("仙榜排行（按欢乐豆实时排序）", "正在加载排行榜...");
            StartCoroutine(CreateHttp().GetLeaderboard((entries, err) =>
            {
                ClearFeatureRows();
                if (!string.IsNullOrEmpty(err) || entries == null || entries.Count == 0)
                {
                    _featureModalFooter.text = string.IsNullOrEmpty(err) ? "暂无上榜战绩，快去打一局！" : $"加载失败：{err}";
                    return;
                }
                float y = 0.86f;
                int count = Math.Min(5, entries.Count);
                for (int i = 0; i < count; i++)
                {
                    var e = entries[i];
                    string rTitle = string.IsNullOrEmpty(e.RankTitle) ? "炼气境" : e.RankTitle;
                    AddModalRow($"第 {i + 1} 名  [{rTitle}] {e.Nickname}  |  {e.Beans} 豆  |  {e.Wins}胜/{e.Games}局",
                        e.PlayerId == _playerId ? "我" : "道友", false, null, y, RankTierAtlasIdFromTitle(rTitle));
                    y -= 0.165f;
                }
                _featureModalFooter.text = "服务端自动持久化战绩、道境段位与榜单，重启不丢失。";
            }));
        }

        private void OpenReplaysModal()
        {
            OpenFeatureModal("近期牌局战绩回放", "正在读取战绩记录...");
            StartCoroutine(CreateHttp().GetReplays(5, (replays, err) =>
            {
                ClearFeatureRows();
                if (!string.IsNullOrEmpty(err) || replays == null || replays.Count == 0)
                {
                    _featureModalFooter.text = string.IsNullOrEmpty(err) ? "暂无已结束牌局记录。" : $"加载失败：{err}";
                    return;
                }
                float y = 0.86f;
                foreach (var r in replays)
                {
                    var captured = r;
                    string winSide = r.LandlordWon ? "地主胜" : "农民胜";
                    string extra = (r.Spring ? " 春天" : "") + (r.AntiSpring ? " 反春" : "") + (r.BombCount + r.RocketCount > 0 ? $" 炸×{r.BombCount + r.RocketCount}" : "");
                    AddModalRow($"桌 #{r.TableId} 第{r.RoundNo}局 · {winSide} · ×{r.FinalMultiplier}{extra}", $"看流水({r.Actions.Count}手)", true, () => OpenReplayDetailModal(captured), y);
                    y -= 0.165f;
                }
                _featureModalFooter.text = "点击任意战绩可展开查看逐手出牌流水与三家盈亏。";
            }));
        }

        private void OpenReplayDetailModal(ReplayItemDto replay, int stepIdx = 0)
        {
            _activeReplayDto = replay;
            int total = replay.Actions != null ? replay.Actions.Count : 0;
            _replayStepIdx = total > 0 ? Mathf.Clamp(stepIdx, 0, total - 1) : 0;

            OpenFeatureModal($"步进战绩复盘 · 桌 #{replay.TableId} 第 {replay.RoundNo} 局（第 {_replayStepIdx + 1}/{Math.Max(1, total)} 手）", "← 逐手复盘算牌，点「下一手 / 上一手」查看关键出牌");
            ClearFeatureRows();
            float y = 0.89f;

            // Row 1: Compact summary of all seated players
            var seatSummary = new StringBuilder();
            for (int i = 0; i < replay.Seats.Count; i++)
            {
                var s = replay.Seats[i];
                if (i > 0) seatSummary.Append("  |  ");
                string sign = s.DeltaBeans >= 0 ? "+" : "";
                seatSummary.Append($"{s.Nickname}[{(s.IsLandlord ? "地主" : "农民")}]{sign}{s.DeltaBeans}");
            }
            AddModalRow(seatSummary.ToString(), $"终局×{replay.FinalMultiplier}", false, null, y);
            y -= 0.145f;

            // Rows 2..4: Window of up to 3 actions ending at _replayStepIdx
            if (total > 0)
            {
                int winStart = Math.Max(0, _replayStepIdx - 2);
                for (int i = winStart; i <= _replayStepIdx; i++)
                {
                    var act = replay.Actions[i];
                    string who = (act.SeatIndex >= 0 && act.SeatIndex < replay.Seats.Count)
                        ? replay.Seats[act.SeatIndex].Nickname
                        : $"座位{act.SeatIndex + 1}";
                    string moveText;
                    if (act.Pass)
                    {
                        moveText = $"第 {i + 1} 手 · {who}：不出（过）";
                    }
                    else
                    {
                        var cardsTxt = new StringBuilder();
                        for (int c = 0; c < act.Cards.Count; c++)
                        {
                            if (c > 0) cardsTxt.Append(' ');
                            cardsTxt.Append(DdzCardRules.CardLabel(act.Cards[c]));
                        }
                        moveText = $"第 {i + 1} 手 · {who} 出 [{cardsTxt}] ({act.HandType.Replace("HAND_", "")})";
                    }
                    AddModalRow(moveText, i == _replayStepIdx ? "▶ 当前手" : "历史手", false, null, y);
                    y -= 0.145f;
                }
            }

            // Navigation scrubber row: 上一手 / 下一手 / 返回回放
            bool hasPrev = _replayStepIdx > 0;
            bool hasNext = total > 0 && _replayStepIdx < total - 1;
            AddModalRow($"复盘步进控制：当前第 {_replayStepIdx + 1}/{Math.Max(1, total)} 手（点击右侧按钮逐手推进或回退）",
                hasNext ? $"下一手 ({_replayStepIdx + 2}/{total})" : "已至终局·重看",
                true, () => OpenReplayDetailModal(replay, hasNext ? _replayStepIdx + 1 : 0), 0.30f);

            AddModalRow(hasPrev ? $"返回查看第 {_replayStepIdx} 手出牌" : "已处于开局第 1 手",
                hasPrev ? "上一手" : "返回回放列表",
                true, () =>
                {
                    if (hasPrev) OpenReplayDetailModal(replay, _replayStepIdx - 1);
                    else OpenReplaysModal();
                }, 0.16f);

            _featureModalFooter.text = $"步进复盘共 {total} 手 · 炸弹 {replay.BombCount} · 王炸 {replay.RocketCount} · 终局倍数 ×{replay.FinalMultiplier}";
        }

        private void OpenSettingsModal()
        {
            OpenFeatureModal("系统设置 & 全平台偏好", "");
            ClearFeatureRows();
            AddModalRow("春节招财主题（大厅/牌桌/招财牌背）", _cnyTheme ? "当前：新春招财版" : "当前：清雅道家版", true, () =>
            {
                _cnyTheme = !_cnyTheme;
                RefreshThemeAndCardBacks();
                OpenSettingsModal();
            }, 0.88f);
            int volPct = Mathf.RoundToInt(_sfx.volume * 100f);
            AddModalRow("牌局音效开关与总音量（响度²映射）", _sfx.muted ? "已静音（点此开启）" : $"已开启 {volPct}%（切换音量）", true, () =>
            {
                if (_sfx.muted) { _sfx.SetMuted(false); _sfx.SetVolume(0.75f); }
                else if (_sfx.volume > 0.85f) _sfx.SetVolume(0.70f);
                else if (_sfx.volume > 0.50f) _sfx.SetVolume(0.45f);
                else if (_sfx.volume > 0.25f) _sfx.SetVolume(0.20f);
                else _sfx.SetMuted(true);
                OpenSettingsModal();
            }, 0.72f);
            AddModalRow("炸弹震屏与强特效（护眼可减弱）", _reduceMotion ? "当前：已减弱震屏" : "当前：标准动效", true, () =>
            {
                _reduceMotion = !_reduceMotion;
                PlayerPrefs.SetInt("ddz_reduce_motion", _reduceMotion ? 1 : 0);
                PlayerPrefs.Save();
                OpenSettingsModal();
            }, 0.56f);
            AddModalRow("清雅庭院场景（关闭春节主题时生效）", _nightScene ? "当前：月夜庭院" : "当前：日间庭院", true, () =>
            {
                _cnyTheme = false;
                _nightScene = !_nightScene;
                RefreshThemeAndCardBacks();
                OpenSettingsModal();
            }, 0.40f);
            AddModalRow("清雅牌桌样式（关闭春节主题时生效）", _peachTable ? "当前：桃花牌桌" : "当前：玉绿牌桌", true, () =>
            {
                _cnyTheme = false;
                _peachTable = !_peachTable;
                RefreshThemeAndCardBacks();
                OpenSettingsModal();
            }, 0.24f);
            AddModalRow("PC/手机传输协议（WebGL/微信固定走 WSS）", _session.preferWebSocketOnNative ? "当前：统一 WebSocket" : "当前：原生 TCP", true, () =>
            {
                _session.preferWebSocketOnNative = !_session.preferWebSocketOnNative;
                OpenSettingsModal();
            }, 0.08f);
            _featureModalFooter.text = "微信小游戏与 WebGL 自动经 DdzWebSocket.jslib 走 443 WSS。";
        }

        private void OpenFeatureModal(string title, string footer, string heroIconAtlasId = null)
        {
            _sfx.Play(DdzSfx.Click);
            if (_featureModalTitle != null) _featureModalTitle.text = title;
            if (_featureModalFooter != null) _featureModalFooter.text = footer;
            if (_featureModalHeroIcon != null)
            {
                Sprite hSp = !string.IsNullOrEmpty(heroIconAtlasId) ? _art?.GetAtlasSprite(heroIconAtlasId) : null;
                _featureModalHeroIcon.sprite = hSp;
                _featureModalHeroIcon.enabled = hSp != null;
            }
            ClearFeatureRows();
            if (_featureModal != null) _featureModal.SetActive(true);
        }

        private void ClearFeatureRows()
        {
            if (_featureModalListRoot == null) return;
            for (int i = _featureModalListRoot.childCount - 1; i >= 0; i--)
                Destroy(_featureModalListRoot.GetChild(i).gameObject);
        }

        private void AddModalRow(string label, string btnText, bool interactable, Action onClick, float normY, string leadingIconAtlasId = null)
        {
            var row = CreatePanel(_featureModalListRoot, "Row", new Color(0.09f, 0.16f, 0.16f, 0.90f));
            Sprite rowSkin = _art?.GetAtlasSprite("list-row-normal");
            if (rowSkin != null) ApplySpriteAutoSliced(row.GetComponent<Image>(), rowSkin, Color.white, 1.8f);
            Place(row.GetComponent<RectTransform>(), new Vector2(0.5f, normY), new Vector2(960f, 64f), Vector2.zero);

            bool hasIcon = false;
            if (!string.IsNullOrEmpty(leadingIconAtlasId))
            {
                Sprite leadSp = _art?.GetAtlasSprite(leadingIconAtlasId);
                if (leadSp != null)
                {
                    hasIcon = true;
                    var icGo = new GameObject("RowIcon", typeof(RectTransform), typeof(Image));
                    icGo.transform.SetParent(row.transform, false);
                    var icImg = icGo.GetComponent<Image>();
                    icImg.sprite = leadSp;
                    icImg.preserveAspect = true;
                    icImg.raycastTarget = false;
                    Place(icImg.rectTransform, new Vector2(0.055f, 0.5f), new Vector2(52f, 50f), Vector2.zero);
                }
            }

            Color textCol = rowSkin != null ? new Color(0.22f, 0.13f, 0.07f, 1f) : new Color(0.95f, 0.90f, 0.78f, 1f);
            var txt = CreateText(row.transform, "RowText", label, 20, TextAnchor.MiddleLeft, textCol);
            Place(txt.rectTransform, new Vector2(hasIcon ? 0.43f : 0.39f, 0.5f), new Vector2(hasIcon ? 635f : 690f, 52f), Vector2.zero);

            var btn = CreateButton(row.transform, "RowBtn", btnText, 19, () =>
            {
                _sfx.Play(DdzSfx.Click);
                onClick?.Invoke();
            }, primary: interactable);
            btn.interactable = interactable;
            ApplySingleButtonSkin(btn, interactable);
            Place(btn.GetComponent<RectTransform>(), new Vector2(0.87f, 0.5f), new Vector2(210f, 48f), Vector2.zero);
        }

        private void SaveCosmeticPrefs()
        {
            PlayerPrefs.SetString("ddz_char", _characterId);
            PlayerPrefs.SetString("ddz_costume", _costumeId);
            PlayerPrefs.Save();
            _platform?.SaveCloudString("cosmetic", $"{_characterId}|{_costumeId}|{(_cnyTheme ? 1 : 0)}");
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
            if (_platform != null)
            {
                safeGo.GetComponent<DdzSafeAreaFitter>().ConfigurePlatformMargins(_platform.ExtraRightSafeMargin, _platform.OverscanMargin);
            }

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

            var ringGo = new GameObject("LoadingRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(_loadingLayer.transform, false);
            _loadingRingImg = ringGo.GetComponent<Image>();
            _loadingRingImg.preserveAspect = true;
            _loadingRingImg.raycastTarget = false;
            _loadingRingImg.enabled = false;
            Place(_loadingRingImg.rectTransform, new Vector2(0.5f, 0.27f), new Vector2(88f, 88f), Vector2.zero);
        }

        private void BuildLobbyLayer()
        {
            _lobbyLayer = CreatePanel(_safeRoot, "LobbyLayer", new Color(0.08f, 0.14f, 0.13f, 1f));
            _lobbyBg = _lobbyLayer.GetComponent<Image>();

            // Top profile status strip (stretches safely to _safeRoot width so mini-game capsule never collides)
            var topStrip = CreatePanel(_lobbyLayer.transform, "LobbyTopStrip", new Color(0.05f, 0.10f, 0.10f, 0.82f));
            StretchHorizontal(topStrip.GetComponent<RectTransform>(), 0.955f, 68f, 20f);

            var rankIcGo = new GameObject("LobbyRankBadge", typeof(RectTransform), typeof(Image));
            rankIcGo.transform.SetParent(topStrip.transform, false);
            _lobbyRankBadgeImg = rankIcGo.GetComponent<Image>();
            _lobbyRankBadgeImg.preserveAspect = true;
            _lobbyRankBadgeImg.raycastTarget = false;
            _lobbyRankBadgeImg.enabled = false;
            Place(_lobbyRankBadgeImg.rectTransform, new Vector2(0.036f, 0.5f), new Vector2(56f, 54f), Vector2.zero);

            _profileBarText = CreateText(topStrip.transform, "ProfileBarText", "道友  |  欢乐豆：10000  |  战绩：0胜 / 0局", 20, TextAnchor.MiddleLeft, new Color(0.99f, 0.93f, 0.72f, 1f));
            Place(_profileBarText.rectTransform, new Vector2(0.28f, 0.5f), new Vector2(760f, 44f), Vector2.zero);

            _reliefBtn = CreateButton(topStrip.transform, "ReliefBtn", "道观补豆", 17, OpenReliefModal, primary: true);
            Place(_reliefBtn.GetComponent<RectTransform>(), new Vector2(0.56f, 0.5f), new Vector2(162f, 46f), Vector2.zero);
            var reliefLbl = _reliefBtn.GetComponentInChildren<Text>();
            if (reliefLbl != null)
            {
                reliefLbl.rectTransform.anchorMin = new Vector2(0.28f, 0f);
                reliefLbl.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            }
            var reliefIcGo = new GameObject("ReliefIcon", typeof(RectTransform), typeof(Image));
            reliefIcGo.transform.SetParent(_reliefBtn.transform, false);
            _reliefBtnIconImg = reliefIcGo.GetComponent<Image>();
            _reliefBtnIconImg.preserveAspect = true;
            _reliefBtnIconImg.raycastTarget = false;
            Place(_reliefBtnIconImg.rectTransform, new Vector2(0.16f, 0.5f), new Vector2(36f, 34f), Vector2.zero);
            _reliefBtn.gameObject.SetActive(false);

            // Strictly voluntary rewarded bonus button (shown ONLY on Mini-Game / Mobile; skipped instantly with Permanent Ad-Free Card)
            _voluntaryAdBtn = CreateButton(topStrip.transform, "VoluntaryAdBtn", "自愿激励+600", 17, TriggerVoluntaryRewardedBonus, primary: false);
            _voluntaryAdBtnText = _voluntaryAdBtn.GetComponentInChildren<Text>();
            if (_voluntaryAdBtnText != null)
            {
                _voluntaryAdBtnText.rectTransform.anchorMin = new Vector2(0.25f, 0f);
                _voluntaryAdBtnText.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            }
            var adIcGo = new GameObject("VoluntaryAdIcon", typeof(RectTransform), typeof(Image));
            adIcGo.transform.SetParent(_voluntaryAdBtn.transform, false);
            _voluntaryAdIconImg = adIcGo.GetComponent<Image>();
            _voluntaryAdIconImg.preserveAspect = true;
            _voluntaryAdIconImg.raycastTarget = false;
            Place(_voluntaryAdIconImg.rectTransform, new Vector2(0.14f, 0.5f), new Vector2(36f, 34f), Vector2.zero);
            Place(_voluntaryAdBtn.GetComponent<RectTransform>(), new Vector2(0.675f, 0.5f), new Vector2(192f, 46f), Vector2.zero);
            _voluntaryAdBtn.gameObject.SetActive(false);

            // Evergreen Never-Expiring Journey Pass button (永不过期游历通行证)
            var journeyBtn = CreateButton(topStrip.transform, "JourneyPassBtn", "游历通行证", 17, OpenJourneyPassModal, primary: true);
            var jLbl = journeyBtn.GetComponentInChildren<Text>();
            if (jLbl != null)
            {
                jLbl.rectTransform.anchorMin = new Vector2(0.26f, 0f);
                jLbl.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            }
            var jIcGo = new GameObject("JourneyIcon", typeof(RectTransform), typeof(Image));
            jIcGo.transform.SetParent(journeyBtn.transform, false);
            _journeyBtnIconImg = jIcGo.GetComponent<Image>();
            _journeyBtnIconImg.preserveAspect = true;
            _journeyBtnIconImg.raycastTarget = false;
            Place(_journeyBtnIconImg.rectTransform, new Vector2(0.15f, 0.5f), new Vector2(36f, 36f), Vector2.zero);
            Place(journeyBtn.GetComponent<RectTransform>(), new Vector2(0.80f, 0.5f), new Vector2(190f, 46f), Vector2.zero);

            var refreshBtn = CreateButton(topStrip.transform, "RefreshProfile", "刷新资料", 18, RefreshLobbyProfile, primary: false);
            Place(refreshBtn.GetComponent<RectTransform>(), new Vector2(0.925f, 0.5f), new Vector2(138f, 46f), Vector2.zero);

            // Brand logo
            var logoGo = new GameObject("BrandLogo", typeof(RectTransform), typeof(Image));
            logoGo.transform.SetParent(_lobbyLayer.transform, false);
            _lobbyLogo = logoGo.GetComponent<Image>();
            _lobbyLogo.preserveAspect = true;
            _lobbyLogo.raycastTarget = false;
            Place(_lobbyLogo.rectTransform, new Vector2(0.24f, 0.78f), new Vector2(460f, 170f), Vector2.zero);

            // Hero showcase on left side
            var heroGo = new GameObject("LobbyHeroRig", typeof(RectTransform), typeof(DdzActorRig));
            heroGo.transform.SetParent(_lobbyLayer.transform, false);
            Place(heroGo.GetComponent<RectTransform>(), new Vector2(0.23f, 0.42f), new Vector2(390f, 420f), Vector2.zero);
            _lobbyHeroRig = heroGo.GetComponent<DdzActorRig>();
            _lobbyHeroRig.Build(_art, _font, 360f);

            // Right multiplayer card (All 9 Huanle Doudizhu Gameplay Modes + Multi-Mode Friend Room)
            var rightCard = CreatePanel(_lobbyLayer.transform, "LobbyRightPanel", new Color(0.06f, 0.12f, 0.12f, 0.86f));
            Place(rightCard.GetComponent<RectTransform>(), new Vector2(0.675f, 0.535f), new Vector2(960f, 615f), Vector2.zero);

            string platLabel = _platform != null ? _platform.DisplayName : "全平台";
            var connTitle = CreateText(rightCard.transform, "ConnTitle", $"全玩法跨端联机大厅（欢乐斗地主全模式） · 底座：{platLabel}", 21, TextAnchor.MiddleLeft, new Color(0.96f, 0.90f, 0.72f, 1f));
            Place(connTitle.rectTransform, new Vector2(0.5f, 0.94f), new Vector2(890f, 36f), Vector2.zero);

            _nicknameInput = CreateInput(rightCard.transform, "NickInput", _nickname, "输入道友昵称");
            Place(_nicknameInput.GetComponent<RectTransform>(), new Vector2(0.27f, 0.855f), new Vector2(410f, 44f), Vector2.zero);

            _serverUrlInput = CreateInput(rightCard.transform, "ServerInput", _session.httpBaseUrl, "服务端地址 http://127.0.0.1:18082");
            Place(_serverUrlInput.GetComponent<RectTransform>(), new Vector2(0.73f, 0.855f), new Vector2(420f, 44f), Vector2.zero);

            // Row 1 (5 buttons) + Row 2 (6 buttons) = ALL 11 Huanle Doudizhu Gameplay Modes!
            (uint Id, string Name, string Label, string IconId, string FallbackIcon, float X, float Y, float W, int FontSize)[] tierDefs =
            {
                (1u, "Tier1", "青云新手场\n底分100·经典", "classic", "classic", 0.118f, 0.675f, 174f, 16),
                (2u, "Tier2", "玉清进阶场\n底分500·经典", "classic", "classic", 0.309f, 0.675f, 174f, 16),
                (3u, "Tier3", "紫霄排位场\n底分2000·冲榜", "rank", "rank", 0.500f, 0.675f, 174f, 16),
                (4u, "Tier4", "天劫不洗牌\n底分300·炸弹", "icon-mode-noshuffle", "classic", 0.691f, 0.675f, 174f, 16),
                (5u, "Tier5", "仙符单癞子\n底分400·百搭", "icon-mode-laizi", "classic", 0.882f, 0.675f, 174f, 16),
                // Row 2: 6 Signature High-Fun Modes (incl. 2v2 Partnership & 4-Player 108-Card Two-Deck!)
                (6u, "Tier6", "天地双癞子\n底分600·双王", "icon-mode-tiandi-laizi", "icon-mode-noshuffle", 0.102f, 0.465f, 144f, 15),
                (7u, "Tier7", "欢乐抢地主\n底分200·抢×2", "icon-mode-grab", "rank", 0.261f, 0.465f, 144f, 15),
                (8u, "Tier8", "二人极速场\n46张·让牌赢", "icon-mode-two-player", "classic", 0.420f, 0.465f, 144f, 15),
                (9u, "Tier9", "疯狂换三张\n开局互换3牌", "icon-mode-swap-three", "puzzle", 0.580f, 0.465f, 144f, 15),
                (10u, "Tier10", "2v2组队开黑\n看牌·接风双游", "icon-mode-team-2v2", "friend-room", 0.739f, 0.465f, 144f, 15),
                (11u, "Tier11", "四人两副牌\n108张·8炸天王", "icon-mode-four-player", "icon-mode-noshuffle", 0.898f, 0.465f, 144f, 15)
            };
            foreach (var td in tierDefs)
            {
                uint tid = td.Id;
                var tb = CreateButton(rightCard.transform, td.Name, td.Label, td.FontSize, () => StartClassicMatch(tid == 4u ? _weeklyFeaturedTierId : tid), primary: true);
                Place(tb.GetComponent<RectTransform>(), new Vector2(td.X, td.Y), new Vector2(td.W, 112f), Vector2.zero);
                var lbl = tb.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.rectTransform.anchorMin = new Vector2(0.06f, 0.12f);
                    lbl.rectTransform.anchorMax = new Vector2(0.94f, 0.58f);
                    if (tid == 4u) _weeklyFeaturedTierLabel = lbl;
                }
                var ticGo = new GameObject($"TierIcon_{td.Name}", typeof(RectTransform), typeof(Image));
                ticGo.transform.SetParent(tb.transform, false);
                var ticImg = ticGo.GetComponent<Image>();
                ticImg.preserveAspect = true;
                ticImg.raycastTarget = false;
                Place(ticImg.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(42f, 38f), Vector2.zero);
                _tierIcons[$"{td.Name}|{td.IconId}|{td.FallbackIcon}"] = ticImg;
            }

            // Friend Room Multi-Mode row (choose any gameplay mode for private friend table!)
            var modeCycleBtn = CreateButton(rightCard.transform, "FriendModeBtn", $"玩法:{FriendRoomModes[0].Label}", 17, CycleFriendRoomMode, primary: false);
            _friendModeBtnText = modeCycleBtn.GetComponentInChildren<Text>();
            Place(modeCycleBtn.GetComponent<RectTransform>(), new Vector2(0.13f, 0.255f), new Vector2(184f, 58f), Vector2.zero);

            var createFriend = CreateButton(rightCard.transform, "CreateFriend", "创建好友房", 19, StartCreateFriendRoom, primary: false);
            Place(createFriend.GetComponent<RectTransform>(), new Vector2(0.35f, 0.255f), new Vector2(204f, 58f), Vector2.zero);

            _roomCodeInput = CreateInput(rightCard.transform, "RoomCodeInput", "", "输入6位房号");
            Place(_roomCodeInput.GetComponent<RectTransform>(), new Vector2(0.60f, 0.255f), new Vector2(226f, 54f), Vector2.zero);

            var joinFriend = CreateButton(rightCard.transform, "JoinFriend", "加入好友房", 19, StartJoinFriendRoom, primary: false);
            Place(joinFriend.GetComponent<RectTransform>(), new Vector2(0.855f, 0.255f), new Vector2(204f, 58f), Vector2.zero);

            _lobbyStatusText = CreateText(rightCard.transform, "LobbyStatus", "经典/不洗牌/单&天地癞子/抢地主/二人/换三张/2v2组队/四人108张/掀底牌翻倍/大奖赛全接入！", 18, TextAnchor.MiddleCenter, new Color(0.82f, 0.94f, 0.88f, 1f));
            Place(_lobbyStatusText.rectTransform, new Vector2(0.5f, 0.095f), new Vector2(880f, 40f), Vector2.zero);

            // Bottom Daoist Feature Dock (9 real modules with anti-chore naming!)
            var dock = CreatePanel(_lobbyLayer.transform, "LobbyDock", new Color(0.05f, 0.10f, 0.10f, 0.86f));
            StretchHorizontal(dock.GetComponent<RectTransform>(), 0.095f, 106f, 20f);
            (string Icon, string Label, Action Click)[] dockItems =
            {
                ("tournament", "大奖赛", OpenTournamentsModal),
                ("signin", "道观礼遇", TriggerDailySignIn),
                ("task", "周游里程碑", OpenTasksModal),
                ("shop", "衣柜排面", OpenShopWardrobeModal),
                ("puzzle", "残局工坊", OpenPuzzlesModal),
                ("icon-spectate", "在线观战", OpenActiveTablesModal),
                ("rank", "仙榜排行", OpenLeaderboardModal),
                ("replay", "公平复盘", OpenReplaysModal),
                ("settings", "系统设置", OpenSettingsModal)
            };
            for (int i = 0; i < dockItems.Length; i++)
            {
                var d = dockItems[i];
                float nx = 0.064f + i * 0.109f;
                var btn = CreateButton(dock.transform, $"Dock_{d.Icon}", d.Label, 17, d.Click, primary: d.Icon == "tournament");
                Place(btn.GetComponent<RectTransform>(), new Vector2(nx, 0.5f), new Vector2(188f, 80f), Vector2.zero);
                var lbl = btn.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.rectTransform.anchorMin = new Vector2(0.32f, 0f);
                    lbl.rectTransform.anchorMax = new Vector2(0.96f, 1f);
                }
                var icGo = new GameObject($"Icon_{d.Icon}", typeof(RectTransform), typeof(Image));
                icGo.transform.SetParent(btn.transform, false);
                var icRt = icGo.GetComponent<RectTransform>();
                Place(icRt, new Vector2(0.18f, 0.5f), new Vector2(48f, 48f), Vector2.zero);
                var icImg = icGo.GetComponent<Image>();
                icImg.preserveAspect = true;
                icImg.raycastTarget = false;
                _dockIcons[d.Icon] = icImg;
            }

            BuildFeatureModal();

            var lfxGo = new GameObject("LobbyFxOverlay", typeof(RectTransform), typeof(DdzFxPlayer));
            lfxGo.transform.SetParent(_lobbyLayer.transform, false);
            Stretch(lfxGo.GetComponent<RectTransform>());
            _lobbyFxPlayer = lfxGo.GetComponent<DdzFxPlayer>();
            _lobbyFxPlayer.Bind(_art);
        }

        private void BuildFeatureModal()
        {
            _featureModal = CreatePanel(_lobbyLayer.transform, "FeatureModalScrim", new Color(0.02f, 0.05f, 0.05f, 0.62f));
            var panel = CreatePanel(_featureModal.transform, "FeatureModal", new Color(0.03f, 0.08f, 0.08f, 0.94f));
            Place(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.52f), new Vector2(1060f, 680f), Vector2.zero);

            _featureModalTitle = CreateText(panel.transform, "ModalTitle", "功能面板", 32, TextAnchor.MiddleCenter, new Color(0.98f, 0.92f, 0.72f, 1f));
            Place(_featureModalTitle.rectTransform, new Vector2(0.5f, 0.93f), new Vector2(920f, 54f), Vector2.zero);

            var heroIcGo = new GameObject("ModalHeroIcon", typeof(RectTransform), typeof(Image));
            heroIcGo.transform.SetParent(panel.transform, false);
            _featureModalHeroIcon = heroIcGo.GetComponent<Image>();
            _featureModalHeroIcon.preserveAspect = true;
            _featureModalHeroIcon.raycastTarget = false;
            _featureModalHeroIcon.enabled = false;
            Place(_featureModalHeroIcon.rectTransform, new Vector2(0.5f, 0.70f), new Vector2(180f, 162f), Vector2.zero);

            var listGo = new GameObject("ListRoot", typeof(RectTransform));
            listGo.transform.SetParent(panel.transform, false);
            _featureModalListRoot = listGo.GetComponent<RectTransform>();
            Place(_featureModalListRoot, new Vector2(0.5f, 0.51f), new Vector2(980f, 470f), Vector2.zero);

            _featureModalFooter = CreateText(panel.transform, "ModalFooter", "", 19, TextAnchor.MiddleCenter, new Color(0.80f, 0.92f, 0.86f, 1f));
            Place(_featureModalFooter.rectTransform, new Vector2(0.5f, 0.14f), new Vector2(960f, 38f), Vector2.zero);

            var closeBtn = CreateButton(panel.transform, "CloseModal", "关闭", 22, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _featureModal.SetActive(false);
            }, primary: false);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.06f), new Vector2(210f, 52f), Vector2.zero);
            _featureModal.SetActive(false);
        }

        private void BuildTableLayer()
        {
            _tableLayer = CreatePanel(_safeRoot, "TableLayer", new Color(0.05f, 0.11f, 0.10f, 1f));
            _tableLayerRect = _tableLayer.GetComponent<RectTransform>();
            _tableSceneBg = _tableLayer.GetComponent<Image>();

            var surfaceGo = new GameObject("TableSurface", typeof(RectTransform), typeof(Image));
            surfaceGo.transform.SetParent(_tableLayer.transform, false);
            _tableSurfaceImg = surfaceGo.GetComponent<Image>();
            _tableSurfaceImg.preserveAspect = true;
            _tableSurfaceImg.raycastTarget = false;
            Place(_tableSurfaceImg.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(1660f, 820f), Vector2.zero);

            // Top HUD bar (responsive safe-area horizontal stretch)
            var topBar = CreatePanel(_tableLayer.transform, "TopHud", new Color(0.05f, 0.10f, 0.10f, 0.82f));
            StretchHorizontal(topBar.GetComponent<RectTransform>(), 0.95f, 92f, 20f);

            var backBtn = CreateButton(topBar.transform, "BackLobby", "返回大厅", 20, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _session.SendLeaveTable();
                _session.Disconnect(notify: false);
                ShowLayer(loading: false, lobby: true, table: false);
                RefreshLobbyProfile();
            }, primary: false);
            Place(backBtn.GetComponent<RectTransform>(), new Vector2(0.06f, 0.5f), new Vector2(140f, 52f), Vector2.zero);

            for (int i = 0; i < _bottomCardImgs.Length; i++)
            {
                var cGo = new GameObject($"BottomCard_{i}", typeof(RectTransform), typeof(Image));
                cGo.transform.SetParent(topBar.transform, false);
                _bottomCardImgs[i] = cGo.GetComponent<Image>();
                _bottomCardImgs[i].preserveAspect = true;
                _bottomCardImgs[i].raycastTarget = false;
                Place(_bottomCardImgs[i].rectTransform, new Vector2(0.46f + i * 0.04f, 0.5f), new Vector2(56f, 78f), Vector2.zero);
                cGo.SetActive(i < 3);
            }

            _tableMetaText = CreateText(topBar.transform, "Meta", "桌号 #--  |  底分 100  |  倍数 ×1", 21, TextAnchor.MiddleLeft, new Color(0.97f, 0.90f, 0.72f, 1f));
            Place(_tableMetaText.rectTransform, new Vector2(0.24f, 0.5f), new Vector2(440f, 44f), Vector2.zero);

            _openHandBtn = CreateButton(topBar.transform, "OpenHandBtn", "明牌 ×2", 19, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _session.SendOpenHand();
            }, primary: true);
            _openHandBtnText = _openHandBtn.GetComponentInChildren<Text>();
            Place(_openHandBtn.GetComponent<RectTransform>(), new Vector2(0.67f, 0.5f), new Vector2(142f, 52f), Vector2.zero);

            var trustBtn = CreateButton(topBar.transform, "Trusteeship", "托管", 20, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _session.SendTrusteeship(!_myTrusteeship);
            }, primary: false);
            _trusteeshipBtnText = trustBtn.GetComponentInChildren<Text>();
            Place(trustBtn.GetComponent<RectTransform>(), new Vector2(0.76f, 0.5f), new Vector2(130f, 52f), Vector2.zero);

            var themeBtn = CreateButton(topBar.transform, "ThemeSwap", "切换主题", 19, () =>
            {
                _sfx.Play(DdzSfx.Click);
                if (_cnyTheme) { _cnyTheme = false; _nightScene = false; _peachTable = false; }
                else if (!_nightScene) { _nightScene = true; _peachTable = true; }
                else { _cnyTheme = true; _nightScene = false; _peachTable = false; }
                RefreshThemeAndCardBacks();
                ShowToast(_cnyTheme ? "已切换：新春招财主题" : (_nightScene ? "已切换：月夜桃花主题" : "已切换：日间玉绿主题"));
            }, primary: false);
            Place(themeBtn.GetComponent<RectTransform>(), new Vector2(0.84f, 0.5f), new Vector2(124f, 52f), Vector2.zero);

            var sortBtn = CreateButton(topBar.transform, "SortBtn", "点数", 18, () =>
            {
                _sfx.Play(DdzSfx.CardSelect);
                _comboSortMode = !_comboSortMode;
                RefreshSortButtonVisual();
                SortMyHand();
                RebuildHandCards();
            }, primary: false);
            _sortBtnText = sortBtn.GetComponentInChildren<Text>();
            if (_sortBtnText != null)
            {
                _sortBtnText.rectTransform.anchorMin = new Vector2(0.38f, 0f);
                _sortBtnText.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            }
            var sortIcGo = new GameObject("SortIcon", typeof(RectTransform), typeof(Image));
            sortIcGo.transform.SetParent(sortBtn.transform, false);
            _sortBtnIconImg = sortIcGo.GetComponent<Image>();
            _sortBtnIconImg.preserveAspect = true;
            _sortBtnIconImg.raycastTarget = false;
            Place(_sortBtnIconImg.rectTransform, new Vector2(0.22f, 0.5f), new Vector2(36f, 36f), Vector2.zero);
            Place(sortBtn.GetComponent<RectTransform>(), new Vector2(0.912f, 0.5f), new Vector2(126f, 52f), Vector2.zero);

            var muteBtn = CreateButton(topBar.transform, "MuteBtn", "音效", 18, () =>
            {
                _sfx.muted = !_sfx.muted;
                ShowToast(_sfx.muted ? "已静音" : "已开启音效");
            }, primary: false);
            Place(muteBtn.GetComponent<RectTransform>(), new Vector2(0.975f, 0.5f), new Vector2(78f, 52f), Vector2.zero);

            // Live Card Counter Strip (记牌器)
            var counterBg = CreatePanel(_tableLayer.transform, "CardCounterStrip", new Color(0.06f, 0.12f, 0.11f, 0.78f));
            Place(counterBg.GetComponent<RectTransform>(), new Vector2(0.5f, 0.875f), new Vector2(1140f, 40f), Vector2.zero);
            _counterStripText = CreateText(counterBg.transform, "CounterText", "记牌器", 18, TextAnchor.MiddleCenter, new Color(0.84f, 0.95f, 0.88f, 1f));
            Stretch(_counterStripText.rectTransform);

            // Table Top-Left Active Mode Pill Badge (No-Shuffle / Laizi / TianDi Laizi / Grab / 2P Let-Cards / Swap-3 / Tournament)
            _modeNoShuffleBadge = new GameObject("ModeNoShuffleBadge", typeof(RectTransform), typeof(Image));
            _modeNoShuffleBadge.transform.SetParent(_tableLayer.transform, false);
            _modeNoShuffleBadgeImg = _modeNoShuffleBadge.GetComponent<Image>();
            _modeNoShuffleBadgeImg.preserveAspect = true;
            _modeNoShuffleBadgeImg.raycastTarget = false;
            Place(_modeNoShuffleBadge.GetComponent<RectTransform>(), new Vector2(0.115f, 0.875f), new Vector2(266f, 72f), Vector2.zero);
            _modePillText = CreateText(_modeNoShuffleBadge.transform, "Label", "天劫不洗牌", 18, TextAnchor.MiddleCenter, new Color(0.99f, 0.92f, 0.68f, 1f));
            _modePillText.rectTransform.anchorMin = new Vector2(0.22f, 0.10f);
            _modePillText.rectTransform.anchorMax = new Vector2(0.94f, 0.90f);
            _modePillText.rectTransform.offsetMin = Vector2.zero;
            _modePillText.rectTransform.offsetMax = Vector2.zero;
            _modeNoShuffleBadge.SetActive(false);

            // Table Top-Right Spectating Status Pill Badge (text-free art plate + dynamic crisp text)
            _spectatorTopBadge = new GameObject("SpectatorTopBadge", typeof(RectTransform), typeof(Image));
            _spectatorTopBadge.transform.SetParent(_tableLayer.transform, false);
            _spectatorTopBadgeImg = _spectatorTopBadge.GetComponent<Image>();
            _spectatorTopBadgeImg.preserveAspect = true;
            _spectatorTopBadgeImg.raycastTarget = false;
            Place(_spectatorTopBadge.GetComponent<RectTransform>(), new Vector2(0.895f, 0.875f), new Vector2(226f, 70f), Vector2.zero);
            var spTopLbl = CreateText(_spectatorTopBadge.transform, "Label", "实时观战中", 20, TextAnchor.MiddleCenter, new Color(0.86f, 0.99f, 0.92f, 1f));
            spTopLbl.rectTransform.anchorMin = new Vector2(0.24f, 0.10f);
            spTopLbl.rectTransform.anchorMax = new Vector2(0.92f, 0.90f);
            spTopLbl.rectTransform.offsetMin = Vector2.zero;
            spTopLbl.rectTransform.offsetMax = Vector2.zero;
            _spectatorTopBadge.SetActive(false);

            // Live Treasure Bowl (聚宝盆) Pot Display below CardCounterStrip (uses text-free badge-cny-pot + icon-cny-treasure-bowl)
            _potBadge = CreatePanel(_tableLayer.transform, "TreasurePotBadge", new Color(0.14f, 0.08f, 0.05f, 0.88f));
            _potBadgeBg = _potBadge.GetComponent<Image>();
            _potBadgeBg.preserveAspect = true;
            Place(_potBadge.GetComponent<RectTransform>(), new Vector2(0.5f, 0.815f), new Vector2(360f, 64f), Vector2.zero);
            var potIcGo = new GameObject("PotIcon", typeof(RectTransform), typeof(Image));
            potIcGo.transform.SetParent(_potBadge.transform, false);
            _potIconImg = potIcGo.GetComponent<Image>();
            _potIconImg.preserveAspect = true;
            _potIconImg.raycastTarget = false;
            Place(_potIconImg.rectTransform, new Vector2(0.14f, 0.54f), new Vector2(46f, 42f), Vector2.zero);
            _potText = CreateText(_potBadge.transform, "PotText", "聚宝盆彩金：+0 豆", 18, TextAnchor.MiddleCenter, new Color(0.99f, 0.90f, 0.52f, 1f));
            Place(_potText.rectTransform, new Vector2(0.57f, 0.56f), new Vector2(238f, 34f), Vector2.zero);
            _potBadge.SetActive(false);

            // Spectator banner
            _spectatorBanner = CreatePanel(_tableLayer.transform, "SpectatorBanner", new Color(0.12f, 0.25f, 0.30f, 0.88f));
            Place(_spectatorBanner.GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(540f, 54f), Vector2.zero);
            var spTxt = CreateText(_spectatorBanner.transform, "Text", "观战模式 · 实时同步三家公开出牌与明牌", 22, TextAnchor.MiddleCenter, Color.white);
            Stretch(spTxt.rectTransform);
            _spectatorBanner.SetActive(false);

            // 4 Seat Widgets (Slot 0=Me, 1=Right, 2=Left in 2P/3P OR Top/Across in 4P, 3=Left in 4P)
            _seatWidgets[0] = BuildSeatWidget("Seat_Me", new Vector2(0.11f, 0.30f), new Vector2(0.50f, 0.43f), new Vector2(0.50f, 0.28f));
            _seatWidgets[1] = BuildSeatWidget("Seat_Right", new Vector2(0.89f, 0.64f), new Vector2(0.67f, 0.62f), new Vector2(0.76f, 0.78f));
            _seatWidgets[2] = BuildSeatWidget("Seat_TopOrLeft", new Vector2(0.11f, 0.64f), new Vector2(0.33f, 0.62f), new Vector2(0.24f, 0.78f));
            _seatWidgets[3] = BuildSeatWidget("Seat_Left4P", new Vector2(0.11f, 0.56f), new Vector2(0.31f, 0.56f), new Vector2(0.24f, 0.71f));
            _seatWidgets[3].Root.SetActive(false);

            // Hand card fan container
            var handGo = new GameObject("HandContainer", typeof(RectTransform));
            handGo.transform.SetParent(_tableLayer.transform, false);
            _handContainer = handGo.GetComponent<RectTransform>();
            Place(_handContainer, new Vector2(0.52f, 0.14f), new Vector2(1460f, 230f), Vector2.zero);

            BuildActionBars();
            BuildQuickChatBar();

            // Center FX & Splash Badge overlay
            var fxGo = new GameObject("FxOverlay", typeof(RectTransform), typeof(DdzFxPlayer));
            fxGo.transform.SetParent(_tableLayer.transform, false);
            Stretch(fxGo.GetComponent<RectTransform>());
            _fxPlayer = fxGo.GetComponent<DdzFxPlayer>();
            _fxPlayer.Bind(_art);

            var splashGo = new GameObject("SplashBadge", typeof(RectTransform), typeof(Image));
            splashGo.transform.SetParent(_tableLayer.transform, false);
            _splashBadgeImg = splashGo.GetComponent<Image>();
            _splashBadgeImg.preserveAspect = true;
            _splashBadgeImg.raycastTarget = false;
            _splashBadgeImg.enabled = false;
            Place(_splashBadgeImg.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(420f, 260f), Vector2.zero);
            _splashBadgeText = CreateText(splashGo.transform, "SplashOverlayText", "", 24, TextAnchor.MiddleCenter, new Color(0.99f, 0.93f, 0.68f, 1f));
            _splashBadgeText.enabled = false;
            Place(_splashBadgeText.rectTransform, new Vector2(0.5f, 0.25f), new Vector2(280f, 54f), Vector2.zero);

            // Reconnect Banner (with full-screen click-blocking dim scrim + Daoist reconnect icon)
            _reconnectBanner = CreatePanel(_tableLayer.transform, "ReconnectBannerScrim", new Color(0.02f, 0.04f, 0.04f, 0.60f));
            var recPanel = CreatePanel(_reconnectBanner.transform, "ReconnectBanner", new Color(0.22f, 0.08f, 0.08f, 0.92f));
            Place(recPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.55f), new Vector2(620f, 144f), Vector2.zero);
            var recIcGo = new GameObject("ReconnectIcon", typeof(RectTransform), typeof(Image));
            recIcGo.transform.SetParent(recPanel.transform, false);
            _reconnectIconImg = recIcGo.GetComponent<Image>();
            _reconnectIconImg.preserveAspect = true;
            _reconnectIconImg.raycastTarget = false;
            Place(_reconnectIconImg.rectTransform, new Vector2(0.11f, 0.5f), new Vector2(86f, 86f), Vector2.zero);
            var recTxt = CreateText(recPanel.transform, "RecTxt", "网络已断开，点击立即恢复牌桌座位与手牌", 21, TextAnchor.MiddleCenter, Color.white);
            Place(recTxt.rectTransform, new Vector2(0.56f, 0.72f), new Vector2(460f, 40f), Vector2.zero);
            var recBtn = CreateButton(recPanel.transform, "RecBtn", "立即断线重连", 22, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _reconnectBanner.SetActive(false);
                _session.ReconnectLastTable();
            }, primary: true);
            Place(recBtn.GetComponent<RectTransform>(), new Vector2(0.56f, 0.28f), new Vector2(230f, 52f), Vector2.zero);
            _reconnectBanner.SetActive(false);

            BuildSettleModal();
        }

        private SeatWidget BuildSeatWidget(string name, Vector2 anchorPos, Vector2 playedZonePos, Vector2 openHandPos)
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
            Place(plate.GetComponent<RectTransform>(), new Vector2(0.5f, 0.16f), new Vector2(226f, 92f), Vector2.zero);

            w.NameText = CreateText(plate.transform, "Name", "道友", 20, TextAnchor.MiddleCenter, Color.white);
            Place(w.NameText.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(210f, 28f), Vector2.zero);

            w.BeansText = CreateText(plate.transform, "Beans", "豆 10000", 17, TextAnchor.MiddleLeft, new Color(0.98f, 0.86f, 0.45f, 1f));
            Place(w.BeansText.rectTransform, new Vector2(0.32f, 0.44f), new Vector2(124f, 26f), Vector2.zero);

            var backGo = new GameObject("CardBackIcon", typeof(RectTransform), typeof(Image));
            backGo.transform.SetParent(plate.transform, false);
            w.CardBackIcon = backGo.GetComponent<Image>();
            w.CardBackIcon.preserveAspect = true;
            w.CardBackIcon.raycastTarget = false;
            Place(w.CardBackIcon.rectTransform, new Vector2(0.64f, 0.44f), new Vector2(22f, 30f), Vector2.zero);

            w.CountText = CreateText(plate.transform, "Count", "17 张", 17, TextAnchor.MiddleRight, new Color(0.68f, 0.96f, 0.84f, 1f));
            Place(w.CountText.rectTransform, new Vector2(0.84f, 0.44f), new Vector2(66f, 26f), Vector2.zero);

            w.StatusText = CreateText(plate.transform, "Status", "", 16, TextAnchor.MiddleCenter, new Color(0.95f, 0.75f, 0.45f, 1f));
            Place(w.StatusText.rectTransform, new Vector2(0.5f, 0.14f), new Vector2(204f, 24f), Vector2.zero);

            var rBadgeGo = new GameObject("RankBadge", typeof(RectTransform), typeof(Image));
            rBadgeGo.transform.SetParent(plate.transform, false);
            w.RankBadge = rBadgeGo.GetComponent<Image>();
            w.RankBadge.preserveAspect = true;
            w.RankBadge.raycastTarget = false;
            w.RankBadge.enabled = false;
            Place(w.RankBadge.rectTransform, new Vector2(0.06f, 1.02f), new Vector2(48f, 46f), Vector2.zero);

            var ohBadgeGo = new GameObject("OpenHandBadge", typeof(RectTransform), typeof(Image));
            ohBadgeGo.transform.SetParent(plate.transform, false);
            w.OpenHandBadge = ohBadgeGo.GetComponent<Image>();
            w.OpenHandBadge.preserveAspect = true;
            w.OpenHandBadge.raycastTarget = false;
            w.OpenHandBadge.enabled = false;
            Place(w.OpenHandBadge.rectTransform, new Vector2(0.94f, 1.02f), new Vector2(58f, 44f), Vector2.zero);

            var ohz = new GameObject($"{name}_OpenHandZone", typeof(RectTransform));
            ohz.transform.SetParent(_tableLayer.transform, false);
            w.OpenHandZone = ohz.GetComponent<RectTransform>();
            Place(w.OpenHandZone, openHandPos, new Vector2(460f, 82f), Vector2.zero);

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
            _waitingBar = CreatePanel(_tableLayer.transform, "WaitingBar", new Color(0.05f, 0.11f, 0.10f, 0.84f));
            Place(_waitingBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.40f), new Vector2(880f, 146f), Vector2.zero);

            _waitingStatusText = CreateText(_waitingBar.transform, "WaitStatus", "等待三位道友入座 (1/3)", 24, TextAnchor.MiddleCenter, Color.white);
            Place(_waitingStatusText.rectTransform, new Vector2(0.5f, 0.74f), new Vector2(840f, 40f), Vector2.zero);

            var readyBtn = CreateButton(_waitingBar.transform, "ReadyBtn", "取消准备", 20, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _session.SendReady(!_myReady);
            }, primary: false);
            _readyBtnText = readyBtn.GetComponentInChildren<Text>();
            Place(readyBtn.GetComponent<RectTransform>(), new Vector2(0.14f, 0.28f), new Vector2(180f, 56f), Vector2.zero);

            _preOpenHandBtn = CreateButton(_waitingBar.transform, "PreOpenHandBtn", "明牌开始 ×5", 19, () =>
            {
                _sfx.Play(DdzSfx.Bid);
                _session.SendOpenHand();
            }, primary: true);
            Place(_preOpenHandBtn.GetComponent<RectTransform>(), new Vector2(0.38f, 0.28f), new Vector2(196f, 56f), Vector2.zero);

            _inviteFriendBtn = CreateButton(_waitingBar.transform, "InviteFriendBtn", "邀请好友", 19, () =>
            {
                _sfx.Play(DdzSfx.Click);
                string code = !string.IsNullOrEmpty(_activeRoomCode) ? _activeRoomCode : (_session.LatestSnapshot != null ? _session.LatestSnapshot.TableId.ToString() : "");
                _platform?.InviteFriendToRoom(code, "道友请出牌 · 跨端联机开局", (ok, msg) => ShowToast(msg));
            }, primary: false);
            var invLbl = _inviteFriendBtn.GetComponentInChildren<Text>();
            if (invLbl != null)
            {
                invLbl.rectTransform.anchorMin = new Vector2(0.28f, 0f);
                invLbl.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            }
            var invIcGo = new GameObject("InviteIcon", typeof(RectTransform), typeof(Image));
            invIcGo.transform.SetParent(_inviteFriendBtn.transform, false);
            _inviteFriendIconImg = invIcGo.GetComponent<Image>();
            _inviteFriendIconImg.preserveAspect = true;
            _inviteFriendIconImg.raycastTarget = false;
            Place(_inviteFriendIconImg.rectTransform, new Vector2(0.17f, 0.5f), new Vector2(36f, 36f), Vector2.zero);
            Place(_inviteFriendBtn.GetComponent<RectTransform>(), new Vector2(0.62f, 0.28f), new Vector2(194f, 56f), Vector2.zero);

            var fillBtn = CreateButton(_waitingBar.transform, "FillBotsBtn", "一键补位开桌", 20, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _session.SendFillBots();
            }, primary: true);
            Place(fillBtn.GetComponent<RectTransform>(), new Vector2(0.86f, 0.28f), new Vector2(198f, 56f), Vector2.zero);

            _swapThreeBar = CreatePanel(_tableLayer.transform, "SwapThreeBar", new Color(0.05f, 0.11f, 0.10f, 0.86f));
            Place(_swapThreeBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.34f), new Vector2(680f, 118f), Vector2.zero);
            _swapThreePromptText = CreateText(_swapThreeBar.transform, "SwapPrompt", "疯狂换三张 · 请选择 3 张手牌与下家交换（已选 0/3）", 21, TextAnchor.MiddleCenter, new Color(0.99f, 0.92f, 0.68f, 1f));
            Place(_swapThreePromptText.rectTransform, new Vector2(0.5f, 0.75f), new Vector2(640f, 36f), Vector2.zero);
            _swapThreeConfirmBtn = CreateButton(_swapThreeBar.transform, "SwapConfirmBtn", "确认换三张", 22, SubmitSwapThreeCards, primary: true);
            Place(_swapThreeConfirmBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.28f), new Vector2(240f, 54f), Vector2.zero);
            _swapThreeBar.SetActive(false);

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

            _doubleBar = new GameObject("DoubleBar", typeof(RectTransform));
            _doubleBar.transform.SetParent(_tableLayer.transform, false);
            Place(_doubleBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.31f), new Vector2(720f, 76f), Vector2.zero);
            var d0 = CreateButton(_doubleBar.transform, "Double0", "不加倍", 23, () => _session.SendDouble(DoubleChoice.DoubleNone), primary: false);
            Place(d0.GetComponent<RectTransform>(), new Vector2(0.18f, 0.5f), new Vector2(190f, 64f), Vector2.zero);
            var d2 = CreateButton(_doubleBar.transform, "Double2", "加倍 ×2", 23, () => _session.SendDouble(DoubleChoice.DoubleX2), primary: true);
            Place(d2.GetComponent<RectTransform>(), new Vector2(0.50f, 0.5f), new Vector2(190f, 64f), Vector2.zero);
            var d4 = CreateButton(_doubleBar.transform, "Double4", "超级加倍 ×4", 23, () => _session.SendDouble(DoubleChoice.DoubleSuperX4), primary: true);
            Place(d4.GetComponent<RectTransform>(), new Vector2(0.82f, 0.5f), new Vector2(210f, 64f), Vector2.zero);

            // Landlord Counter-Double ("回敬反加倍 ×2") bar shown ONLY to Landlord when Farmers doubled!
            _redoubleBar = CreatePanel(_tableLayer.transform, "RedoubleBar", new Color(0.14f, 0.06f, 0.06f, 0.90f));
            Place(_redoubleBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.34f), new Vector2(680f, 124f), Vector2.zero);
            var rdPrompt = CreateText(_redoubleBar.transform, "RedoublePrompt", "农民已加倍挑衅！地主可免费回敬「反加倍 ×2」", 22, TextAnchor.MiddleCenter, new Color(0.99f, 0.91f, 0.60f, 1f));
            Place(rdPrompt.rectTransform, new Vector2(0.5f, 0.76f), new Vector2(640f, 36f), Vector2.zero);
            var rdNo = CreateButton(_redoubleBar.transform, "RedoubleNo", "不反加", 22, () => _session.SendDouble(DoubleChoice.DoubleNone), primary: false);
            Place(rdNo.GetComponent<RectTransform>(), new Vector2(0.30f, 0.28f), new Vector2(210f, 56f), Vector2.zero);
            var rdYes = CreateButton(_redoubleBar.transform, "RedoubleConfirm", "回敬反加倍 ×2", 22, () => _session.SendDouble(DoubleChoice.DoubleRedoubleX2), primary: true);
            Place(rdYes.GetComponent<RectTransform>(), new Vector2(0.70f, 0.28f), new Vector2(240f, 56f), Vector2.zero);
            _redoubleBar.SetActive(false);

            _playBar = new GameObject("PlayBar", typeof(RectTransform));
            _playBar.transform.SetParent(_tableLayer.transform, false);
            Place(_playBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0.32f), new Vector2(960f, 106f), Vector2.zero);

            _playHintLabel = CreateText(_playBar.transform, "PlayTurnLabel", "", 22, TextAnchor.MiddleCenter, new Color(0.98f, 0.92f, 0.72f, 1f));
            Place(_playHintLabel.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(540f, 34f), Vector2.zero);

            _puzzleUndoBtn = CreateButton(_playBar.transform, "PuzzleUndoBtn", "免费悔牌", 20, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _session.SendUndoPuzzleMove();
            }, primary: false);
            Place(_puzzleUndoBtn.GetComponent<RectTransform>(), new Vector2(0.08f, 0.32f), new Vector2(138f, 58f), Vector2.zero);
            _puzzleUndoBtn.gameObject.SetActive(false);

            _passBtn = CreateButton(_playBar.transform, "PassBtn", "不出", 24, () =>
            {
                ClearSelection();
                _session.SendPass();
            }, primary: false);
            Place(_passBtn.GetComponent<RectTransform>(), new Vector2(0.28f, 0.32f), new Vector2(170f, 62f), Vector2.zero);

            _hintBtn = CreateButton(_playBar.transform, "HintBtn", "提示", 24, () =>
            {
                _sfx.Play(DdzSfx.CardSelect);
                ApplyNextHint();
            }, primary: false);
            Place(_hintBtn.GetComponent<RectTransform>(), new Vector2(0.50f, 0.32f), new Vector2(170f, 62f), Vector2.zero);

            _playBtn = CreateButton(_playBar.transform, "PlayBtn", "出牌", 24, SubmitSelectedCards, primary: true);
            Place(_playBtn.GetComponent<RectTransform>(), new Vector2(0.72f, 0.32f), new Vector2(180f, 62f), Vector2.zero);

            _puzzleRestartBtn = CreateButton(_playBar.transform, "PuzzleRestartBtn", "重开本关", 20, () =>
            {
                _sfx.Play(DdzSfx.Click);
                if (!string.IsNullOrEmpty(_activePuzzleId))
                    _session.StartPuzzleAndConnect(_playerId, _nickname, _activePuzzleId, _characterId, _costumeId);
            }, primary: false);
            Place(_puzzleRestartBtn.GetComponent<RectTransform>(), new Vector2(0.92f, 0.32f), new Vector2(138f, 58f), Vector2.zero);
            _puzzleRestartBtn.gameObject.SetActive(false);
        }

        private void BuildQuickChatBar()
        {
            var chatRow = new GameObject("QuickChatBar", typeof(RectTransform));
            chatRow.transform.SetParent(_tableLayer.transform, false);
            Place(chatRow.GetComponent<RectTransform>(), new Vector2(0.885f, 0.245f), new Vector2(236f, 296f), Vector2.zero);

            for (int i = 0; i < QuickChats.Length; i++)
            {
                var q = QuickChats[i];
                var btn = CreateButton(chatRow.transform, $"Chat_{q.Id}", q.Text, 15, () => _session.SendChat(q.Id, q.Expr, q.Text), primary: false);
                Place(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.91f - i * 0.165f), new Vector2(226f, 40f), Vector2.zero);
            }

            // Free 0-stat interactive table emotes row ("元宝 / 桃花 / 碰杯 / 雷符")!
            for (int i = 0; i < TableEmotes.Length; i++)
            {
                var em = TableEmotes[i];
                var btn = CreateButton(chatRow.transform, $"Emote_{em.Id}", em.Label, 14, () =>
                {
                    int target = _mySeat >= 0 ? (_mySeat + 1) % Mathf.Max(2, _requiredSeats) : 1;
                    _session.SendChat(0, "laugh", em.Text, target, em.Id);
                }, primary: i == 0);
                Place(btn.GetComponent<RectTransform>(), new Vector2(0.13f + i * 0.246f, 0.23f), new Vector2(54f, 42f), Vector2.zero);
            }

            // Table-wide social celebration buttons kept cleanly inside QuickChatBar bounds
            var castCelebBtn = CreateButton(chatRow.transform, "CastCelebrationBtn", "撒喜气", 15, TriggerCastTableCelebration, primary: true);
            Place(castCelebBtn.GetComponent<RectTransform>(), new Vector2(0.26f, 0.08f), new Vector2(106f, 38f), Vector2.zero);
            _claimCelebrationBtn = CreateButton(chatRow.transform, "ClaimCelebrationBtn", "领喜气豆", 15, TriggerClaimTableCelebration, primary: true);
            Place(_claimCelebrationBtn.GetComponent<RectTransform>(), new Vector2(0.74f, 0.08f), new Vector2(106f, 38f), Vector2.zero);
            _claimCelebrationBtn.gameObject.SetActive(false);
        }

        private void TriggerCastTableCelebration()
        {
            string itemId = "celeb_candy";
            if (_celebrationBag.TryGetValue("celeb_ingot_rain", out int c3) && c3 > 0) itemId = "celeb_ingot_rain";
            else if (_celebrationBag.TryGetValue("celeb_firecracker", out int c2) && c2 > 0) itemId = "celeb_firecracker";
            StartCoroutine(CreateHttp().CastTableCelebration(_playerId, itemId, (resp, err) =>
            {
                if (resp != null && resp.Ok)
                {
                    if (resp.Profile?.CelebrationBag != null)
                    {
                        _celebrationBag.Clear();
                        foreach (var kv in resp.Profile.CelebrationBag) _celebrationBag[kv.Key] = kv.Value;
                    }
                    ShowToast($"已燃放全桌同乐喜气！剩余 {resp.RemainingCount} 个");
                }
                else ShowToast(resp?.Err ?? err ?? "背包暂无喜气礼盒，可在商城选购");
            }));
        }

        private void TriggerClaimTableCelebration()
        {
            if (string.IsNullOrEmpty(_lastCelebrationId)) { ShowToast("当前暂无可领的全桌喜气"); return; }
            StartCoroutine(CreateHttp().ClaimTableCelebration(_playerId, _lastCelebrationId, (resp, err) =>
            {
                if (resp != null && resp.Ok)
                {
                    _sfx.Play(DdzSfx.Win);
                    if (resp.Profile != null) { _myBeans = resp.Profile.Beans; UpdateProfileBarText(); }
                    if (_claimCelebrationBtn != null) _claimCelebrationBtn.gameObject.SetActive(false);
                    ShowToast($"沾喜气成功！+{resp.RewardBeans} 豆（本周剩余喜气上限 {resp.WeeklyRemainingCap}）");
                }
                else ShowToast(resp?.Err ?? err ?? "领取失败");
            }));
        }

        private void BuildSettleModal()
        {
            _settleModal = CreatePanel(_tableLayer.transform, "SettleModalScrim", new Color(0.02f, 0.05f, 0.05f, 0.62f));
            var settlePanel = CreatePanel(_settleModal.transform, "SettleModal", new Color(0.04f, 0.09f, 0.09f, 0.93f));
            Place(settlePanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.52f), new Vector2(780f, 480f), Vector2.zero);

            var winBannerGo = new GameObject("SettleWinBanner", typeof(RectTransform), typeof(Image));
            winBannerGo.transform.SetParent(settlePanel.transform, false);
            _settleWinBannerImg = winBannerGo.GetComponent<Image>();
            _settleWinBannerImg.preserveAspect = true;
            _settleWinBannerImg.raycastTarget = false;
            _settleWinBannerImg.enabled = false;
            Place(_settleWinBannerImg.rectTransform, new Vector2(0.5f, 0.93f), new Vector2(390f, 150f), Vector2.zero);

            var sRankGo = new GameObject("SettleRankBadge", typeof(RectTransform), typeof(Image));
            sRankGo.transform.SetParent(settlePanel.transform, false);
            _settleRankBadgeImg = sRankGo.GetComponent<Image>();
            _settleRankBadgeImg.preserveAspect = true;
            _settleRankBadgeImg.raycastTarget = false;
            _settleRankBadgeImg.enabled = false;
            Place(_settleRankBadgeImg.rectTransform, new Vector2(0.14f, 0.86f), new Vector2(74f, 70f), Vector2.zero);

            _settleTitleText = CreateText(settlePanel.transform, "SettleTitle", "对局结算", 40, TextAnchor.MiddleCenter, new Color(0.99f, 0.89f, 0.55f, 1f));
            Place(_settleTitleText.rectTransform, new Vector2(0.53f, 0.86f), new Vector2(560f, 64f), Vector2.zero);

            _settleDetailText = CreateText(settlePanel.transform, "SettleDetail", "", 22, TextAnchor.UpperCenter, Color.white);
            Place(_settleDetailText.rectTransform, new Vector2(0.5f, 0.50f), new Vector2(700f, 250f), Vector2.zero);

            var againBtn = CreateButton(settlePanel.transform, "PlayAgain", "再来一局", 22, () =>
            {
                _sfx.Play(DdzSfx.Click);
                _settleModal.SetActive(false);
                if (_settleJjCanContinue)
                {
                    _settleJjCanContinue = false;
                    _session.SendLeaveTable();
                    _session.NextJJCupHandAndConnect(_playerId, _nickname, _characterId, _costumeId);
                }
                else if (_settleCanAdvance)
                {
                    _settleCanAdvance = false;
                    _session.SendLeaveTable();
                    _session.AdvanceTournamentAndConnect(_playerId, _nickname, _characterId, _costumeId);
                }
                else if (!string.IsNullOrEmpty(_activePuzzleId))
                {
                    _session.StartPuzzleAndConnect(_playerId, _nickname, _activePuzzleId, _characterId, _costumeId);
                }
                else
                {
                    _session.SendReady(true);
                }
            }, primary: true);
            _settleAgainBtnText = againBtn.GetComponentInChildren<Text>();
            Place(againBtn.GetComponent<RectTransform>(), new Vector2(0.31f, 0.13f), new Vector2(256f, 60f), Vector2.zero);

            var exitBtn = CreateButton(settlePanel.transform, "ExitToLobby", "返回大厅", 22, () =>
            {
                _sfx.Play(DdzSfx.Click);
                if (_settleCanAdvance)
                {
                    TriggerTournamentCashout(returnToLobby: true);
                    return;
                }
                _settleJjCanContinue = false;
                _settleModal.SetActive(false);
                _session.SendLeaveTable();
                _session.Disconnect(notify: false);
                ShowLayer(loading: false, lobby: true, table: false);
                RefreshLobbyProfile();
            }, primary: false);
            _settleExitBtnText = exitBtn.GetComponentInChildren<Text>();
            Place(exitBtn.GetComponent<RectTransform>(), new Vector2(0.69f, 0.13f), new Vector2(256f, 60f), Vector2.zero);

            _settleModal.SetActive(false);
        }

        private void BuildToastBanner()
        {
            var go = CreatePanel(_safeRoot, "ToastBanner", new Color(0.05f, 0.11f, 0.10f, 0.90f));
            Place(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.78f), new Vector2(780f, 52f), Vector2.zero);
            _bannerToastText = CreateText(go.transform, "ToastText", "", 22, TextAnchor.MiddleCenter, new Color(0.99f, 0.92f, 0.70f, 1f));
            Stretch(_bannerToastText.rectTransform);
            go.SetActive(false);
        }

        private void ApplyLoadedArtToUI()
        {
            if (_art.RuntimeIndex?.scenes != null)
            {
                string key = (_cnyTheme && _art.RuntimeIndex.scenes.ContainsKey("cny-lobby")) ? "cny-lobby" : "lobby";
                if (_art.RuntimeIndex.scenes.TryGetValue(key, out string lobbyPath))
                {
                    ApplyStandaloneSprite(_lobbyBg, lobbyPath);
                }
            }
            if (_art.RuntimeIndex?.brand != null && _art.RuntimeIndex.brand.TryGetValue("title", out string logoPath))
            {
                ApplyStandaloneSprite(_lobbyLogo, logoPath);
            }
            foreach (var kv in _dockIcons)
            {
                Sprite sp = _art.GetAtlasSprite(kv.Key);
                if (sp != null && kv.Value != null) { kv.Value.sprite = sp; kv.Value.color = Color.white; }
            }
            foreach (var kv in _tierIcons)
            {
                string[] parts = kv.Key.Split('|');
                string primaryId = parts.Length > 1 ? parts[1] : kv.Key;
                string fallbackId = parts.Length > 2 ? parts[2] : "classic";
                Sprite sp = _art.GetAtlasSprite(primaryId) ?? _art.GetAtlasSprite(fallbackId);
                if (sp != null && kv.Value != null) { kv.Value.sprite = sp; kv.Value.color = Color.white; }
            }
            if (_reliefBtnIconImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("icon-relief-beans");
                if (sp != null) { _reliefBtnIconImg.sprite = sp; _reliefBtnIconImg.color = Color.white; }
            }
            if (_journeyBtnIconImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("icon-journey-pass") ?? _art.GetAtlasSprite("season");
                if (sp != null) { _journeyBtnIconImg.sprite = sp; _journeyBtnIconImg.color = Color.white; }
            }
            if (_voluntaryAdIconImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("icon-ad-free-card") ?? _art.GetAtlasSprite("gift");
                if (sp != null) { _voluntaryAdIconImg.sprite = sp; _voluntaryAdIconImg.color = Color.white; }
            }
            if (_modeNoShuffleBadgeImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("badge-mode-noshuffle");
                if (sp != null) { _modeNoShuffleBadgeImg.sprite = sp; _modeNoShuffleBadgeImg.color = Color.white; }
            }
            if (_spectatorTopBadgeImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("badge-spectating");
                if (sp != null) { _spectatorTopBadgeImg.sprite = sp; _spectatorTopBadgeImg.color = Color.white; }
            }
            if (_reconnectIconImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("icon-reconnect");
                if (sp != null) { _reconnectIconImg.sprite = sp; _reconnectIconImg.color = Color.white; }
            }
            if (_potIconImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("icon-cny-treasure-bowl") ?? _art.GetAtlasSprite("icon-relief-beans");
                if (sp != null) { _potIconImg.sprite = sp; _potIconImg.color = Color.white; }
            }
            if (_potBadgeBg != null)
            {
                Sprite sp = _art.GetAtlasSprite("badge-cny-pot") ?? _art.GetAtlasSprite("ui.controls.panel.png");
                if (sp != null) { _potBadgeBg.sprite = sp; _potBadgeBg.color = new Color(1f, 1f, 1f, 0.96f); }
            }
            if (_settleWinBannerImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("badge-cny-win");
                if (sp != null) _settleWinBannerImg.sprite = sp;
            }
            if (_inviteFriendIconImg != null)
            {
                Sprite sp = _art.GetAtlasSprite("share");
                if (sp != null) { _inviteFriendIconImg.sprite = sp; _inviteFriendIconImg.color = Color.white; }
            }
            RefreshSortButtonVisual();
            UpdateProfileBarText();
            Sprite ohSmall = _art.GetAtlasSprite("badge-openhand-small");
            for (int i = 0; i < _seatWidgets.Length; i++)
            {
                if (_seatWidgets[i]?.OpenHandBadge != null && ohSmall != null)
                    _seatWidgets[i].OpenHandBadge.sprite = ohSmall;
            }

            _lobbyHeroRig?.SetActor(_characterId, _costumeId);
            RefreshThemeAndCardBacks();
            RefreshBottomCards(null);

            // Wire all remaining Daoist UI panel/window/dialog/input/progress/toast skins from atlas.json
            ApplyPanelSkin("LobbyRightPanel", "window-wide", new Color(1f, 1f, 1f, 0.94f));
            ApplyPanelSkin("FeatureModal", "window-wide", new Color(1f, 1f, 1f, 0.97f));
            ApplyPanelSkin("SettleModal", "dialog", new Color(1f, 1f, 1f, 0.97f));
            ApplyPanelSkin("WaitingBar", "dialog", new Color(1f, 1f, 1f, 0.94f));
            ApplyPanelSkin("SwapThreeBar", "dialog", new Color(1f, 1f, 1f, 0.94f));
            ApplyPanelSkin("RedoubleBar", "dialog", new Color(1f, 1f, 1f, 0.96f));
            ApplyPanelSkin("ReconnectBanner", "dialog", new Color(1f, 1f, 1f, 0.96f));
            ApplyPanelSkin("ToastBanner", "toast", new Color(1f, 1f, 1f, 0.95f));
            ApplyPanelSkin("TopHud", "ui.controls.panel.png", new Color(1f, 1f, 1f, 0.90f));
            ApplyPanelSkin("LobbyTopStrip", "ui.controls.panel.png", new Color(1f, 1f, 1f, 0.90f));
            ApplyPanelSkin("LobbyDock", "ui.controls.panel.png", new Color(1f, 1f, 1f, 0.92f));
            ApplyPanelSkin("CardCounterStrip", "ui.controls.panel.png", new Color(1f, 1f, 1f, 0.88f));
            foreach (var w in _seatWidgets)
            {
                Transform plate = w?.Root?.transform.Find("InfoPlate");
                Sprite panelSp = _art.GetAtlasSprite("ui.controls.panel.png");
                if (plate != null && panelSp != null)
                {
                    var img = plate.GetComponent<Image>();
                    if (img != null) ApplySpriteAutoSliced(img, panelSp, new Color(1f, 1f, 1f, 0.92f), 2.2f);
                    foreach (var pt in plate.GetComponentsInChildren<Text>(includeInactive: true))
                        pt.color = new Color(0.22f, 0.13f, 0.07f, 1f);
                }
            }
            Sprite inputSp = _art.GetAtlasSprite("ui.controls.input-normal.png");
            if (inputSp != null)
            {
                foreach (var inp in GetComponentsInChildren<InputField>(includeInactive: true))
                {
                    var img = inp.GetComponent<Image>();
                    if (img != null) ApplySpriteAutoSliced(img, inputSp, Color.white, 2.2f);
                    if (inp.textComponent != null) inp.textComponent.color = new Color(0.20f, 0.12f, 0.07f, 1f);
                    if (inp.placeholder is Text phTxt) phTxt.color = new Color(0.46f, 0.36f, 0.26f, 0.85f);
                }
            }
            Sprite progSp = _art.GetAtlasSprite("ui.controls.progress.png");
            if (progSp != null && _loadingBarFill != null) { _loadingBarFill.sprite = progSp; _loadingBarFill.color = Color.white; }
            Sprite ringSp = _art.GetAtlasSprite("loading-ring");
            if (ringSp != null && _loadingRingImg != null) { _loadingRingImg.sprite = ringSp; _loadingRingImg.enabled = true; }

            foreach (var btn in GetComponentsInChildren<Button>(includeInactive: true))
            {
                bool isPrimary = btn.name.StartsWith("Tier") || btn.name.Contains("Play") || btn.name.Contains("Fill") ||
                                 btn.name.Contains("Double2") || btn.name.Contains("Double4") || btn.name.Contains("OpenHand") ||
                                 btn.name.Contains("RedoubleConfirm") || btn.name.Contains("Relief") || btn.name.Contains("RecBtn") ||
                                 btn.name == "SwapConfirmBtn" || btn.name == "Dock_tournament" || btn.name == "JourneyPassBtn" ||
                                 btn.name == "Emote_ingot" || btn.name == "Bid_1" || btn.name == "Bid_2" || btn.name == "Bid_3";
                ApplySingleButtonSkin(btn, isPrimary);
            }
        }

        private static void ApplySpriteAutoSliced(Image img, Sprite sp, Color tint, float ppuMult = 1.8f)
        {
            if (img == null || sp == null) return;
            img.sprite = sp;
            img.color = tint;
            if (sp.border.sqrMagnitude > 0.01f)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = ppuMult;
            }
            else
            {
                img.type = Image.Type.Simple;
            }
        }

        private void ApplyPanelSkin(string objectName, string atlasId, Color tint)
        {
            Sprite sp = _art?.GetAtlasSprite(atlasId);
            if (sp == null) return;
            Color inkDark = new Color(0.22f, 0.13f, 0.07f, 1f);
            Color inkJade = new Color(0.10f, 0.36f, 0.25f, 1f);
            foreach (var img in GetComponentsInChildren<Image>(includeInactive: true))
            {
                if (img.gameObject.name == objectName)
                {
                    ApplySpriteAutoSliced(img, sp, tint, 1.8f);
                    // Recolor direct text children on light parchment panels for crisp readability
                    for (int i = 0; i < img.transform.childCount; i++)
                    {
                        var child = img.transform.GetChild(i);
                        var t = child.GetComponent<Text>();
                        if (t != null)
                        {
                            bool isAccent = child.name.Contains("Status") || child.name.Contains("Footer") || child.name.Contains("Counter");
                            t.color = isAccent ? inkJade : inkDark;
                        }
                    }
                }
            }
        }

        private void SortMyHand()
        {
            if (_comboSortMode) DdzCardRules.SortCardsByCombo(_myHand);
            else DdzCardRules.SortCardsDesc(_myHand);
        }

        private void RefreshSortButtonVisual()
        {
            if (_sortBtnText != null) _sortBtnText.text = _comboSortMode ? "牌型" : "点数";
            if (_sortBtnIconImg != null && _art != null)
            {
                Sprite sp = _art.GetAtlasSprite(_comboSortMode ? "icon-sort-combo" : "icon-sort-rank");
                if (sp != null) { _sortBtnIconImg.sprite = sp; _sortBtnIconImg.color = Color.white; }
            }
        }

        private void ApplySingleButtonSkin(Button btn, bool isPrimary)
        {
            if (btn == null || _art == null) return;
            var img = btn.GetComponent<Image>();
            if (img == null) return;
            string prefix = isPrimary ? "ui.controls.primary" : "ui.controls.secondary";
            Sprite norm = _art.GetAtlasSprite($"{prefix}-normal.png");
            if (norm == null) return;

            ApplySpriteAutoSliced(img, norm, Color.white, 2.2f);
            img.preserveAspect = false;

            var lbl = btn.GetComponentInChildren<Text>(includeInactive: true);
            if (lbl != null)
            {
                lbl.color = isPrimary ? new Color(1f, 0.97f, 0.86f, 1f) : new Color(0.24f, 0.14f, 0.08f, 1f);
                var sh = lbl.GetComponent<Shadow>();
                if (isPrimary)
                {
                    if (sh == null) sh = lbl.gameObject.AddComponent<Shadow>();
                    sh.effectColor = new Color(0.05f, 0.16f, 0.12f, 0.85f);
                    sh.effectDistance = new Vector2(1f, -1f);
                }
                else if (sh != null)
                {
                    Destroy(sh);
                }
            }

            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = _art.GetAtlasSprite($"{prefix}-highlight.png") ?? norm,
                pressedSprite = _art.GetAtlasSprite($"{prefix}-pressed.png") ?? norm,
                selectedSprite = _art.GetAtlasSprite($"{prefix}-highlight.png") ?? norm,
                disabledSprite = _art.GetAtlasSprite($"{prefix}-disabled.png") ?? norm
            };
        }

        private void UpdatePotDisplay(long potBeans)
        {
            if (_potBadge == null || _potText == null) return;
            bool show = string.IsNullOrEmpty(_activePuzzleId) && potBeans > 0;
            _potBadge.SetActive(show);
            if (show) _potText.text = $"聚宝盆彩金：+{potBeans} 豆";
        }

        private Sprite GetActiveCardBackSprite()
        {
            if (_art == null) return null;
            if (_equippedCardBack == "cardback_cny_gold" || _cnyTheme)
            {
                Sprite cnyBack = _art.GetAtlasSprite("card-back-cny");
                if (cnyBack != null) return cnyBack;
            }
            return _art.GetAtlasSprite("ui.cards-source.back-jade.png");
        }

        private void RefreshThemeAndCardBacks()
        {
            if (_art?.RuntimeIndex?.scenes != null && _lobbyBg != null)
            {
                string lobbyKey = (_cnyTheme && _art.RuntimeIndex.scenes.ContainsKey("cny-lobby")) ? "cny-lobby" : "lobby";
                if (_art.RuntimeIndex.scenes.TryGetValue(lobbyKey, out string lPath))
                {
                    ApplyStandaloneSprite(_lobbyBg, lPath);
                }
            }
            Sprite backSp = GetActiveCardBackSprite();
            for (int i = 0; i < _seatWidgets.Length; i++)
            {
                if (_seatWidgets[i]?.CardBackIcon != null && backSp != null)
                    _seatWidgets[i].CardBackIcon.sprite = backSp;
            }
            RefreshTableBackdrop();
            if (_landlordSeat < 0) RefreshBottomCards(null);
        }

        private void RefreshTableBackdrop()
        {
            if (_art?.RuntimeIndex == null) return;
            bool sharedCny = _roomSharedTableTheme == "theme_cny_fortune";
            bool sharedPeach = _roomSharedTableTheme == "theme_peach_garden";
            bool useCny = sharedCny || (!sharedPeach && _cnyTheme);
            bool usePeach = sharedPeach || (!useCny && _peachTable);

            string sceneKey = useCny && _art.RuntimeIndex.scenes.ContainsKey("cny-table")
                ? "cny-table"
                : (_nightScene ? "night" : "day");
            if (_art.RuntimeIndex.scenes.TryGetValue(sceneKey, out string sPath))
            {
                ApplyStandaloneSprite(_tableSceneBg, sPath);
            }
            string tableKey = useCny && _art.RuntimeIndex.tables.ContainsKey("cny-fortune")
                ? "cny-fortune"
                : (usePeach ? "peach" : "jade");
            if (_art.RuntimeIndex.tables.TryGetValue(tableKey, out string tPath))
            {
                ApplyStandaloneSprite(_tableSurfaceImg, tPath);
            }
        }

        private void TriggerTableShake(float trauma)
        {
            if (_reduceMotion) return;
            _shakeTrauma = Mathf.Clamp01(Mathf.Max(_shakeTrauma, trauma));
            for (int i = 0; i < _seatWidgets.Length; i++)
            {
                if (_seatWidgets[i]?.Rig != null && _seatWidgets[i].Root != null && _seatWidgets[i].Root.activeSelf)
                    _seatWidgets[i].Rig.TriggerReactionPunch(trauma * 0.14f);
            }
        }

        private void ApplyStandaloneSprite(Image target, string relPath)
        {
            if (target == null || _art == null || string.IsNullOrEmpty(relPath)) return;
            var cached = _art.GetCachedStandaloneSprite(relPath);
            if (cached != null)
            {
                target.sprite = cached;
                target.color = Color.white;
                return;
            }
            if (isActiveAndEnabled)
            {
                StartCoroutine(_art.LoadStandaloneSpriteAsync(relPath, sp =>
                {
                    if (sp != null && target != null)
                    {
                        target.sprite = sp;
                        target.color = Color.white;
                    }
                }));
            }
        }

        private static void StretchHorizontal(RectTransform rt, float normY, float height, float horizontalPadding)
        {
            rt.anchorMin = new Vector2(0f, normY);
            rt.anchorMax = new Vector2(1f, normY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(-horizontalPadding * 2f, height);
        }

        private void TriggerSplashBadge(string atlasId, string overlayText = null)
        {
            if (_splashBadgeImg == null || _art == null) return;
            Sprite sp = _art.GetAtlasSprite(atlasId);
            if (sp == null) return;
            _splashBadgeImg.sprite = sp;
            _splashBadgeImg.color = Color.white;
            _splashBadgeImg.enabled = true;
            if (_splashBadgeText != null)
            {
                bool hasText = !string.IsNullOrEmpty(overlayText);
                _splashBadgeText.text = overlayText ?? string.Empty;
                _splashBadgeText.color = new Color(0.99f, 0.93f, 0.68f, 1f);
                _splashBadgeText.enabled = hasText;
            }
            _splashTimer = 1.6f;
        }

        #endregion

        #region Gameplay Actions & Card Rendering

        private void SyncInputsToConfig()
        {
            if (_serverUrlInput != null && !string.IsNullOrWhiteSpace(_serverUrlInput.text))
                _session.httpBaseUrl = _serverUrlInput.text.Trim();
            if (_nicknameInput != null && !string.IsNullOrWhiteSpace(_nicknameInput.text))
            {
                _nickname = _nicknameInput.text.Trim();
                PlayerPrefs.SetString("ddz_nick", _nickname);
            }
        }

        private void StartClassicMatch(uint tierId)
        {
            _sfx.Play(DdzSfx.Click);
            SyncInputsToConfig();
            if (_lobbyStatusText != null) _lobbyStatusText.text = "正在连接联机牌桌服...";
            _session.QuickMatchAndConnect(_playerId, _nickname, tierId, _characterId, _costumeId);
        }

        private void CycleFriendRoomMode()
        {
            _sfx.Play(DdzSfx.Click);
            _friendModeIdx = (_friendModeIdx + 1) % FriendRoomModes.Length;
            if (_friendModeBtnText != null) _friendModeBtnText.text = $"玩法:{FriendRoomModes[_friendModeIdx].Label}";
            ShowToast($"好友房玩法已切换：{FriendRoomModes[_friendModeIdx].Label}");
        }

        private void StartCreateFriendRoom()
        {
            _sfx.Play(DdzSfx.Click);
            SyncInputsToConfig();
            var fm = FriendRoomModes[_friendModeIdx];
            if (_lobbyStatusText != null) _lobbyStatusText.text = $"正在创建【{fm.Label}】6 位房号好友房...";
            _session.CreateFriendRoomAndConnect(_playerId, _nickname, 100, _characterId, _costumeId, fm.Mode);
        }

        private void StartJoinFriendRoom()
        {
            _sfx.Play(DdzSfx.Click);
            SyncInputsToConfig();
            string code = _roomCodeInput != null ? _roomCodeInput.text.Trim() : string.Empty;
            if (code.Length != 6) { ShowToast("请输入 6 位好友房号"); return; }
            if (_lobbyStatusText != null) _lobbyStatusText.text = $"正在加入好友房 {code}...";
            _session.JoinFriendRoomAndConnect(_playerId, _nickname, code, _characterId, _costumeId);
        }

        private void RebuildHandCards()
        {
            DdzCardView.ResetSwipeState();
            for (int i = 0; i < _handViews.Count; i++)
                if (_handViews[i] != null) Destroy(_handViews[i].gameObject);
            _handViews.Clear();

            int n = _myHand.Count;
            if (_isSpectator || n == 0 || _handContainer == null) return;

            Sprite glow = _art.GetAtlasSprite("ui.cards-source.selection.png");
            var laiziRanks = GetActiveLaiziRanks();

            if (n <= 20)
            {
                float cardW = 132f;
                float cardH = 186f;
                float step = Mathf.Min(56f, n > 1 ? (1220f - cardW) / (n - 1) : 56f);
                float startX = -0.5f * step * (n - 1);
                for (int i = 0; i < n; i++)
                {
                    uint cid = _myHand[i];
                    var go = new GameObject($"Card_{cid}", typeof(RectTransform), typeof(Image), typeof(DdzCardView));
                    go.transform.SetParent(_handContainer, false);
                    var cv = go.GetComponent<DdzCardView>();
                    cv.Setup(cid, _art.GetCardSprite(cid), glow, new Vector2(cardW, cardH), new Vector2(startX + i * step, 10f), OnCardSelectionToggled);
                    cv.SetLaizi(DdzCardRules.IsLaiziCard(cid, laiziRanks), _font);
                    if (_selectedCards.Contains(cid)) cv.SetSelected(true, notify: false);
                    _handViews.Add(cv);
                }
            }
            else
            {
                // Double-row fan for 4-player two-deck hands (21..33 cards) so every card is crisp & tappable!
                int topCount = n / 2;
                int botCount = n - topCount;
                float cardW = 106f;
                float cardH = 148f;
                float topStep = Mathf.Min(60f, topCount > 1 ? (1220f - cardW) / (topCount - 1) : 60f);
                float topStartX = -0.5f * topStep * (topCount - 1);
                for (int i = 0; i < topCount; i++)
                {
                    uint cid = _myHand[i];
                    var go = new GameObject($"Card_{cid}", typeof(RectTransform), typeof(Image), typeof(DdzCardView));
                    go.transform.SetParent(_handContainer, false);
                    var cv = go.GetComponent<DdzCardView>();
                    cv.Setup(cid, _art.GetCardSprite(cid), glow, new Vector2(cardW, cardH), new Vector2(topStartX + i * topStep, 84f), OnCardSelectionToggled);
                    cv.SetLaizi(DdzCardRules.IsLaiziCard(cid, laiziRanks), _font);
                    if (_selectedCards.Contains(cid)) cv.SetSelected(true, notify: false);
                    _handViews.Add(cv);
                }
                float botStep = Mathf.Min(60f, botCount > 1 ? (1220f - cardW) / (botCount - 1) : 60f);
                float botStartX = -0.5f * botStep * (botCount - 1);
                for (int i = 0; i < botCount; i++)
                {
                    uint cid = _myHand[topCount + i];
                    var go = new GameObject($"Card_{cid}", typeof(RectTransform), typeof(Image), typeof(DdzCardView));
                    go.transform.SetParent(_handContainer, false);
                    var cv = go.GetComponent<DdzCardView>();
                    cv.Setup(cid, _art.GetCardSprite(cid), glow, new Vector2(cardW, cardH), new Vector2(botStartX + i * botStep, -6f), OnCardSelectionToggled);
                    cv.SetLaizi(DdzCardRules.IsLaiziCard(cid, laiziRanks), _font);
                    if (_selectedCards.Contains(cid)) cv.SetSelected(true, notify: false);
                    _handViews.Add(cv);
                }
            }
            ValidatePlayButton();
        }

        private void OnCardSelectionToggled(DdzCardView view)
        {
            _sfx.Play(DdzSfx.CardSelect);
            if (view.Selected) _selectedCards.Add(view.CardId);
            else _selectedCards.Remove(view.CardId);
            ValidatePlayButton();
        }

        private void OnSwipeGestureFinished(int touchedCount)
        {
            if (_isSpectator || _phase != TablePhase.PhasePlaying || _selectedCards.Count < 5) return;
            bool freeLead = _lastPlaySeat == -1 || _lastPlaySeat == _mySeat;
            CardEvaluation prev = freeLead ? new CardEvaluation(HandType.HandInvalid) : _lastPlayEval;
            var swiped = new List<uint>(_selectedCards);
            if (DdzCardRules.TryExtractSmartRun(swiped, prev, _activeMode == RoomMode.FourPlayer, GetActiveLaiziRanks(), out List<uint> bestRun, out string runLabel))
            {
                _selectedCards.Clear();
                foreach (uint c in bestRun) _selectedCards.Add(c);
                for (int i = 0; i < _handViews.Count; i++)
                    _handViews[i].SetSelected(_selectedCards.Contains(_handViews[i].CardId), notify: false);
                ValidatePlayButton();
                ShowToast(runLabel);
            }
        }

        private void ClearSelection()
        {
            _selectedCards.Clear();
            for (int i = 0; i < _handViews.Count; i++) _handViews[i].SetSelected(false, notify: false);
            ValidatePlayButton();
        }

        private void ApplyNextHint()
        {
            CardEvaluation prev = (_lastPlaySeat == -1 || _lastPlaySeat == _mySeat)
                ? new CardEvaluation(HandType.HandInvalid) : _lastPlayEval;

            if (_currentHints.Count == 0)
            {
                _currentHints = _activeMode == RoomMode.FourPlayer
                    ? DdzCardRules.FindHintsTwoDeck(_myHand, prev)
                    : DdzCardRules.FindHintsWithLaizi(_myHand, prev, GetActiveLaiziRanks());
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
                _handViews[i].SetSelected(_selectedCards.Contains(_handViews[i].CardId), notify: false);
            ValidatePlayButton();
        }

        private void SubmitSwapThreeCards()
        {
            if (_phase != TablePhase.PhaseSwapThree || _mySwapSubmitted || _selectedCards.Count != 3)
            {
                ShowToast("请先选中恰好 3 张要交换的手牌");
                return;
            }
            _sfx.Play(DdzSfx.PlayCard);
            var toSwap = new List<uint>(_selectedCards);
            DdzCardRules.SortCardsDesc(toSwap);
            _mySwapSubmitted = true;
            _session.SendSwapThree(toSwap);
            RefreshActionBars();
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
            if (_swapThreeBar != null && _phase == TablePhase.PhaseSwapThree)
            {
                if (_swapThreePromptText != null)
                    _swapThreePromptText.text = _mySwapSubmitted
                        ? "已提交换三张，等待其他道友确认..."
                        : $"疯狂换三张 · 请选择 3 张手牌与下家交换（已选 {_selectedCards.Count}/3）";
                if (_swapThreeConfirmBtn != null)
                    _swapThreeConfirmBtn.interactable = !_isSpectator && !_mySwapSubmitted && _selectedCards.Count == 3;
            }

            if (_playBtn == null) return;
            if (_isSpectator || _phase != TablePhase.PhasePlaying || _currentTurnSeat != _mySeat)
            {
                _playBtn.interactable = false;
                return;
            }
            bool freeLead = _lastPlaySeat == -1 || _lastPlaySeat == _mySeat;
            if (_passBtn != null) _passBtn.interactable = !freeLead;
            if (_selectedCards.Count == 0) { _playBtn.interactable = false; return; }
            CardEvaluation prev = freeLead ? new CardEvaluation(HandType.HandInvalid) : _lastPlayEval;
            if (_activeMode == RoomMode.FourPlayer)
            {
                var eval2 = DdzCardRules.ClassifyTwoDeck(new List<uint>(_selectedCards));
                _playBtn.interactable = eval2.Type != HandType.HandInvalid && (freeLead || DdzCardRules.CanBeatTwoDeck(prev, eval2));
            }
            else
            {
                var eval = DdzCardRules.ClassifyForBeatWithLaizi(new List<uint>(_selectedCards), prev, GetActiveLaiziRanks());
                _playBtn.interactable = eval.Type != HandType.HandInvalid;
            }
        }

        private void RefreshActionBars()
        {
            if (_openHandBtn != null)
            {
                bool canOpen = !_isSpectator && !_myOpenHand && _activeMode != RoomMode.Puzzle &&
                               (_phase == TablePhase.PhaseBidding || _phase == TablePhase.PhaseDoubling || _phase == TablePhase.PhaseRedoubling || _phase == TablePhase.PhasePlaying);
                _openHandBtn.gameObject.SetActive(canOpen);
                if (canOpen && _openHandBtnText != null)
                    _openHandBtnText.text = _phase == TablePhase.PhaseBidding ? "明牌抢攻 ×3" : "明牌 ×2";
            }
            if (_waitingBar != null) _waitingBar.SetActive(!_isSpectator && _phase == TablePhase.PhaseWaiting);
            if (_preOpenHandBtn != null)
            {
                _preOpenHandBtn.gameObject.SetActive(_activeMode != RoomMode.Puzzle);
                _preOpenHandBtn.interactable = !_myPreOpenHand;
                var pt = _preOpenHandBtn.GetComponentInChildren<Text>();
                if (pt != null) pt.text = _myPreOpenHand ? "已预约明牌×5" : "明牌开始 ×5";
            }
            if (_swapThreeBar != null) _swapThreeBar.SetActive(!_isSpectator && _phase == TablePhase.PhaseSwapThree);

            bool myBid = !_isSpectator && _phase == TablePhase.PhaseBidding && _currentTurnSeat == _mySeat;
            if (_bidBar != null)
            {
                _bidBar.SetActive(myBid);
                if (myBid)
                {
                    if (_grabMode)
                    {
                        bool isGrab = _grabCallerSeat >= 0;
                        _bidButtons[0].gameObject.SetActive(true);
                        _bidButtons[1].gameObject.SetActive(true);
                        _bidButtons[2].gameObject.SetActive(false);
                        _bidButtons[3].gameObject.SetActive(false);
                        var t0 = _bidButtons[0].GetComponentInChildren<Text>();
                        var t1 = _bidButtons[1].GetComponentInChildren<Text>();
                        if (t0 != null) t0.text = isGrab ? "不抢" : "不叫";
                        if (t1 != null)
                        {
                            if (!isGrab) t1.text = "叫地主";
                            else t1.text = _activeMode == RoomMode.TwoPlayer ? $"抢地主(让{_letCards + 1}牌)" : "抢地主 ×2";
                        }
                        _bidButtons[0].interactable = true;
                        _bidButtons[1].interactable = true;
                        Place(_bidButtons[0].GetComponent<RectTransform>(), new Vector2(0.34f, 0.5f), new Vector2(220f, 64f), Vector2.zero);
                        Place(_bidButtons[1].GetComponent<RectTransform>(), new Vector2(0.66f, 0.5f), new Vector2(240f, 64f), Vector2.zero);
                    }
                    else
                    {
                        string[] scoreLabels = { "不叫", "1 分", "2 分", "3 分" };
                        for (int s = 0; s < 4; s++)
                        {
                            _bidButtons[s].gameObject.SetActive(true);
                            Place(_bidButtons[s].GetComponent<RectTransform>(), new Vector2(0.14f + s * 0.24f, 0.5f), new Vector2(165f, 64f), Vector2.zero);
                            var ts = _bidButtons[s].GetComponentInChildren<Text>();
                            if (ts != null) ts.text = scoreLabels[s];
                            _bidButtons[s].interactable = s == 0 || s > _highestBid;
                        }
                    }
                }
            }
            if (_doubleBar != null) _doubleBar.SetActive(!_isSpectator && _phase == TablePhase.PhaseDoubling);
            if (_redoubleBar != null) _redoubleBar.SetActive(!_isSpectator && _phase == TablePhase.PhaseRedoubling && _mySeat == _landlordSeat);
            bool myPlay = !_isSpectator && _phase == TablePhase.PhasePlaying && _currentTurnSeat == _mySeat;
            bool isPuzzle = !_isSpectator && _activeMode == RoomMode.Puzzle;
            if (_playBar != null)
            {
                _playBar.SetActive(_phase == TablePhase.PhasePlaying);
                if (_passBtn != null) _passBtn.gameObject.SetActive(myPlay);
                if (_hintBtn != null) _hintBtn.gameObject.SetActive(myPlay);
                if (_playBtn != null) _playBtn.gameObject.SetActive(myPlay);
                if (_puzzleUndoBtn != null)
                {
                    _puzzleUndoBtn.gameObject.SetActive(isPuzzle);
                    _puzzleUndoBtn.interactable = _puzzleUndoCount > 0;
                    var ut = _puzzleUndoBtn.GetComponentInChildren<Text>();
                    if (ut != null) ut.text = _puzzleUndoCount > 0 ? $"悔牌({_puzzleUndoCount})" : "免费悔牌";
                }
                if (_puzzleRestartBtn != null) _puzzleRestartBtn.gameObject.SetActive(isPuzzle);
            }
            ValidatePlayButton();
        }

        private void RefreshBottomCards(IList<uint> cards)
        {
            Sprite back = GetActiveCardBackSprite();
            int showCount = _activeMode == RoomMode.Team2V2 ? 0 : (_activeMode == RoomMode.FourPlayer ? 8 : 3);
            for (int i = 0; i < _bottomCardImgs.Length; i++)
            {
                if (_bottomCardImgs[i] == null) continue;
                bool active = i < showCount;
                _bottomCardImgs[i].gameObject.SetActive(active);
                if (!active) continue;
                if (showCount == 8)
                    Place(_bottomCardImgs[i].rectTransform, new Vector2(0.405f + i * 0.025f, 0.5f), new Vector2(40f, 56f), Vector2.zero);
                else
                    Place(_bottomCardImgs[i].rectTransform, new Vector2(0.46f + i * 0.04f, 0.5f), new Vector2(56f, 78f), Vector2.zero);
                _bottomCardImgs[i].sprite = (cards != null && i < cards.Count) ? _art.GetCardSprite(cards[i]) : back;
            }
        }

        private void RefreshCardCounter()
        {
            if (_counterStripText == null) return;
            bool is2P = _activeMode == RoomMode.TwoPlayer;
            bool is4P = _activeMode == RoomMode.FourPlayer;
            int[] rem = DdzCardRules.ComputeRemainingCounter(_myHand, _playedHistory, exclude34: is2P, twoDecks: is4P);
            var sb = new StringBuilder(is4P ? "记牌器(108张)  " : (is2P ? "记牌器(46张)  " : "记牌器  "));
            int limit = is2P ? 13 : 15;
            for (int i = 0; i < limit; i++)
                sb.Append(DdzCardRules.CounterRankLabels[i]).Append(':').Append(rem[i]).Append("  ");
            _counterStripText.text = sb.ToString();
        }

        private void UpdateSeatCountLabel(SeatWidget w, int count)
        {
            if (w?.CountText == null) return;
            w.CountText.text = $"{count} 张";
            w.CountText.color = count > 0 && count <= 2
                ? new Color(1f, 0.35f, 0.30f, 1f)
                : new Color(0.68f, 0.96f, 0.84f, 1f);
        }

        private void UpdateSeatLayoutForCapacity()
        {
            if (_seatWidgets[0] == null || _seatWidgets[1] == null || _seatWidgets[2] == null || _seatWidgets[3] == null)
                return;
            bool is4 = _requiredSeats == 4;
            if (is4)
            {
                Place(_seatWidgets[0].Root.GetComponent<RectTransform>(), new Vector2(0.11f, 0.30f), new Vector2(230f, 290f), Vector2.zero);
                Place(_seatWidgets[0].PlayedZone, new Vector2(0.50f, 0.41f), new Vector2(560f, 130f), Vector2.zero);
                Place(_seatWidgets[0].OpenHandZone, new Vector2(0.50f, 0.27f), new Vector2(460f, 82f), Vector2.zero);

                Place(_seatWidgets[1].Root.GetComponent<RectTransform>(), new Vector2(0.89f, 0.56f), new Vector2(226f, 276f), Vector2.zero);
                Place(_seatWidgets[1].PlayedZone, new Vector2(0.69f, 0.56f), new Vector2(480f, 124f), Vector2.zero);
                Place(_seatWidgets[1].OpenHandZone, new Vector2(0.76f, 0.71f), new Vector2(400f, 78f), Vector2.zero);

                // Top / Across seat (2v2 Teammate or 4P Opposite Player) with wide partner open-hand strip right below!
                Place(_seatWidgets[2].Root.GetComponent<RectTransform>(), new Vector2(0.50f, 0.77f), new Vector2(216f, 232f), Vector2.zero);
                Place(_seatWidgets[2].PlayedZone, new Vector2(0.50f, 0.55f), new Vector2(520f, 120f), Vector2.zero);
                Place(_seatWidgets[2].OpenHandZone, new Vector2(0.50f, 0.65f), new Vector2(520f, 78f), Vector2.zero);

                Place(_seatWidgets[3].Root.GetComponent<RectTransform>(), new Vector2(0.11f, 0.56f), new Vector2(226f, 276f), Vector2.zero);
                Place(_seatWidgets[3].PlayedZone, new Vector2(0.31f, 0.56f), new Vector2(480f, 124f), Vector2.zero);
                Place(_seatWidgets[3].OpenHandZone, new Vector2(0.24f, 0.71f), new Vector2(400f, 78f), Vector2.zero);

                if (_potBadge != null) Place(_potBadge.GetComponent<RectTransform>(), new Vector2(0.76f, 0.815f), new Vector2(340f, 62f), Vector2.zero);
            }
            else
            {
                Place(_seatWidgets[0].Root.GetComponent<RectTransform>(), new Vector2(0.11f, 0.30f), new Vector2(230f, 290f), Vector2.zero);
                Place(_seatWidgets[0].PlayedZone, new Vector2(0.50f, 0.43f), new Vector2(560f, 130f), Vector2.zero);
                Place(_seatWidgets[0].OpenHandZone, new Vector2(0.50f, 0.28f), new Vector2(460f, 82f), Vector2.zero);

                Place(_seatWidgets[1].Root.GetComponent<RectTransform>(), new Vector2(0.89f, 0.64f), new Vector2(230f, 290f), Vector2.zero);
                Place(_seatWidgets[1].PlayedZone, new Vector2(0.67f, 0.62f), new Vector2(560f, 130f), Vector2.zero);
                Place(_seatWidgets[1].OpenHandZone, new Vector2(0.76f, 0.78f), new Vector2(460f, 82f), Vector2.zero);

                Place(_seatWidgets[2].Root.GetComponent<RectTransform>(), new Vector2(0.11f, 0.64f), new Vector2(230f, 290f), Vector2.zero);
                Place(_seatWidgets[2].PlayedZone, new Vector2(0.33f, 0.62f), new Vector2(560f, 130f), Vector2.zero);
                Place(_seatWidgets[2].OpenHandZone, new Vector2(0.24f, 0.78f), new Vector2(460f, 82f), Vector2.zero);

                _seatWidgets[3].Root.SetActive(false);
                if (_potBadge != null) Place(_potBadge.GetComponent<RectTransform>(), new Vector2(0.50f, 0.815f), new Vector2(360f, 64f), Vector2.zero);
            }
        }

        private void UpdateTurnRings()
        {
            for (int i = 0; i < _seatWidgets.Length; i++)
                if (_seatWidgets[i] != null) _seatWidgets[i].Rig.SetTurnActive(false);
            for (int s = 0; s < _requiredSeats; s++)
            {
                int rel = RelativeSlot(s);
                bool active = (_phase == TablePhase.PhaseBidding || _phase == TablePhase.PhasePlaying) && _currentTurnSeat == s;
                _seatWidgets[rel].Rig.SetTurnActive(active);
                if (active && _phase == TablePhase.PhasePlaying)
                    _seatWidgets[rel].Rig.PlayAction("think");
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
            float cw = 84f, ch = 118f;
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

        private void ShowOpenHandCards(SeatWidget w, IList<uint> cards)
        {
            ClearOpenHandZone(w);
            if (cards == null || cards.Count == 0 || w.OpenHandZone == null) return;
            int n = cards.Count;
            float cw = 52f, ch = 74f;
            float step = Mathf.Min(22f, n > 1 ? 360f / (n - 1) : 22f);
            float startX = -0.5f * step * (n - 1);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject($"Open_{cards[i]}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(w.OpenHandZone, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cw, ch);
                rt.anchoredPosition = new Vector2(startX + i * step, 0f);
                var img = go.GetComponent<Image>();
                img.sprite = _art.GetCardSprite(cards[i]);
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        private static void ClearOpenHandZone(SeatWidget w)
        {
            if (w.OpenHandZone == null) return;
            for (int i = w.OpenHandZone.childCount - 1; i >= 0; i--)
                Destroy(w.OpenHandZone.GetChild(i).gameObject);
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
            int cap = Mathf.Clamp(_requiredSeats, 2, 4);
            if (_mySeat < 0) return Mathf.Clamp(seatIndex, 0, cap - 1);
            return (seatIndex - _mySeat + cap) % cap;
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
