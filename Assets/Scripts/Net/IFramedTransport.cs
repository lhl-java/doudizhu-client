using System;
using Google.Protobuf;

namespace Doudizhu.Net
{
    public interface IFramedTransport : IDisposable
    {
        bool IsConnected { get; }
        event Action Connected;
        event Action<WireFrame> FrameReceived;
        event Action<string> ErrorOccurred;
        event Action Closed;

        void Connect(string endpoint);
        void Send(IMessage message);
        void PumpMainThread();
        void Close();
    }
}
