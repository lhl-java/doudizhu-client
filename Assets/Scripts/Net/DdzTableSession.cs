using System;
using System.Collections.Generic;
using Doudizhu.Proto;
using UnityEngine;

namespace Doudizhu.Net
{
    /// <summary>
    /// High-level multiplayer Doudizhu table session MonoBehaviour.
    /// Automatically uses WebSocketFramedTransport on WebGL / WeChat Mini-Game (and optionally all platforms).
    /// </summary>
    public sealed class DdzTableSession : MonoBehaviour
    {
        [Header("Endpoints")]
        public string httpBaseUrl = "http://127.0.0.1:18082";
        public bool preferWebSocketOnNative = true;

        private IFramedTransport _transport;
        private EnterTableReq _pendingEnter;

        public TableSnapshotNotify LatestSnapshot { get; private set; }

        public event Action<EnterTableResp> EnteredTable;
        public event Action<TableSnapshotNotify> SnapshotUpdated;
        public event Action<DealCardsNotify> CardsDealt;
        public event Action<BidNotify> BidUpdated;
        public event Action<DoubleNotify> DoubleUpdated;
        public event Action<PlayCardsNotify> CardsPlayed;
        public event Action<RoundSettleNotify> RoundSettled;
        public event Action<string> SessionError;

        public void QuickMatchAndConnect(ulong playerId, string nickname, uint tierId = 1, string characterId = "daotong", string costumeId = "default")
        {
            var http = new DdzHttpClient(httpBaseUrl);
            StartCoroutine(http.JoinClassicMatch(playerId, tierId, (ticket, err) =>
            {
                if (!string.IsNullOrEmpty(err) || ticket == null)
                {
                    SessionError?.Invoke(err ?? "match ticket failed");
                    return;
                }
                ConnectWithTicket(ticket, playerId, nickname, characterId, costumeId, tierId);
            }));
        }

        public void ConnectWithTicket(MatchTicketResponse ticket, ulong playerId, string nickname, string characterId, string costumeId, uint tierId = 1)
        {
            Disconnect();
            _pendingEnter = new EnterTableReq
            {
                TableId = ticket.TableId,
                RoomCode = ticket.RoomCode ?? string.Empty,
                PlayerId = playerId,
                Nickname = nickname ?? string.Empty,
                CharacterId = characterId ?? "daotong",
                CostumeId = costumeId ?? "default",
                Ticket = ticket.Ticket ?? string.Empty,
                TierId = tierId
            };

#if UNITY_WEBGL && !UNITY_EDITOR
            _transport = new WebSocketFramedTransport();
            string endpoint = ticket.WsUrl;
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
            _transport.Closed += () => SessionError?.Invoke("connection closed");
            _transport.Connect(endpoint);
        }

        public void SendBid(int score) => _transport?.Send(new BidReq { Score = score });
        public void SendDouble(DoubleChoice choice) => _transport?.Send(new DoubleReq { Choice = choice });
        public void SendPass() => _transport?.Send(new PlayCardsReq { Pass = true });
        public void SendReady(bool ready) => _transport?.Send(new ReadyReq { Ready = ready });
        public void SendTrusteeship(bool enabled) => _transport?.Send(new ToggleTrusteeshipReq { Enabled = enabled });

        public void SendPlayCards(IEnumerable<uint> cards)
        {
            var req = new PlayCardsReq { Pass = false };
            if (cards != null) req.Cards.AddRange(cards);
            _transport?.Send(req);
        }

        public void Disconnect()
        {
            if (_transport != null)
            {
                _transport.Dispose();
                _transport = null;
            }
        }

        private void Update()
        {
            _transport?.PumpMainThread();
        }

        private void OnDestroy()
        {
            Disconnect();
        }

        private void OnTransportConnected()
        {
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
                case "doudizhu.PlayCardsNotify":
                    CardsPlayed?.Invoke(PlayCardsNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.RoundSettleNotify":
                    RoundSettled?.Invoke(RoundSettleNotify.Parser.ParseFrom(frame.Payload));
                    break;
                case "doudizhu.ErrorNotify":
                    var err = ErrorNotify.Parser.ParseFrom(frame.Payload);
                    SessionError?.Invoke($"[{err.Code}] {err.Message}");
                    break;
            }
        }
    }
}
