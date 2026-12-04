using System;
using System.IO;
using System.Text;
using System.Text.Json;
using GARbro.Application;
using GARbro.Scripting;
using Xunit;

public sealed class ScriptDetectorTests
{
    [Theory]
    [InlineData("01_001", "BurikoCompiledScriptVer1.00\0rest", "BGI-BS", "roundtrip")]
    [InlineData("init.bin", "TJS2100\0payload", "TJS2100", "export")]
    [InlineData("scene.dat", "MajiroObjX1.000\0payload", "MAJIRO", "identify")]
    [InlineData("scene.bin", "CatScene\0\0\0\0", "CATSCENE", "identify")]
    [InlineData("entry.dat", "ESCR1_00payload", "ESCUDE", "identify")]
    [InlineData("seen0001", "KPRL\0\0\0\0", "REALLIVE", "identify")]
    [InlineData("script.dat", "RENPY RPC2payload", "RENPY-RPYC", "export")]
    [InlineData("chunk.bin", "\x1bLua\x53\0", "LUA-BC", "identify")]
    [InlineData("chunk.bin", "\x1bLJ\x02\0", "LUAJIT-BC", "identify")]
    public void DetectsCompiledScriptsByMagicWithoutRelyingOnExtension(string name, string headerAscii, string expectedFormat, string expectedCapability)
    {
        byte[] bytes = Encoding.Latin1.GetBytes(headerAscii);
        var result = ScriptDetector.Detect(name, bytes, bytes.Length);
        Assert.NotNull(result);
        Assert.Equal(expectedFormat, result.Format);
        Assert.Equal(expectedCapability, result.Capability);
        Assert.Equal("high", result.Confidence);
    }

    [Fact]
    public void DetectsYurisPsbSquirrelAsbAndKiriKiriObfuscatedHeaders()
    {
        var yuris = ScriptDetector.Detect("yst00001.bin", [0x59, 0x53, 0x54, 0x42, 0xE8, 0x01, 0x00, 0x00], 64);
        Assert.Equal("YURIS", yuris?.Format);

        var psb = ScriptDetector.Detect("scene.scn", [0x50, 0x53, 0x42, 0x00, 0x02, 0x00, 0x00, 0x00], 64);
        Assert.Equal("PSB", psb?.Format);

        var squirrel = ScriptDetector.Detect("ai.bin", [0xFA, 0xFA, 0x52, 0x49, 0x51, 0x53, 0x00, 0x00], 64);
        Assert.Equal("SQUIRREL-BC", squirrel?.Format);

        var asb = ScriptDetector.Detect("001.bin", [65, 83, 66, 0, 0, 1, 0, 0, 0], 64);
        Assert.Equal("ASB", asb?.Format);
        Assert.Equal("roundtrip", asb?.Capability);

        var krkr = ScriptDetector.Detect("first.ks", [0xFE, 0xFE, 0x01, 0xFF, 0xFE, 0x41, 0x00], 64);
        Assert.Equal("KRKR-CRYPT", krkr?.Format);
        Assert.Equal("export", krkr?.Capability);
    }

    [Fact]
    public void UsesParentArchiveContextToDisambiguateGenericExtensions()
    {
        Assert.Null(ScriptDetector.DetectByName("001.s"));
        var qlie = ScriptDetector.DetectByName("001.s", "PACK/QLIE");
        Assert.NotNull(qlie);
        Assert.Equal("QLIE-S", qlie.Format);
        Assert.Equal("script", LightweightResources.Type("001.s", "", "PACK/QLIE"));

        var shiina = ScriptDetector.DetectByName("main.scr", "WAR");
        Assert.Equal("SHIINARIO", shiina?.Format);

        Assert.Equal("MAJIRO", ScriptDetector.DetectByName("start.mjo")?.Format);
        Assert.Equal("script", LightweightResources.Type("start.mjo", ""));
    }

    [Fact]
    public void PlainTextHeuristicsIdentifyScriptsWithoutFalsePositivesOnOrdinaryTextOrMedia()
    {
        byte[] kag = Encoding.UTF8.GetBytes("*start\n@bg storage=bg01\nHello[cm]\n");
        Assert.Equal("KAG-KS", ScriptDetector.Detect("dialogue.txt", kag, kag.Length)?.Format);

        byte[] ast = Encoding.UTF8.GetBytes("astver = 2.0\nast = {\n  block_00000 = {}\n}\n");
        Assert.Equal("ARTEMIS-AST", ScriptDetector.Detect("001.txt", ast, ast.Length)?.Format);

        byte[] readme = Encoding.UTF8.GetBytes("Just an ordinary readme file.\nNothing script-like here.\n");
        Assert.Null(ScriptDetector.Detect("readme.txt", readme, readme.Length));

        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Assert.Null(ScriptDetector.Detect("fake.mjo", png, png.Length));
        Assert.Null(ScriptDetector.Detect("fake.ks", png, png.Length));
    }

    [Fact]
    public void ProbeResourceAndPreviewReturnScriptMetadataForIdentifyOnlyScripts()
    {
        string dir = Path.Combine(Path.GetTempPath(), "garbro-script-detect-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string majiro = Path.Combine(dir, "scene01.bin");
            File.WriteAllBytes(majiro, Encoding.ASCII.GetBytes("MajiroObjX1.000\0\x01\x02\x03\x04"));

            object probed = ArchiveService.ProbeResource(majiro);
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(probed, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            Assert.Equal("script", doc.RootElement.GetProperty("type").GetString());
            Assert.Equal("MAJIRO", doc.RootElement.GetProperty("format").GetString());
            Assert.Equal("identify", doc.RootElement.GetProperty("capability").GetString());

            var preview = ResourceService.Preview(new(dir), "scene01.bin", new DecoderContext());
            Assert.Equal("binary", preview.Kind);
            Assert.NotNull(preview.Script);
            Assert.Equal("MAJIRO", preview.Script.Format);
            Assert.Equal("Majiro", preview.Script.Engine);
            Assert.Equal("identify", preview.Script.Capability);
        }
        finally { Directory.Delete(dir, true); }
    }
}
