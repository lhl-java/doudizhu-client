using System;
using System.Text;
using Google.Protobuf;

namespace Doudizhu.Net
{
    public readonly struct WireFrame
    {
        public readonly string TypeName;
        public readonly byte[] Payload;

        public WireFrame(string typeName, byte[] payload)
        {
            TypeName = typeName;
            Payload = payload;
        }
    }

    /// <summary>
    /// Byte-identical Muduo protobuf envelope matching server-ddz/internal/codec/muduo.go:
    /// [len:int32 BE][nameLen:int32 BE][typeName\0][body][adler32:int32 BE]
    /// </summary>
    public static class MuduoWireFraming
    {
        private const int HeaderLen = 4;
        private const int MinMessageLen = 2 * HeaderLen + 2;
        private const int MaxFrameLen = 16 * 1024 * 1024;

        public static byte[] Encode(IMessage message)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));
            string typeName = message.Descriptor.FullName;
            byte[] nameBytes = Encoding.UTF8.GetBytes(typeName);
            byte[] body = message.ToByteArray();

            int nameLen = nameBytes.Length + 1;
            int frameLen = HeaderLen + nameLen + body.Length + HeaderLen;
            byte[] buf = new byte[HeaderLen + frameLen];

            WriteInt32BE(buf, 0, frameLen);
            int p = HeaderLen;
            WriteInt32BE(buf, p, nameLen);
            p += 4;
            Buffer.BlockCopy(nameBytes, 0, buf, p, nameBytes.Length);
            p += nameBytes.Length;
            buf[p++] = 0;
            Buffer.BlockCopy(body, 0, buf, p, body.Length);
            p += body.Length;

            uint checksum = Adler32.Compute(buf, HeaderLen, frameLen - HeaderLen);
            WriteUInt32BE(buf, p, checksum);
            return buf;
        }

        public static bool TryDecode(byte[] buffer, int offset, int length, out WireFrame frame, out int consumed)
        {
            frame = default;
            consumed = 0;
            if (length < HeaderLen + MinMessageLen) return false;

            int frameLen = ReadInt32BE(buffer, offset);
            if (frameLen < MinMessageLen || frameLen > MaxFrameLen)
            {
                throw new InvalidOperationException($"Invalid Muduo frame length: {frameLen}");
            }
            int total = HeaderLen + frameLen;
            if (length < total) return false;

            int p = offset + HeaderLen;
            int nameLen = ReadInt32BE(buffer, p);
            p += 4;
            if (nameLen <= 0 || nameLen > frameLen - 2 * HeaderLen)
            {
                throw new InvalidOperationException($"Invalid Muduo typeName length: {nameLen}");
            }

            string typeName = Encoding.UTF8.GetString(buffer, p, nameLen - 1);
            p += nameLen;

            int bodyLen = frameLen - HeaderLen - nameLen - HeaderLen;
            byte[] body = new byte[bodyLen];
            if (bodyLen > 0)
            {
                Buffer.BlockCopy(buffer, p, body, 0, bodyLen);
            }
            p += bodyLen;

            uint expected = ReadUInt32BE(buffer, p);
            uint actual = Adler32.Compute(buffer, offset + HeaderLen, frameLen - HeaderLen);
            if (expected != actual)
            {
                throw new InvalidOperationException($"Muduo adler32 mismatch for {typeName}");
            }

            frame = new WireFrame(typeName, body);
            consumed = total;
            return true;
        }

        private static void WriteInt32BE(byte[] b, int o, int v) => WriteUInt32BE(b, o, (uint)v);

        private static void WriteUInt32BE(byte[] b, int o, uint v)
        {
            b[o] = (byte)(v >> 24);
            b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8);
            b[o + 3] = (byte)v;
        }

        private static int ReadInt32BE(byte[] b, int o) => (int)ReadUInt32BE(b, o);

        private static uint ReadUInt32BE(byte[] b, int o)
        {
            return ((uint)b[o] << 24) | ((uint)b[o + 1] << 16) | ((uint)b[o + 2] << 8) | b[o + 3];
        }
    }
}
