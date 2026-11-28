namespace Doudizhu.Net
{
    public static class Adler32
    {
        private const uint ModAdler = 65521;

        public static uint Compute(byte[] data, int offset, int count)
        {
            uint a = 1;
            uint b = 0;
            int end = offset + count;
            for (int i = offset; i < end; i++)
            {
                a = (a + data[i]) % ModAdler;
                b = (b + a) % ModAdler;
            }
            return (b << 16) | a;
        }
    }
}
