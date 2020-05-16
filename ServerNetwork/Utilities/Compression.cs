using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;

namespace ServerNetwork.Utilities
{
    public static class Compression
    {
        public static byte[] Compress(byte[] input, CompressionLevel compressionLevel = CompressionLevel.Fastest)
        {
            using (var stream = new MemoryStream())
            {
                using (var zipStream = new GZipStream(stream, compressionLevel, true))
                {
                    zipStream.Write(input, 0, input.Length);
                    zipStream.Close();
                    stream.Position = 0;

                    var compressed = new byte[stream.Length + 4];
                    stream.Read(compressed, 4, compressed.Length - 4);
                    Buffer.BlockCopy(BitConverter.GetBytes(input.Length), 0, compressed, 0, 4);

                    return compressed;
                }
            }
        }

        public static byte[] Decompress(byte[] input)
        {
            using (var stream = new MemoryStream(input.Length))
            {
                stream.Write(input, 4, input.Length - 4);
                stream.Position = 0;

                using (var zipStream = new GZipStream(stream, CompressionMode.Decompress))
                {
                    int length = BitConverter.ToInt32(input, 0);
                    var compressed = new byte[length];
                    zipStream.Read(compressed, 0, compressed.Length);
                    return compressed;
                }
            }
        }

        public static async Task<byte[]> CompressAsync(byte[] input, CompressionLevel compressionLevel = CompressionLevel.Fastest)
        {
            using (var stream = new MemoryStream(input.Length))
            {
                using (var zipStream = new GZipStream(stream, compressionLevel))
                {
                    await zipStream.WriteAsync(input, 0, input.Length);
                    var compressed = new byte[stream.Length + 4];
                    await stream.ReadAsync(compressed, 4, compressed.Length);
                    Buffer.BlockCopy(BitConverter.GetBytes(input.Length), 0, compressed, 0, 4);
                    return compressed;
                }
            }
        }

        public static async Task<byte[]> DecompressAsync(byte[] input)
        {

            using (var stream = new MemoryStream(input.Length))
            {
                await stream.WriteAsync(input, 4, input.Length - 4);
                stream.Position = 0;

                using (var zipStream = new GZipStream(stream, CompressionMode.Decompress))
                {
                    int length = BitConverter.ToInt32(input, 0);
                    var compressed = new byte[length];
                    await zipStream.ReadAsync(compressed, 0, compressed.Length);
                    return compressed;
                }
            }
        }
    }
}
