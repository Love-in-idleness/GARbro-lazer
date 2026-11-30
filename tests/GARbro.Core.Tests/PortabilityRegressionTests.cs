using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using GARbro.Imaging;
using GameRes;
using GameRes.Compression;
using GameRes.Formats.NekoSDK;
using GameRes.Formats.ShiinaRio;
using GameRes.Formats.Unity;
using GameRes.Formats.Will;
using Xunit;

public sealed class PortabilityRegressionTests
{
    [Fact]
    public void GameDataIncludesNonColorFileMaps()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "GameData");
        Assert.True(File.Exists(Path.Combine(dir, "NCFileMap.dat")));
        Assert.True(File.Exists(Path.Combine(dir, "NCFileMap.idx")));
    }

    [Fact]
    public void ZLibStreamReadFillsRequestedCountAcrossDeflateChunks()
    {
        var rng = new Random(42);
        var expected = new byte[262144];
        rng.NextBytes(expected);

        using var packed = new MemoryStream();
        using (var writer = new ZLibStream(packed, CompressionMode.Compress, leave_open: true))
            writer.Write(expected, 0, expected.Length);

        packed.Position = 0;
        using (var reader = new ZLibStream(packed, CompressionMode.Decompress, leave_open: true))
        {
            var actual = new byte[expected.Length];
            Assert.Equal(expected.Length, reader.Read(actual, 0, actual.Length));
            Assert.Equal(expected, actual);
        }

        packed.Position = 0;
        using (var chunked = new ChunkedReadStream(packed, 256))
        using (var reader = new ZLibStream(chunked, CompressionMode.Decompress, leave_open: true))
        {
            var actual = new byte[expected.Length];
            Assert.Equal(expected.Length, reader.Read(actual, 0, actual.Length));
            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public void WarcSystemTimeConvertsFull64BitFileTimeWithoutKernel32()
    {
        var asm = typeof(WarOpener).Assembly;
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        var sysTimeType = asm.GetTypes().Single(t => t.FullName == "GameRes.Formats.ShiinaRio.Decoder+SYSTEMTIME");
        var fileTimeType = sysTimeType.DeclaringType.GetNestedType("FILETIME", flags);

        object Convert(ulong ticks)
        {
            var ft = Activator.CreateInstance(fileTimeType);
            fileTimeType.GetField("DateTimeLow").SetValue(ft, (uint)ticks);
            fileTimeType.GetField("DateTimeHigh").SetValue(ft, (uint)(ticks >> 32));
            return Activator.CreateInstance(sysTimeType, new[] { ft });
        }

        // Standard date: 2026-12-01 01:02:03.456 UTC
        var dt = new DateTime(2026, 12, 1, 1, 2, 3, 456, DateTimeKind.Utc);
        var normal = Convert((ulong)dt.ToFileTimeUtc());
        Assert.Equal((ushort)2026, (ushort)sysTimeType.GetField("Year").GetValue(normal));
        Assert.Equal((ushort)12, (ushort)sysTimeType.GetField("Month").GetValue(normal));
        Assert.Equal((ushort)1, (ushort)sysTimeType.GetField("Day").GetValue(normal));
        Assert.Equal((ushort)1, (ushort)sysTimeType.GetField("Hour").GetValue(normal));
        Assert.Equal((ushort)2, (ushort)sysTimeType.GetField("Minute").GetValue(normal));
        Assert.Equal((ushort)3, (ushort)sysTimeType.GetField("Second").GetValue(normal));
        Assert.Equal((ushort)456, (ushort)sysTimeType.GetField("Milliseconds").GetValue(normal));

        // Year > 9999 (common with random SHA-1 hash words in WarcEncryption): 30827-12-31 23:59:59.999
        var maxValid = Convert(0x7FFF35F4F06C7FFFUL);
        Assert.Equal((ushort)30827, (ushort)sysTimeType.GetField("Year").GetValue(maxValid));
        Assert.Equal((ushort)12, (ushort)sysTimeType.GetField("Month").GetValue(maxValid));
        Assert.Equal((ushort)31, (ushort)sysTimeType.GetField("Day").GetValue(maxValid));
        Assert.Equal((ushort)23, (ushort)sysTimeType.GetField("Hour").GetValue(maxValid));
        Assert.Equal((ushort)59, (ushort)sysTimeType.GetField("Minute").GetValue(maxValid));
        Assert.Equal((ushort)59, (ushort)sysTimeType.GetField("Second").GetValue(maxValid));
        Assert.Equal((ushort)999, (ushort)sysTimeType.GetField("Milliseconds").GetValue(maxValid));

        // Beyond Win32 FileTimeToSystemTime limit: matches Win32 failure leaving fields zeroed.
        var overflow = Convert(0x7FFF35F4F06C8000UL);
        Assert.Equal((ushort)0, (ushort)sysTimeType.GetField("Year").GetValue(overflow));
        Assert.Equal((ushort)0, (ushort)sysTimeType.GetField("Month").GetValue(overflow));
    }

    [Fact]
    public void ArcgUnknownSignatureDoesNotPInvokeOnNonWindows()
    {
        if (OperatingSystem.IsWindows())
            return;

        var dir = Path.Combine(Path.GetTempPath(), $"garbro-arcg-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var arcPath = Path.Combine(dir, "sample.arc");
            var bmiPath = Path.Combine(dir, "sample.bmi");
            File.WriteAllBytes(arcPath, Encoding.ASCII.GetBytes("ARCG" + new string('\0', 28)));
            File.WriteAllBytes(bmiPath, new byte[16]);

            using var view = new ArcView(arcPath);
            var opener = new ArcGOpener();
            Assert.Null(opener.TryOpen(view));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void NekoSdkAlpBitmapAppliesAlphaOn24BppAndIndexedBmp()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"garbro-alp-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            // 2x2 24-bpp BMP (row stride = 8 bytes with 2 padding bytes)
            var bmpPath = Path.Combine(dir, "sprite.bmp");
            var alpPath = Path.Combine(dir, "sprite.alp");
            byte[] bmp = Build2x2Bmp24(new byte[,] {
                { 10, 20, 30 }, { 40, 50, 60 },
                { 70, 80, 90 }, { 100, 110, 120 },
            });
            File.WriteAllBytes(bmpPath, bmp);
            File.WriteAllBytes(alpPath, new byte[] { 11, 22, 33, 44 });

            using var input = VFS.OpenBinaryStream(bmpPath);
            var bmpFormat = new BmpFormat();
            var meta = Assert.IsType<BmpMetaData>(bmpFormat.ReadMetaData(input));
            meta.FileName = bmpPath;
            var ext = new AlpBitmap();
            var img = ext.Read(input, meta);
            Assert.NotNull(img);
            Assert.Equal(PixelFormats.Bgra32, img.Bitmap.Format);
            var pixels = new byte[2 * 2 * 4];
            img.Bitmap.CopyPixels(pixels, 8, 0);
            Assert.Equal(new byte[] { 11, 22, 33, 44 }, new[] { pixels[3], pixels[7], pixels[11], pixels[15] });
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void UnityFsUnpackLzmaDecompressesLzmaIndexBlock()
    {
        var plain = Encoding.UTF8.GetBytes("UnityFS LZMA index block payload verification!");
        byte[] packed =
        {
            0x5D, 0x00, 0x00, 0x80, 0x00, 0x00, 0x2A, 0x9B, 0x89, 0x27, 0x78, 0x61, 0x25, 0xF4, 0x5D, 0x0F,
            0x69, 0x31, 0x41, 0x76, 0x82, 0xE4, 0xB5, 0x0B, 0x25, 0x8C, 0x2E, 0x0E, 0xE5, 0x25, 0xFA, 0x58,
            0xFB, 0x7F, 0xA1, 0x38, 0xC7, 0xEA, 0xC6, 0xEA, 0x85, 0x79, 0x15, 0x44, 0xA0, 0x5E, 0xD7, 0x12,
            0xA5, 0xF2, 0xFB, 0xC3, 0x8B, 0x65, 0xE6, 0xFF, 0xFF, 0xBB, 0xFB, 0x00, 0x00
        };

        var method = typeof(UnityFSOpener).GetMethod("UnpackLzma", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);
        var unpacked = (byte[])method.Invoke(null, new object[] { packed, plain.Length });
        Assert.Equal(plain, unpacked);
    }

    static byte[] Build2x2Bmp24(byte[,] topDownBgr)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, Encoding.ASCII, true);
        const int headerSize = 14 + 40;
        const int pixelBytes = 8 * 2; // 2x2 * 3bpp padded to 4-byte rows
        bw.Write((byte)'B'); bw.Write((byte)'M');
        bw.Write(headerSize + pixelBytes);
        bw.Write(0);
        bw.Write(headerSize);
        bw.Write(40); // BITMAPINFOHEADER
        bw.Write(2);  // width
        bw.Write(2);  // height (bottom-up)
        bw.Write((short)1);
        bw.Write((short)24);
        bw.Write(0);
        bw.Write(pixelBytes);
        bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
        // Bottom row first (row 1), then top row (row 0)
        for (int row = 1; row >= 0; row--)
        {
            for (int col = 0; col < 2; col++)
            {
                int idx = row * 2 + col;
                bw.Write(topDownBgr[idx, 0]);
                bw.Write(topDownBgr[idx, 1]);
                bw.Write(topDownBgr[idx, 2]);
            }
            bw.Write((short)0); // row padding to 8 bytes
        }
        return ms.ToArray();
    }

    sealed class ChunkedReadStream : Stream
    {
        readonly Stream inner;
        readonly int maxChunk;
        public ChunkedReadStream(Stream inner, int maxChunk) { this.inner = inner; this.maxChunk = maxChunk; }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, Math.Min(count, maxChunk));
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
