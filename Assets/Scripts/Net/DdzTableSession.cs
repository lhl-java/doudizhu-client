using System;
using System.Collections.Generic;
using Doudizhu.Proto;
using UnityEngine;

namespace Doudizhu.Net
{
    /// <summary>
    /// High-level multiplayer Doudizhu table session MonoBehaviour.
    /// Automatically selects WebSocketFramedTransport on WebGL / WeChat Mini-Game
    /// (and optionally across all 5 platforms for a unified WSS network path).
    /// </summary>
    public sealed class DdzTableSession : MonoBehaviour
    {
        [Header("Endpoints")]
        public string httpBaseUrl = "http://127.0.0.1:18082";
        public bool preferWebSocketOnNative = true;

        private IFramedTransport _transport;
        private EnterTableReq _pendingEnter;
        private float _heartbeatAccum;

        public bool IsConnected => _transport != null && _transport.IsConnected;
        public TableSnapshotNotify LatestSnapshot { get; private set; }
        public ulong CurrentPlayerId => _pendingEnter?.PlayerId ?? 0;

        public event Action<EnterTableResp> EnteredTable;
        public event Action<TableSnapshotNotify> SnapshotUpdated;
        public event Action<DealCardsNotify> CardsDealt;
        public event Action<BidNotify> BidUpdated;
        public event Action<DoubleNotify> DoubleUpdated;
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

        public void CreateFriendRoomAndConnect(ulong playerId, string nickname, long baseScore, string characterId = "daotong", string costumeId = "daotong_base")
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

        public void ConnectWithTicket(MatchTicketResponse ticket, ulong playerId, string nickname, string characterId, string costumeId, uint tierId = 1)
        {
            Disconnect(notify: false);
            _pendingEnter = new EnterTableReq
            {
                TableId = ticket.TableId,
                RoomCode = ticket.RoomCode ?? string.Empty,
                PlayerId = playerId,
                Nickname = nickname ?? string.Empty,
                CharacterId = string.IsNullOrEmpty(characterId) ? "daotong" : characterId,
                CostumeId = string.IsNullOrEmpty(costumeId) ? "daotong_base" : costumeId,
                Ticket = ticket.Ticket ?? string.Empty,
                TierId = tierId
            };

            string endpoint;
#if UNITY_WEBGL && !UNITY_EDITOR
            _transport = new WebSocketFramedTransport();
            endpoint = ticket.WsUrl;
#else
            if (preferWebSocketOnNative || string.IsNullOrEmpty(ticket.TcpAddr))
            {
                _transport = new WebSocketFramedTransport();
                endpoint = ticket.WsUrl;
            }
            else
            {
                _transport = new TcpFramedTransport();
                endpoint = ticket.TcpAddr;
            }
#endif
            _transport.Connected += OnTransportConnected;
            _transport.FrameReceived += OnFrameReceived;
            _transport.ErrorOccurred += err => SessionError?.Invoke(err);
            _transport.Closed += () => Disconnected?.Invoke();
            _transport.Connect(endpoint);
        }

        public void SendBid(int score) => _transport?.Send(new BidReq { Score = score });
        public void SendDouble(DoubleChoice choice) => _transport?.Send(new DoubleReq { Choice = choice });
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

        public void SendChat(int presetId, string expression, string text)
        {
            _transport?.Send(new ChatReq
            {
                PresetId = presetId,
                Expression = expression ?? "smile",
                Text = text ?? string.Empty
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
            if (_pendingEnter != null)
            {
                _transport?.Send(_pendingEnter);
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
                case "doudizhu.BidNotify":
                    BidUpdated?.Invoke(BidNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.DoubleNotify":
                    DoubleUpdated?.Invoke(DoubleNotify.Parser.ParseFrom(frame.Payload));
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
