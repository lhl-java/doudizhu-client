using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Google.Protobuf;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
#else
using AOT;
#endif

namespace Doudizhu.Net
{
    /// <summary>
    /// Cross-platform binary WebSocket transport:
    /// - WebGL / WeChat Mini-Game: calls DdzWebSocket.jslib (wx.connectSocket or browser WebSocket)
    /// - PC / Android / iOS / Editor: uses .NET ClientWebSocket
    /// </summary>
    public sealed class WebSocketFramedTransport : IFramedTransport
    {
        private readonly ConcurrentQueue<Action> _mainQueue = new ConcurrentQueue<Action>();
        public bool IsConnected { get; private set; }

        public event Action Connected;
        public event Action<WireFrame> FrameReceived;
        public event Action<string> ErrorOccurred;
        public event Action Closed;

#if UNITY_WEBGL && !UNITY_EDITOR
        private delegate void OpenCb(int id);
        private delegate void MessageCb(int id, IntPtr dataPtr, int length);
        private delegate void ErrorCb(int id, IntPtr msgPtr);
        private delegate void CloseCb(int id);

        [DllImport("__Internal")] private static extern int DdzWs_Open(string url, OpenCb onOpen, MessageCb onMessage, ErrorCb onError, CloseCb onClose);
        [DllImport("__Internal")] private static extern void DdzWs_Send(int id, byte[] data, int length);
        [DllImport("__Internal")] private static extern void DdzWs_Close(int id);

        private static readonly Dictionary<int, WebSocketFramedTransport> Instances = new Dictionary<int, WebSocketFramedTransport>();
        private int _socketId;

        [MonoPInvokeCallback(typeof(OpenCb))]
        private static void OnJsOpen(int id)
        {
            if (Instances.TryGetValue(id, out var inst))
            {
                inst.IsConnected = true;
                inst._mainQueue.Enqueue(() => inst.Connected?.Invoke());
            }
        }

        [MonoPInvokeCallback(typeof(MessageCb))]
        private static void OnJsMessage(int id, IntPtr ptr, int length)
        {
            if (!Instances.TryGetValue(id, out var inst) || length <= 0) return;
            byte[] raw = new byte[length];
            Marshal.Copy(ptr, raw, 0, length);
            try
            {
                if (MuduoWireFraming.TryDecode(raw, 0, raw.Length, out WireFrame frame, out _))
                {
                    inst._mainQueue.Enqueue(() => inst.FrameReceived?.Invoke(frame));
                }
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                inst._mainQueue.Enqueue(() => inst.ErrorOccurred?.Invoke(msg));
            }
        }

        [MonoPInvokeCallback(typeof(ErrorCb))]
        private static void OnJsError(int id, IntPtr msgPtr)
        {
            if (Instances.TryGetValue(id, out var inst))
            {
                string msg = Marshal.PtrToStringUTF8(msgPtr) ?? "WebSocket error";
                inst._mainQueue.Enqueue(() => inst.ErrorOccurred?.Invoke(msg));
            }
        }

        [MonoPInvokeCallback(typeof(CloseCb))]
        private static void OnJsClose(int id)
        {
            if (Instances.TryGetValue(id, out var inst))
            {
                Instances.Remove(id);
                inst.IsConnected = false;
                inst._mainQueue.Enqueue(() => inst.Closed?.Invoke());
            }
        }

        public void Connect(string endpoint)
        {
            Close();
            _socketId = DdzWs_Open(endpoint, OnJsOpen, OnJsMessage, OnJsError, OnJsClose);
            Instances[_socketId] = this;
        }

        public void Send(IMessage message)
        {
            if (!IsConnected || _socketId == 0) return;
            byte[] raw = MuduoWireFraming.Encode(message);
            DdzWs_Send(_socketId, raw, raw.Length);
        }

        public void Close()
        {
            if (_socketId != 0)
            {
                int id = _socketId;
                _socketId = 0;
                Instances.Remove(id);
                IsConnected = false;
                DdzWs_Close(id);
            }
        }
#else
        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;

        public void Connect(string endpoint)
        {
            Close();
            _cts = new CancellationTokenSource();
            _ws = new ClientWebSocket();
            CancellationToken token = _cts.Token;

            Task.Run(async () =>
            {
                try
                {
                    await _ws.ConnectAsync(new Uri(endpoint), token);
                    IsConnected = true;
                    _mainQueue.Enqueue(() => Connected?.Invoke());

                    byte[] chunk = new byte[16384];
                    var msgBuf = new List<byte>(16384);
                    while (!token.IsCancellationRequested && _ws.State == WebSocketState.Open)
                    {
                        msgBuf.Clear();
                        WebSocketReceiveResult res;
                        do
                        {
                            res = await _ws.ReceiveAsync(new ArraySegment<byte>(chunk), token);
                            if (res.MessageType == WebSocketMessageType.Close) return;
                            for (int i = 0; i < res.Count; i++) msgBuf.Add(chunk[i]);
                        } while (!res.EndOfMessage);

                        byte[] raw = msgBuf.ToArray();
                        if (MuduoWireFraming.TryDecode(raw, 0, raw.Length, out WireFrame frame, out _))
                        {
                            WireFrame captured = frame;
                            _mainQueue.Enqueue(() => FrameReceived?.Invoke(captured));
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested)
                    {
                        string msg = ex.Message;
                        _mainQueue.Enqueue(() => ErrorOccurred?.Invoke(msg));
                    }
                }
                finally
                {
                    IsConnected = false;
                    _mainQueue.Enqueue(() => Closed?.Invoke());
                }
            }, token);
        }

        public void Send(IMessage message)
        {
            if (!IsConnected || _ws == null || _ws.State != WebSocketState.Open) return;
            byte[] raw = MuduoWireFraming.Encode(message);
            _ = _ws.SendAsync(new ArraySegment<byte>(raw), WebSocketMessageType.Binary, true, _cts?.Token ?? CancellationToken.None);
        }

        public void Close()
        {
            IsConnected = false;
            try { _cts?.Cancel(); } catch { }
            try { _ws?.Dispose(); } catch { }
            _cts = null;
            _ws = null;
        }
#endif

        public void PumpMainThread()
        {
            while (_mainQueue.TryDequeue(out Action action))
            {
                action?.Invoke();
            }
        }

        public void Dispose() => Close();
    }
}
