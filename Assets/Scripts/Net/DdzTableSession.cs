using System;
using System.Collections.Generic;
using Doudizhu.Proto;
using Google.Protobuf;
using UnityEngine;

namespace Doudizhu.Net
{
    /// <summary>
    /// High-level multiplayer Doudizhu table session MonoBehaviour.
    /// Supports classic matchmaking, friend rooms, spectating, endgame puzzles,
    /// open-hand (明牌), quick chat, and 1-click mid-round reconnect across all 5 platforms.
    /// </summary>
    public sealed class DdzTableSession : MonoBehaviour
    {
        [Header("Endpoints")]
        public string httpBaseUrl = "http://127.0.0.1:18082";
        public bool preferWebSocketOnNative = true;

        private IFramedTransport _transport;
        private IMessage _pendingHandshake;
        private string _lastEndpoint;
        private bool _lastUseWs;
        private float _heartbeatAccum;

        public bool IsConnected => _transport != null && _transport.IsConnected;
        public bool CanReconnect => _pendingHandshake != null && !string.IsNullOrEmpty(_lastEndpoint);
        public TableSnapshotNotify LatestSnapshot { get; private set; }

        public event Action<EnterTableResp> EnteredTable;
        public event Action<TableSnapshotNotify> SnapshotUpdated;
        public event Action<DealCardsNotify> CardsDealt;
        public event Action<SwapThreeNotify> SwapThreeUpdated;
        public event Action<BidNotify> BidUpdated;
        public event Action<DoubleNotify> DoubleUpdated;
        public event Action<OpenHandNotify> OpenHandUpdated;
        public event Action<UndoPuzzleMoveResp> UndoPuzzleResponded;
        public event Action<PlayCardsResp> PlayResponded;
        public event Action<PlayCardsNotify> CardsPlayed;
        public event Action<RoundSettleNotify> RoundSettled;
        public event Action<ChatNotify> ChatReceived;
        public event Action<string> SessionError;
        public event Action Disconnected;

        public void QuickMatchAndConnect(ulong playerId, string nickname, uint tierId = 1, string characterId = "daotong", string costumeId = "daotong_base")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.JoinClassicMatch(playerId, tierId, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "匹配失败，请确认斗地主服务端已启动");
                    return;
                }
                ConnectWithTicket(ticket, playerId, nickname, characterId, costumeId, tierId);
            }));
        }

        public void CreateFriendRoomAndConnect(ulong playerId, string nickname, long baseScore, string characterId = "daotong", string costumeId = "daotong_base", string mode = "friend")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.CreateFriendRoom(playerId, baseScore, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "创建好友房失败");
                    return;
                }
                ConnectWithTicket(ticket, playerId, nickname, characterId, costumeId, 0);
            }, mode));
        }

        public void JoinTournamentAndConnect(ulong playerId, string nickname, string tournamentId, string characterId = "daotong", string costumeId = "daotong_base")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.JoinTournament(playerId, tournamentId, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "报名仙门大奖赛失败");
                    return;
                }
                ConnectWithTicket(ticket, playerId, nickname, characterId, costumeId, 0);
            }));
        }

        public void AdvanceTournamentAndConnect(ulong playerId, string nickname, string characterId = "daotong", string costumeId = "daotong_base")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.AdvanceTournament(playerId, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "晋级下一轮失败");
                    return;
                }
                ConnectWithTicket(ticket, playerId, nickname, characterId, costumeId, 0);
            }));
        }

        public void JoinJJCupAndConnect(ulong playerId, string nickname, string cupId, string characterId = "daotong", string costumeId = "daotong_base")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.JoinJJCup(playerId, nickname, cupId, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "报名 JJ 打立出局赛失败");
                    return;
                }
                ConnectWithTicket(ticket, playerId, nickname, characterId, costumeId, 0);
            }));
        }

        public void NextJJCupHandAndConnect(ulong playerId, string nickname, string characterId = "daotong", string costumeId = "daotong_base")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.NextJJCupHand(playerId, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "进入 JJ 赛下一副失败");
                    return;
                }
                ConnectWithTicket(ticket, playerId, nickname, characterId, costumeId, 0);
            }));
        }

        public void JoinFriendRoomAndConnect(ulong playerId, string nickname, string roomCode, string characterId = "daotong", string costumeId = "daotong_base")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.JoinFriendRoom(playerId, roomCode, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "加入好友房失败");
                    return;
                }
                ConnectWithTicket(ticket, playerId, nickname, characterId, costumeId, 0);
            }));
        }

        public void SpectateTableAndConnect(ulong playerId, string nickname, ulong tableId)
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.JoinSpectate(playerId, tableId, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "进入观战失败");
                    return;
                }
                ticket.IsSpectator = true;
                ConnectWithTicket(ticket, playerId, nickname, "daotong", "daotong_base", 0);
            }));
        }

        public void StartPuzzleAndConnect(ulong playerId, string nickname, string puzzleId, string characterId = "daotong", string costumeId = "daotong_base")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.GetPuzzles(playerId, (resp, err) =>
            {
                if (!string.IsNullOrEmpty(err) || resp == null)
                {
                    SessionError?.Invoke(err ?? "获取残局入口失败");
                    return;
                }
                var req = new StartPuzzleReq
                {
                    PuzzleId = puzzleId ?? "puzzle_1",
                    PlayerId = playerId,
                    Nickname = nickname ?? string.Empty,
                    CharacterId = string.IsNullOrEmpty(characterId) ? "daotong" : characterId,
                    CostumeId = string.IsNullOrEmpty(costumeId) ? "daotong_base" : costumeId
                };
                OpenTransport(resp.TcpAddr, resp.WsUrl, req);
            }));
        }

        public void ConnectWithTicket(MatchTicketResponse ticket, ulong playerId, string nickname, string characterId, string costumeId, uint tierId = 1)
        {
            var enterReq = new EnterTableReq
            {
                TableId = ticket.TableId,
                RoomCode = ticket.RoomCode ?? string.Empty,
                PlayerId = playerId,
                Nickname = nickname ?? string.Empty,
                CharacterId = string.IsNullOrEmpty(characterId) ? "daotong" : characterId,
                CostumeId = string.IsNullOrEmpty(costumeId) ? "daotong_base" : costumeId,
                Ticket = ticket.Ticket ?? string.Empty,
                TierId = tierId,
                IsSpectator = ticket.IsSpectator
            };
            OpenTransport(ticket.TcpAddr, ticket.WsUrl, enterReq);
        }

        public void ReconnectLastTable()
        {
            if (!CanReconnect) return;
            Disconnect(notify: false);
            _transport = CreateTransport(_lastUseWs);
            WireTransport(_transport);
            _transport.Connect(_lastEndpoint);
        }

        private void OpenTransport(string tcpAddr, string wsUrl, IMessage handshake)
        {
            Disconnect(notify: false);
            _pendingHandshake = handshake;
#if UNITY_WEBGL && !UNITY_EDITOR
            _lastUseWs = true;
            _lastEndpoint = wsUrl;
#else
            _lastUseWs = preferWebSocketOnNative || string.IsNullOrEmpty(tcpAddr);
            _lastEndpoint = _lastUseWs ? wsUrl : tcpAddr;
#endif
            _transport = CreateTransport(_lastUseWs);
            WireTransport(_transport);
            _transport.Connect(_lastEndpoint);
        }

        private static IFramedTransport CreateTransport(bool useWs)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebSocketFramedTransport();
#else
            return useWs ? (IFramedTransport)new WebSocketFramedTransport() : new TcpFramedTransport();
#endif
        }

        private void WireTransport(IFramedTransport t)
        {
            t.Connected += OnTransportConnected;
            t.FrameReceived += OnFrameReceived;
            t.ErrorOccurred += err => SessionError?.Invoke(err);
            t.Closed += () => Disconnected?.Invoke();
        }

        public void SendBid(int score) => _transport?.Send(new BidReq { Score = score });
        public void SendSwapThree(IEnumerable<uint> cards)
        {
            var req = new SwapThreeReq();
            if (cards != null) req.Cards.AddRange(cards);
            _transport?.Send(req);
        }
        public void SendDouble(DoubleChoice choice) => _transport?.Send(new DoubleReq { Choice = choice });
        public void SendOpenHand() => _transport?.Send(new OpenHandReq());
        public void SendUndoPuzzleMove() => _transport?.Send(new UndoPuzzleMoveReq());
        public void SendPass() => _transport?.Send(new PlayCardsReq { Pass = true });
        public void SendReady(bool ready) => _transport?.Send(new ReadyReq { Ready = ready });
        public void SendLeaveTable() => _transport?.Send(new LeaveTableReq());
        public void SendTrusteeship(bool enabled) => _transport?.Send(new ToggleTrusteeshipReq { Enabled = enabled });
        public void SendFillBots() => _transport?.Send(new FillBotsReq());

        public void SendUpdateCosmetic(string characterId, string costumeId)
        {
            _transport?.Send(new UpdateCosmeticReq
            {
                CharacterId = characterId ?? string.Empty,
                CostumeId = costumeId ?? string.Empty
            });
        }

        public void SendChat(int presetId, string expression, string text, int targetSeat = -1, string emoteId = "")
        {
            _transport?.Send(new ChatReq
            {
                PresetId = presetId,
                Expression = expression ?? "smile",
                Text = text ?? string.Empty,
                TargetSeat = targetSeat,
                EmoteId = emoteId ?? string.Empty
            });
        }

        public void SendPlayCards(IEnumerable<uint> cards)
        {
            var req = new PlayCardsReq { Pass = false };
            if (cards != null) req.Cards.AddRange(cards);
            _transport?.Send(req);
        }

        public void Disconnect(bool notify = true)
        {
            if (_transport != null)
            {
                _transport.Dispose();
                _transport = null;
                if (notify) Disconnected?.Invoke();
            }
        }

        private void Update()
        {
            if (_transport == null) return;
            _transport.PumpMainThread();

            if (_transport.IsConnected)
            {
                _heartbeatAccum += Time.unscaledDeltaTime;
                if (_heartbeatAccum >= 10f)
                {
                    _heartbeatAccum = 0f;
                    _transport.Send(new PingReq { ClientUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() });
                }
            }
        }

        private void OnDestroy()
        {
            Disconnect(notify: false);
        }

        private void OnTransportConnected()
        {
            _heartbeatAccum = 0f;
            if (_pendingHandshake != null)
            {
                _transport?.Send(_pendingHandshake);
            }
        }

        private void OnFrameReceived(WireFrame frame)
        {
            switch (frame.TypeName)
            {
                case "doudizhu.EnterTableResp":
                    var enter = EnterTableResp.Parser.ParseFrom(frame.Payload);
                    if (enter.Snapshot != null) LatestSnapshot = enter.Snapshot;
                    EnteredTable?.Invoke(enter);
                    break;
                case "doudizhu.TableSnapshotNotify":
                    LatestSnapshot = TableSnapshotNotify.Parser.ParseFrom(frame.Payload);
                    SnapshotUpdated?.Invoke(LatestSnapshot);
                    break;
                case "doudizhu.DealCardsNotify":
                    CardsDealt?.Invoke(DealCardsNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.SwapThreeNotify":
                    SwapThreeUpdated?.Invoke(SwapThreeNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.BidNotify":
                    BidUpdated?.Invoke(BidNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.DoubleNotify":
                    DoubleUpdated?.Invoke(DoubleNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.OpenHandNotify":
                    OpenHandUpdated?.Invoke(OpenHandNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.UndoPuzzleMoveResp":
                    UndoPuzzleResponded?.Invoke(UndoPuzzleMoveResp.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.PlayCardsResp":
                    PlayResponded?.Invoke(PlayCardsResp.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.PlayCardsNotify":
                    CardsPlayed?.Invoke(PlayCardsNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.RoundSettleNotify":
                    RoundSettled?.Invoke(RoundSettleNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.ChatNotify":
                    ChatReceived?.Invoke(ChatNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.ErrorNotify":
                    var err = ErrorNotify.Parser.ParseFrom(frame.Payload);
                    SessionError?.Invoke($"[{err.Code}] {err.Message}");
                    break;
            }
        }
    }
}
