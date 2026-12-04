namespace GARbro.Scripting

open System
open System.Buffers.Binary
open System.IO
open System.Runtime.InteropServices
open System.Text

[<CLIMutable>]
type ScriptDetection =
    { Format: string
      Engine: string
      Kind: string
      Capability: string
      Confidence: string
      SuggestedEncoding: string }

/// Pure, bounded script recognition decoupled from decompilation/conversion codecs.
/// Operates on at most 8 KiB of header bytes plus filename and optional parent archive tag.
[<AbstractClass; Sealed>]
type ScriptDetector private () =
    static let maxSampleBytes = 8192

    static let make format engine kind capability confidence encoding =
        { Format = format
          Engine = engine
          Kind = kind
          Capability = capability
          Confidence = confidence
          SuggestedEncoding = encoding }

    static let fileName (name: string) =
        if String.IsNullOrEmpty name then ""
        else Path.GetFileName(name.Replace('\\', '/'))

    static let extension (name: string) =
        Path.GetExtension(fileName name).ToLowerInvariant()

    static let startsWith (data: byte[]) (prefix: byte[]) =
        data.Length >= prefix.Length &&
        data.AsSpan(0, prefix.Length).SequenceEqual(prefix.AsSpan())

    static let startsWithAscii (data: byte[]) (text: string) =
        data.Length >= text.Length &&
        let mutable ok = true
        let mutable i = 0
        while ok && i < text.Length do
            if data[i] <> byte text[i] then ok <- false
            i <- i + 1
        ok

    static let u16 (data: byte[]) offset =
        BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2))

    static let u32 (data: byte[]) offset =
        BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset, 4))

    static let isMediaOrArchiveHeader (data: byte[]) =
        if data.Length < 4 then false
        else
            startsWith data [| 0x89uy; 0x50uy; 0x4Euy; 0x47uy |] // PNG
            || startsWith data [| 0xFFuy; 0xD8uy; 0xFFuy |] // JPEG
            || startsWithAscii data "GIF8"
            || startsWithAscii data "RIFF"
            || startsWithAscii data "OggS"
            || startsWithAscii data "fLaC"
            || startsWithAscii data "ID3"
            || startsWith data [| 0x1Auy; 0x45uy; 0xDFuy; 0xA3uy |] // Matroska / WebM
            || (data.Length >= 8 && startsWithAscii data[4..] "ftyp") // MP4 / M4A
            || startsWith data [| 0x50uy; 0x4Buy; 0x03uy; 0x04uy |] // ZIP
            || startsWithAscii data "XP3\r\n"
            || startsWithAscii data "TLG0.0"
            || startsWithAscii data "TLG5.0"
            || startsWithAscii data "TLG6.0"

    static let looksLikeGsc (data: byte[]) (totalLength: int64) =
        if data.Length < 28 || totalLength < 28L || totalLength > 64L * 1024L * 1024L then false
        else
            let declaredLen = int64 (u32 data 0)
            let headerSize = int (u32 data 4)
            if (headerSize <> 28 && headerSize <> 36) || data.Length < headerSize then false
            else
                let codeSize = int64 (u32 data 8)
                let indexSize = int64 (u32 data 12)
                let stringSize = int64 (u32 data 16)
                let dataIndexSize = int64 (u32 data 20)
                let dataUnits = int64 (u32 data 24)
                let expectedDeclared = if headerSize = 28 then totalLength - dataUnits else totalLength
                let minTotal = int64 headerSize + codeSize + indexSize + stringSize + dataIndexSize + dataUnits * 2L
                declaredLen = expectedDeclared
                && codeSize > 0L
                && indexSize % 4L = 0L
                && dataIndexSize % 4L = 0L
                && minTotal <= totalLength
                && totalLength - minTotal <= 65536L

    static let looksLikeZlib (data: byte[]) =
        data.Length >= 2
        && data[0] = 0x78uy
        && (data[1] = 0x01uy || data[1] = 0x5Euy || data[1] = 0x9Cuy || data[1] = 0xDAuy)

    static let looksLikePlainText (data: byte[]) =
        if data.Length = 0 then false
        elif startsWith data [| 0xFFuy; 0xFEuy |] || startsWith data [| 0xFEuy; 0xFFuy |] then true
        else
            let sampleLen = min data.Length 2048
            let mutable bad = 0
            for i = 0 to sampleLen - 1 do
                let b = data[i]
                if b = 0uy || (b < 32uy && b <> 9uy && b <> 10uy && b <> 13uy) then
                    bad <- bad + 1
            bad = 0

    static let utf8SafeLength (data: byte[]) =
        let mutable len = data.Length
        if len >= maxSampleBytes then
            // Trim a potentially split trailing UTF-8 multibyte sequence at the sample boundary.
            let mutable i = len - 1
            let floor = max 0 (len - 4)
            while i >= floor && (data[i] &&& 0xC0uy) = 0x80uy do
                i <- i - 1
            if i >= floor && data[i] >= 0xC0uy then
                let expected =
                    if data[i] >= 0xF0uy then 4
                    elif data[i] >= 0xE0uy then 3
                    else 2
                if len - i < expected then len <- i
        len

    static let decodeSample (data: byte[]) =
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)
        if startsWith data [| 0xFFuy; 0xFEuy |] then
            Encoding.Unicode.GetString(data, 2, (data.Length - 2) &&& ~~~1), "utf-16le"
        elif startsWith data [| 0xFEuy; 0xFFuy |] then
            Encoding.BigEndianUnicode.GetString(data, 2, (data.Length - 2) &&& ~~~1), "utf-16be"
        elif startsWith data [| 0xEFuy; 0xBBuy; 0xBFuy |] then
            let len = utf8SafeLength data
            Encoding.UTF8.GetString(data, 3, max 0 (len - 3)), "utf-8"
        else
            try
                let utf8 = UTF8Encoding(false, true)
                utf8.GetString(data, 0, utf8SafeLength data), "utf-8"
            with :? DecoderFallbackException ->
                Encoding.GetEncoding(932).GetString(data), "shift_jis"

    static let detectByMagic (name: string) (data: byte[]) (totalLength: int64) =
        let lower = (fileName name).ToLowerInvariant()
        let ext = extension name
        if startsWithAscii data "BurikoCompiledScriptVer1.00\000" then
            Some (make "BGI-BS" "BGI / Ethornell" "bytecode" "roundtrip" "high" "shift_jis")
        elif startsWithAscii data "TJS2100\000" then
            Some (make "TJS2100" "KiriKiri TJS2" "bytecode" "export" "high" "utf-16le")
        elif data.Length >= 5 && data[0] = 0xFEuy && data[1] = 0xFEuy && data[2] < 3uy && data[3] = 0xFFuy && data[4] = 0xFEuy then
            Some (make "KRKR-CRYPT" "KiriKiri" "obfuscated" "export" "high" "utf-16le")
        elif startsWithAscii data "RENPY RPC2" then
            Some (make "RENPY-RPYC" "Ren'Py" "bytecode" "export" "high" "utf-8")
        elif (ext = ".rpyc" || ext = ".rpymc") && looksLikeZlib data then
            Some (make "RENPY-RPYC" "Ren'Py" "bytecode" "export" "high" "utf-8")
        elif startsWith data [| 65uy; 83uy; 66uy; 0uy; 0uy |] then
            Some (make "ASB" "Artemis Engine" "bytecode" "roundtrip" "high" "utf-8")
        elif startsWithAscii data "MajiroObjX1.000\000" || startsWithAscii data "MajiroObjV1.000\000" then
            Some (make "MAJIRO" "Majiro" "bytecode" "identify" "high" "shift_jis")
        elif startsWithAscii data "CatScene" then
            Some (make "CATSCENE" "CatSystem2" "bytecode" "identify" "high" "shift_jis")
        elif data.Length >= 8 && startsWithAscii data "YSTB" && u32 data 4 <= 1000u then
            Some (make "YURIS" "Yu-RIS" "bytecode" "identify" "high" "shift_jis")
        elif startsWithAscii data "ESCR1_00" then
            Some (make "ESCUDE" "Escude" "bytecode" "identify" "high" "shift_jis")
        elif startsWithAscii data "KPRL" || startsWithAscii data "KPRM" || startsWithAscii data "KP2K" then
            Some (make "REALLIVE" "RealLive" "bytecode" "identify" "high" "shift_jis")
        elif data.Length >= 6 && startsWithAscii data "PSB\000" && u16 data 4 >= 1us && u16 data 4 <= 4us then
            Some (make "PSB" "M2 / KiriKiri PSB" "serialized" "identify" "high" "utf-8")
        elif startsWith data [| 0x1Buy; 0x4Cuy; 0x75uy; 0x61uy |] then
            Some (make "LUA-BC" "Lua" "bytecode" "identify" "high" "utf-8")
        elif startsWith data [| 0x1Buy; 0x4Cuy; 0x4Auy |] then
            Some (make "LUAJIT-BC" "LuaJIT" "bytecode" "identify" "high" "utf-8")
        elif startsWith data [| 0xFAuy; 0xFAuy; 0x52uy; 0x49uy; 0x51uy; 0x53uy |] then
            Some (make "SQUIRREL-BC" "Squirrel" "bytecode" "identify" "high" "utf-8")
        elif startsWithAscii data "SCW " || startsWithAscii data "Scw4" || startsWithAscii data "Scw5" then
            Some (make "GSWIN-SCW" "GsWin" "bytecode" "identify" "high" "shift_jis")
        elif startsWith data [| 0x54uy; 0x50uy; 0x57uy; 0x01uy |] then
            Some (make "ICE-ISD" "Ice Soft" "obfuscated" "text" "high" "shift_jis")
        elif startsWithAscii data "QDO_SHO" then
            Some (make "REDZONE-QDO" "Red-Zone" "obfuscated" "text" "high" "shift_jis")
        elif (lower = "scripts.rxdata" || lower = "scripts.rvdata" || lower = "scripts.rvdata2"
              || ext = ".rxdata" || ext = ".rvdata" || ext = ".rvdata2")
             && startsWith data [| 0x04uy; 0x08uy; 0x5Buy |] then
            let cap = if lower.StartsWith("scripts.", StringComparison.Ordinal) then "roundtrip" else "identify"
            Some (make "RGSS" "RPG Maker RGSS" "serialized" cap "high" "utf-8")
        elif looksLikeGsc data totalLength then
            Some (make "GSC" "Liar-soft GSC" "bytecode" "roundtrip" "high" "shift_jis")
        else None

    static let detectByArchiveAndName (name: string) (parentArchiveTag: string) =
        let lower = (fileName name).ToLowerInvariant()
        let ext = extension name
        let tag = if String.IsNullOrWhiteSpace parentArchiveTag then "" else parentArchiveTag.Trim().ToUpperInvariant()

        // 1. Built-in exact filenames & extensions
        match lower, ext with
        | "nscript.dat", _ -> Some (make "NSCRIPT" "NScripter" "obfuscated" "roundtrip" "medium" "shift_jis")
        | "data.dsm", _ -> Some (make "DSM" "Unity Utage" "obfuscated" "roundtrip" "medium" "utf-8")
        | ("scripts.rxdata" | "scripts.rvdata" | "scripts.rvdata2"), _ ->
            Some (make "RGSS" "RPG Maker RGSS" "serialized" "roundtrip" "medium" "utf-8")
        | "script.pak", _ -> Some (make "LUCA" "Luca System" "bytecode" "roundtrip" "medium" "shift_jis")
        | _, ".gsc" -> Some (make "GSC" "Liar-soft GSC" "bytecode" "roundtrip" "medium" "shift_jis")
        | _, "._bs" -> Some (make "BGI-BS" "BGI / Ethornell" "bytecode" "roundtrip" "medium" "shift_jis")
        | _, "._bp" -> Some (make "BGI-BP" "BGI / Ethornell BP" "bytecode" "roundtrip" "medium" "shift_jis")
        | _, ".asb" -> Some (make "ASB" "Artemis Engine" "bytecode" "roundtrip" "medium" "utf-8")
        | _, ".ast" -> Some (make "ARTEMIS-AST" "Artemis Engine" "plaintext" "export" "medium" "utf-8")
        | _, (".rpyc" | ".rpymc") -> Some (make "RENPY-RPYC" "Ren'Py" "bytecode" "export" "medium" "utf-8")
        | _, ".ks" -> Some (make "KAG-KS" "KiriKiri KAG" "plaintext" "export" "medium" "shift_jis")
        | _, ".tjs" -> Some (make "TJS" "KiriKiri TJS2" "plaintext" "export" "medium" "utf-8")
        // 2. Unambiguous third-party visual novel script extensions
        | _, ".mjo" -> Some (make "MAJIRO" "Majiro" "bytecode" "identify" "medium" "shift_jis")
        | _, ".cst" -> Some (make "CATSCENE" "CatSystem2" "bytecode" "identify" "medium" "shift_jis")
        | _, ".ybn" -> Some (make "YURIS" "Yu-RIS" "bytecode" "identify" "medium" "shift_jis")
        | _, (".ws2" | ".wsc") -> Some (make "ADVHD" "AdvHD / WillPlus" "bytecode" "identify" "medium" "shift_jis")
        | _, ".mes" -> Some (make "SILKY-MES" "Silky's / AI5WIN" "bytecode" "identify" "medium" "shift_jis")
        | _, ".rld" -> Some (make "EXHIBIT-RLD" "ExHibit / RealLive" "bytecode" "identify" "medium" "shift_jis")
        | _, ".hcb" -> Some (make "FVP-HCB" "FVP" "bytecode" "identify" "medium" "shift_jis")
        | _, ".scw" -> Some (make "GSWIN-SCW" "GsWin" "bytecode" "identify" "medium" "shift_jis")
        | _, ".isd" -> Some (make "ICE-ISD" "Ice Soft" "obfuscated" "text" "medium" "shift_jis")
        | _, ".qdo" -> Some (make "REDZONE-QDO" "Red-Zone" "obfuscated" "text" "medium" "shift_jis")
        | _, (".rpy" | ".rpym") -> Some (make "RENPY-RPY" "Ren'Py" "plaintext" "text" "medium" "utf-8")
        | _, ".tsc" -> Some (make "GSC-TSC" "Liar-soft GSC" "plaintext" "text" "medium" "utf-8")
        | _, ".bsd" -> Some (make "BGI-BSD" "BGI / Ethornell" "plaintext" "text" "medium" "utf-8")
        | _, ".bpd" -> Some (make "BGI-BPD" "BGI / Ethornell BP" "plaintext" "text" "medium" "utf-8")
        | _, ".lua" -> Some (make "LUA" "Lua" "plaintext" "text" "medium" "utf-8")
        | _, ".nut" -> Some (make "SQUIRREL" "Squirrel" "plaintext" "text" "medium" "utf-8")
        | "scene.pck", _ -> Some (make "SIGLUS-PCK" "SiglusEngine" "bytecode" "identify" "medium" "utf-16le")
        | _ ->
            // 3. Parent archive context rules (disambiguates generic extensions like .s / .scr / .scn)
            match tag, ext with
            | "PACK/QLIE", ".s" -> Some (make "QLIE-S" "QLIE" "plaintext" "text" "medium" "shift_jis")
            | ("WAR" | "WAR/1.0"), (".s" | ".scr") -> Some (make "SHIINARIO" "ShiinaRio" "bytecode" "identify" "medium" "shift_jis")
            | "XP3", (".scn" | ".asd" | ".func") -> Some (make "KIRIKIRI" "KiriKiri" "plaintext" "text" "medium" "utf-8")
            | ("ARC/WILL" | "ARC/WILLV2"), ".scr" -> Some (make "ADVHD" "AdvHD / WillPlus" "bytecode" "identify" "medium" "shift_jis")
            | ("ARC/SILKY'S" | "ARC/AI6WIN" | "ARC/AZURITE"), ".s" -> Some (make "SILKY-MES" "Silky's" "bytecode" "identify" "medium" "shift_jis")
            | ("SEEN" | "PCK/FLIX"), (".ss" | ".bin") -> Some (make "REALLIVE" "RealLive / Siglus" "bytecode" "identify" "medium" "shift_jis")
            | "YPF", ".ystb" -> Some (make "YURIS" "Yu-RIS" "bytecode" "identify" "medium" "shift_jis")
            | _ -> None

    static let detectByTextHeuristic (data: byte[]) =
        if not (looksLikePlainText data) then None
        else
            let sample, encoding = decodeSample data
            let lines = sample.Split([| '\r'; '\n' |], StringSplitOptions.RemoveEmptyEntries)
            let trimmed = lines |> Array.map (fun l -> l.TrimStart())
            let hasPrefix (p: string) = trimmed |> Array.exists (fun l -> l.StartsWith(p, StringComparison.Ordinal))
            let hasAnyPrefix (ps: string list) = ps |> List.exists hasPrefix
            let contains (s: string) = sample.Contains(s, StringComparison.Ordinal)

            if hasPrefix "ast = {" || hasPrefix "astver" then
                Some (make "ARTEMIS-AST" "Artemis Engine" "plaintext" "text" "low" encoding)
            elif (trimmed |> Array.exists (fun l -> l.StartsWith("*", StringComparison.Ordinal) && l.Length > 1 && Char.IsLetterOrDigit l[1]))
                 && (contains "[cm]" || contains "[p]" || contains "[l]" || contains "[iscript]" || hasAnyPrefix [ "@bg"; "@ch"; "@eval"; "@playbgm"; "@wait" ]) then
                Some (make "KAG-KS" "KiriKiri KAG" "plaintext" "text" "low" encoding)
            elif (trimmed |> Array.exists (fun l -> l.StartsWith("label ", StringComparison.Ordinal) && l.Contains(':')))
                 && hasAnyPrefix [ "scene "; "show "; "jump "; "call "; "menu:"; "define " ] then
                Some (make "RENPY-RPY" "Ren'Py" "plaintext" "text" "low" encoding)
            elif hasPrefix "*define"
                 || (hasPrefix "*start" && hasAnyPrefix [ "mov "; "bg "; "ld "; "csp"; "game" ]) then
                Some (make "NSCRIPT-TXT" "NScripter" "plaintext" "text" "low" encoding)
            elif hasAnyPrefix [ "class "; "function "; "property " ]
                 && (contains "kag." || contains "System." || contains "Scripts.") then
                Some (make "TJS" "KiriKiri TJS2" "plaintext" "text" "low" encoding)
            else None

    static member MaxSampleBytes = maxSampleBytes

    /// Fast metadata-only recognition safe for archive and folder listings (zero file I/O).
    static member DetectByName(name: string, [<Optional; DefaultParameterValue(null:string)>] parentArchiveTag: string) : ScriptDetection =
        match detectByArchiveAndName name parentArchiveTag with
        | Some hit -> hit
        | None -> Unchecked.defaultof<ScriptDetection>

    /// Full 3-layer recognition (magic/structure -> archive+name -> plaintext heuristic).
    static member Detect(name: string, header: byte[], totalLength: int64, [<Optional; DefaultParameterValue(null:string)>] parentArchiveTag: string) : ScriptDetection =
        let sample = if isNull header then Array.empty else header
        match detectByMagic name sample totalLength with
        | Some hit -> hit
        | None ->
            if isMediaOrArchiveHeader sample then
                Unchecked.defaultof<ScriptDetection>
            else
                match detectByArchiveAndName name parentArchiveTag with
                | Some hit ->
                    if hit.Kind = "plaintext" && sample.Length > 0 && not (looksLikePlainText sample) then
                        // File has a plaintext script extension (e.g. encrypted .ks/.s) but binary content.
                        let cap = if hit.Capability = "export" then "export" else "identify"
                        { hit with Kind = "obfuscated"; Capability = cap }
                    else hit
                | None ->
                    match detectByTextHeuristic sample with
                    | Some hit -> hit
                    | None -> Unchecked.defaultof<ScriptDetection>
