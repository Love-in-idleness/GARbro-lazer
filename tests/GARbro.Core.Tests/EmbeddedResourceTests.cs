using System;
using System.IO;
using System.Linq;
using System.Text;
using GameRes;
using GameRes.Formats;
using GameRes.Formats.Abogado;
using GameRes.Formats.ScrPlayer;
using GameRes.Formats.Softpal;
using GameRes.Formats.Unity;
using Xunit;

public sealed class EmbeddedResourceTests
{
    [Theory]
    [InlineData(typeof(UnityFSOpener), "strings.dat")]
    [InlineData(typeof(GameRes.Formats.Abogado.PakOpener), "keytable.dat")]
    [InlineData(typeof(VafsOpener), "WaveTable1")]
    [InlineData(typeof(VafsOpener), "WaveTable2")]
    [InlineData(typeof(ImgFormat), "ImgControlTable1")]
    [InlineData(typeof(ImgFormat), "ImgControlTable2")]
    [InlineData(typeof(ImgFormat), "ImgDeltaTable2")]
    [InlineData(typeof(ImgFormat), "ImgControlTable32")]
    [InlineData(typeof(Img2Format), "IColorBitsTable1")]
    [InlineData(typeof(Img2Format), "IColorBitsTable2")]
    [InlineData(typeof(Img2Format), "IControlTable1")]
    [InlineData(typeof(Img2Format), "IControlTable2")]
    [InlineData(typeof(Img2Format), "IControlTable32")]
    public void PortableFormatsAssemblyEmbedsBinaryTables(Type owner, string name)
    {
        var data = EmbeddedResource.Load(name, owner);
        Assert.NotNull(data);
        Assert.NotEmpty(data);
    }

    [Fact]
    public void UnityFSOpensBundleUsingCommonStringsTable()
    {
        var bundleBytes = BuildMinimalUnityFsWithCommonTypeTreeString();
        var tempFile = Path.Combine(Path.GetTempPath(), $"garbro-unityfs-{Guid.NewGuid():N}.asset");
        try
        {
            File.WriteAllBytes(tempFile, bundleBytes);
            using var view = new ArcView(tempFile);
            var opener = new UnityFSOpener();
            using var arc = opener.TryOpen(view);
            Assert.NotNull(arc);
            var entry = Assert.Single(arc.Dir);
            Assert.Equal("hello", entry.Name);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    static byte[] BuildMinimalUnityFsWithCommonTypeTreeString()
    {
        // Build a minimal Unity SerializedFile (format 17, little-endian) with a TypeTree
        // that references strings.dat (offset < 0, e.g. 0x80000000 -> "AABB" or "string" in strings.dat).
        var stringsDat = EmbeddedResource.Load("strings.dat", typeof(UnityFSOpener));
        Assert.NotNull(stringsDat);
        var stringOffset = FindCStringOffset(stringsDat, "string");
        var nameOffset = FindCStringOffset(stringsDat, "m_Name");

        byte[] objectData;
        using (var objMs = new MemoryStream())
        using (var objBw = new BinaryWriter(objMs, Encoding.UTF8, leaveOpen: true))
        {
            var text = Encoding.UTF8.GetBytes("hello");
            objBw.Write(text.Length);
            objBw.Write(text);
            while ((objMs.Position & 3) != 0)
                objBw.Write((byte)0);
            objectData = objMs.ToArray();
        }

        byte[] metadata;
        using (var metaMs = new MemoryStream())
        using (var bw = new BinaryWriter(metaMs, Encoding.UTF8, leaveOpen: true))
        {
            bw.Write(Encoding.UTF8.GetBytes("2017.1.3f1\0"));
            bw.Write(19); // platform
            bw.Write((byte)1); // has_type_trees = true
            bw.Write(1); // type count

            // Type 0: ClassId 114 (MonoBehaviour, script_id = 0 -> mapped -2, 32-byte hash)
            bw.Write(114);
            bw.Write((byte)0); // is_stripped
            bw.Write((short)0); // script_id
            bw.Write(new byte[32]); // 32-byte hash

            // TypeTree blob: 2 nodes (root MonoBehaviour, child string m_Name using strings.dat)
            var localStrings = Encoding.UTF8.GetBytes("MonoBehaviour\0Base\0");
            bw.Write(2); // node count
            bw.Write(localStrings.Length);

            // Node 0 (depth 0): MonoBehaviour Base
            bw.Write((short)1); // version
            bw.Write((byte)0); // depth
            bw.Write((byte)0); // is_array
            bw.Write(0); // type offset -> "MonoBehaviour" in localStrings
            bw.Write(14); // name offset -> "Base" in localStrings
            bw.Write(-1); // size
            bw.Write(0u); // index
            bw.Write(0); // flags

            // Node 1 (depth 1): string m_Name (negative offsets -> strings.dat)
            bw.Write((short)1); // version
            bw.Write((byte)1); // depth
            bw.Write((byte)0); // is_array
            bw.Write(unchecked((int)(0x80000000u | (uint)stringOffset)));
            bw.Write(unchecked((int)(0x80000000u | (uint)nameOffset)));
            bw.Write(-1); // size
            bw.Write(1u); // index
            bw.Write(0x4000); // flags (aligned)

            bw.Write(localStrings);

            // Objects: 1 object
            bw.Write(1);
            while ((metaMs.Position & 3) != 0)
                bw.Write((byte)0);
            bw.Write(1L); // path_id
            bw.Write(0u); // byte_start (relative to data_offset)
            bw.Write((uint)objectData.Length); // byte_size
            bw.Write(0); // type_idx

            bw.Write(0); // add_count
            bw.Write(0); // ref_count
            bw.Write((byte)0); // trailing cstring
            metadata = metaMs.ToArray();
        }

        byte[] cabBytes;
        using (var cabMs = new MemoryStream())
        {
            uint headerSize = (uint)metadata.Length;
            uint dataOffset = (uint)((20 + metadata.Length + 15) & ~15);
            uint fileSize = dataOffset + (uint)objectData.Length;
            WriteBigEndian(cabMs, headerSize);
            WriteBigEndian(cabMs, fileSize);
            WriteBigEndian(cabMs, 17u); // format 17
            WriteBigEndian(cabMs, dataOffset);
            WriteBigEndian(cabMs, 0u); // little-endian
            cabMs.Write(metadata, 0, metadata.Length);
            while (cabMs.Position < dataOffset)
                cabMs.WriteByte(0);
            cabMs.Write(objectData, 0, objectData.Length);
            cabBytes = cabMs.ToArray();
        }

        byte[] indexBytes;
        using (var idxMs = new MemoryStream())
        {
            idxMs.Write(new byte[16], 0, 16); // uncompressed data hash
            WriteBigEndian(idxMs, 1u); // segment_count
            WriteBigEndian(idxMs, (uint)cabBytes.Length); // unpacked_size
            WriteBigEndian(idxMs, (uint)cabBytes.Length); // packed_size
            WriteBigEndianU16(idxMs, 0); // uncompressed
            WriteBigEndian(idxMs, 1u); // bundle_count
            WriteBigEndianU64(idxMs, 0); // offset
            WriteBigEndianU64(idxMs, (ulong)cabBytes.Length); // size
            WriteBigEndian(idxMs, 4u); // flags
            var cabName = Encoding.UTF8.GetBytes("CAB-test\0");
            idxMs.Write(cabName, 0, cabName.Length);
            indexBytes = idxMs.ToArray();
        }

        using var outMs = new MemoryStream();
        var prefix = Encoding.UTF8.GetBytes("UnityFS\0");
        outMs.Write(prefix, 0, prefix.Length);
        WriteBigEndian(outMs, 6u); // arc_version
        var versions = Encoding.UTF8.GetBytes("5.x.x\02017.1.3f1\0");
        outMs.Write(versions, 0, versions.Length);
        long totalSize = outMs.Position + 8 + 4 + 4 + 4 + indexBytes.Length + cabBytes.Length;
        WriteBigEndianU64(outMs, (ulong)totalSize);
        WriteBigEndian(outMs, (uint)indexBytes.Length); // packed_index_size
        WriteBigEndian(outMs, (uint)indexBytes.Length); // unpacked_index_size
        WriteBigEndian(outMs, 0x40u); // flags: uncompressed index at header
        outMs.Write(indexBytes, 0, indexBytes.Length);
        outMs.Write(cabBytes, 0, cabBytes.Length);
        return outMs.ToArray();
    }

    static int FindCStringOffset(byte[] data, string target)
    {
        var needle = Encoding.UTF8.GetBytes(target + "\0");
        for (int i = 0; i <= data.Length - needle.Length; i++)
        {
            if (i > 0 && data[i - 1] != 0)
                continue;
            if (data.AsSpan(i, needle.Length).SequenceEqual(needle))
                return i;
        }
        throw new InvalidOperationException($"String '{target}' not found in strings.dat.");
    }

    static void WriteBigEndianU16(Stream s, ushort v)
    {
        s.WriteByte((byte)(v >> 8));
        s.WriteByte((byte)v);
    }

    static void WriteBigEndian(Stream s, uint v)
    {
        s.WriteByte((byte)(v >> 24));
        s.WriteByte((byte)(v >> 16));
        s.WriteByte((byte)(v >> 8));
        s.WriteByte((byte)v);
    }

    static void WriteBigEndianU64(Stream s, ulong v)
    {
        WriteBigEndian(s, (uint)(v >> 32));
        WriteBigEndian(s, (uint)v);
    }
}
