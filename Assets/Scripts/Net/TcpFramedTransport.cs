#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Threading;
using Google.Protobuf;

namespace Doudizhu.Net
{
    /// <summary>
    /// Native TCP framed transport for PC / Android / iOS builds.
    /// </summary>
    public sealed class TcpFramedTransport : IFramedTransport
    {
        private TcpClient _client;
        private NetworkStream _stream;
        private Thread _readThread;
        private readonly object _writeLock = new object();
        private readonly ConcurrentQueue<Action> _mainQueue = new ConcurrentQueue<Action>();
        private volatile bool _running;

        public bool IsConnected => _running && _client != null && _client.Connected;

        public event Action Connected;
        public event Action<WireFrame> FrameReceived;
        public event Action<string> ErrorOccurred;
        public event Action Closed;

        public void Connect(string endpoint)
        {
            Close();
            string[] parts = endpoint.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[1], out int port))
            {
                _mainQueue.Enqueue(() => ErrorOccurred?.Invoke($"Invalid TCP endpoint: {endpoint}"));
                return;
            }
            string host = parts[0];
            _running = true;
            _readThread = new Thread(() => RunLoop(host, port)) { IsBackground = true, Name = "DdzTcpRecv" };
            _readThread.Start();
        }

        private void RunLoop(string host, int port)
        {
            try
            {
                _client = new TcpClient { NoDelay = true };
                _client.Connect(host, port);
                _stream = _client.GetStream();
                _mainQueue.Enqueue(() => Connected?.Invoke());

                byte[] buf = new byte[65536];
                int buffered = 0;
                while (_running)
                {
                    if (buffered == buf.Length)
                    {
                        Array.Resize(ref buf, buf.Length * 2);
                    }
                    int read = _stream.Read(buf, buffered, buf.Length - buffered);
                    if (read <= 0) break;
                    buffered += read;

                    int offset = 0;
                    while (MuduoWireFraming.TryDecode(buf, offset, buffered - offset, out WireFrame frame, out int consumed))
                    {
                        offset += consumed;
                        WireFrame captured = frame;
                        _mainQueue.Enqueue(() => FrameReceived?.Invoke(captured));
                    }
                    if (offset > 0)
                    {
                        int rem = buffered - offset;
                        if (rem > 0) Buffer.BlockCopy(buf, offset, buf, 0, rem);
                        buffered = rem;
                    }
                }
            }
            catch (Exception ex)
            {
                if (_running)
                {
                    string msg = ex.Message;
                    _mainQueue.Enqueue(() => ErrorOccurred?.Invoke(msg));
                }
            }
            finally
            {
                _running = false;
                _mainQueue.Enqueue(() => Closed?.Invoke());
            }
        }

        public void Send(IMessage message)
        {
            if (!IsConnected || _stream == null) return;
            byte[] raw = MuduoWireFraming.Encode(message);
            lock (_writeLock)
            {
                try
                {
                    _stream.Write(raw, 0, raw.Length);
                }
                catch (Exception ex)
                {
                    string msg = ex.Message;
                    _mainQueue.Enqueue(() => ErrorOccurred?.Invoke(msg));
                }
            }
        }

        public void PumpMainThread()
        {
            while (_mainQueue.TryDequeue(out Action action))
            {
                action?.Invoke();
            }
        }

        public void Close()
        {
            _running = false;
            try { _stream?.Close(); } catch { }
            try { _client?.Close(); } catch { }
            _stream = null;
            _client = null;
        }

        public void Dispose() => Close();
    }
}
#endif
