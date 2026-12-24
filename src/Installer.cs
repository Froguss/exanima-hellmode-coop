// Offline data builder for the Steam 25803178 release. It never runs an input program.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

internal sealed partial class Installer {
    static readonly Dictionary<string, string> Sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        {"Exanima.exe", "AF9033C7857565DDF2E842A486B0A158B32375A8F95E18B69F4E171B919B6F70"},
        {"Apparel.rpk", "C3EE22DAC504624D7696EFAB57DF4666A90257F431C2BEACE3DC4388C9CE869D"},
        {"Characters.rpk", "34B4ABF4B06C59B71ACB9C55154EEEF4247B51748EC23F6E544208BA2BDE84DB"},
        {"CharExt.rpk", "E65936D419C4E7E87057A342F07EF684F00E61E63242A9B5C9FDC35A7E2C3609"},
        {"Components.rpk", "60E79B35CC005E383A3685503F871C88C1C6AC32266C90442EB09DF197A66006"},
        {"ComponentTex.rpk", "74510ED00555DDA6291E6F99D1617F20B181680F7054F5552D796EE936D66BF0"},
        {"Emblems.rpk", "12D9A63A5976756A12681818590289B7A366E69D4B187FB52ED547106A50B193"},
        {"Factories.rpk", "F5CD2B726933AACF63CE2BD6AA866A0EB3722ACDE9D908C59F7D5079B9EFAF45"},
        {"Objects.rpk", "06EBE0DAFC9C75B16CCB2ECA56BB7CEB191C31D77C0A0F02EEF5D1220C9C2F9B"},
        {"Objlib.rpk", "D5F385504379134FFFC53EE8FCFD4333842A0E232AE6534CA2610D124F718516"},
        {"Resource.rpk", "BCBC71C09109EE0CD500B830868B84CC508C85DBCC82BB1AAA22B1EFBB6BA60C"},
        {"Sound.rpk", "1D42DC158523FE9998DFA40654212666838FC8E5A81D98171E6FE8A391CBE4DE"},
        {"Textures.rpk", "80E42606BE48A471D799B6138C127694BD1FE5AE947399A5EFFC08B4F54D257A"},
        {"OpenAL64.dll", "396F88738CE20905E933CB7D8C696351E41BD7E72E80B8CFDADF20AB613420B4"},
        {"steam_api64.dll", "1DB3FD414039D3E5815A5721925DD2E0A3A9F2549603C6CAB7C49B84966A1AF3"},
    };
    internal static readonly Dictionary<string, string> Archives = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        {"Hellmode Beta V 1.1.0.3.zip", "E4B044E9F49E935D19E90ADDF4F7591A3B28A59646A3074A19D2B67D087A73CE"},
        {"hellmode_compatibility_patch_3.zip", "40E271BAA3B21C69134067F6DF90DFBB7E862F44E4C1E4C72CED3466B2B1AF6F"},
        {"UEMM-0.7.1.zip", "1A19293BA9FF00B9EF27387E5DF055CF5FDE6CA502619F9EC5D9041A4159EB49"},
    };
    static readonly Dictionary<string, string> Targets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        {"Apparel.rpk", "EF869AECEBBC0533719EB803DA09F76DF0B232DC47DDC9BFC318E4ACC4FD1EE2"},
        {"Characters.rpk", "8B0A34E9AF02D2DEF63C0A6C979A138060476721AA650F686018CBCE63765C37"},
        {"Factories.rpk", "02EC54894BD8DABEC5B6723064FF8460A59D6D0479B681FC66BC29662A07B8D8"},
        {"HellmodeObjlib.rpk", "99058B0E680DEC7652A0A2E48E741DCF5015C37FD0567A0F597F0C0F721062FF"},
        {"HellmodeTex.rpk", "4DBFC573706DA49F4A17FB0B0E371F2CCAF5A253F88BEFC0EDF2D012C840582E"},
        {"Objects.rpk", "59A5462E6AC5FE7A95217A526CA6EF43DC737157B36B61EC0B29DB7444D4CAB8"},
        {"Objlib.rpk", "48380C2178546A2D18637A5EE3477013595D4EC9AF01206D3C036852C7FD48FD"},
        {"Resource.rpk", "4A92AFA4E9A588116191D91422AE9E6436C212DE4D581810D631A2E0138084C8"},
        {"Sound.rpk", "1071ACF85C5EFBBF96D04DCF9F66DEC91A6402801A2B97BB0AA00E98C6DE807A"},
        {"Textures.rpk", "2119179EA3217EA9EEAAE6946C0F5E22074A17688B369FEA626ECCC7B3D215B6"},
        {"Exanima.rfp", "F8BA1010E79EBCD3E7879ACD67BC95D2AA71EF8A1536096F6CCD4514898D9208"},
    };
    static readonly Dictionary<string,string> Packs = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
        {"Resource",""}, {"Factories",""}, {"Characters",".rfc"}, {"Objects",".rfc"},
        {"Objlib",".rfc"}, {"Apparel",".rfi"}, {"Sound",".wav"}, {"Textures",".rfi"}
    };

    internal static readonly string[] ZipNames = {
        "Hellmode Beta V 1.1.0.3.zip", "hellmode_compatibility_patch_3.zip", "UEMM-0.7.1.zip"
    };
    internal static readonly string[] Labels = {"Hell Mode 1.1.0.3", "Compatibility Patch 3", "UEMM 0.7.1"};
    internal static readonly long[] ZipSizes = {692972426L, 3020240L, 15413365L};
    internal const string Folder = "Exanima Hell Mode Co-op";
    internal const string Launcher = "Start-Hellmode-Coop.exe";
    readonly byte[] Buffer = new byte[1024 * 1024];
    // Use the array overloads available in the Windows .NET Framework 4.8 runtime.
    static readonly char[] NullPadding = { '\0' };
    static readonly char[] DirectoryEnd = { '\\' };
    static readonly Encoding Latin = Encoding.GetEncoding(28591);
    const uint Magic = 0xafbf0c01;
    readonly Action<int, string> report;
    readonly CancellationToken token;
    long done, total;
    int last = -1;
    string activity;
    internal Installer(Action<int, string> progress, CancellationToken cancel) {
        report = progress;
        token = cancel;
    }

    void Status(string text) {
        activity = text;
        last = -1;
        Advance(0);
    }

    void Advance(long bytes) {
        token.ThrowIfCancellationRequested();
        done += bytes;
        int percent = (int)Math.Min(99, done * 100 / Math.Max(total, 1L));
        if (percent != last) {
            last = percent;
            report(percent, activity);
        }
    }

    void Check(string path, string wanted, string description) {
        if (!File.Exists(path)) throw new FileNotFoundException("Missing file\n" + path);
        using (var input = File.OpenRead(path))
        using (var sha = new SHA256Cng()) {
            int n;
            while ((n = input.Read(Buffer, 0, Buffer.Length)) > 0) {
                sha.TransformBlock(Buffer, 0, n, null, 0);
                Advance(n);
            }
            sha.TransformFinalBlock(new byte[0], 0, 0);
            string actual = BitConverter.ToString(sha.Hash).Replace("-", "");
            if (actual != wanted) throw new InvalidDataException(description + "\n\n" + path
                + "\n\nExpected SHA-256\n" + wanted + "\nActual SHA-256\n" + actual);
        }
    }

    void CopyRange(Stream source, Stream dest, long length) {
        while (length > 0) {
            int n = source.Read(Buffer, 0, (int)Math.Min(length, Buffer.Length));
            if (n <= 0) throw new EndOfStreamException();
            dest.Write(Buffer, 0, n);
            Advance(n);
            length -= n;
        }
    }
    sealed class Entry {
        public Stream Input;
        public long Offset;
        public long Size;
        public ZipArchiveEntry Zip;
        public void CopyTo(Stream dest, Installer job) {
            if (Zip != null) {
                using (Stream f = Zip.Open()) job.CopyRange(f, dest, Size);
            } else {
                Input.Position = Offset;
                job.CopyRange(Input, dest, Size);
            }
        }
    }
    sealed class Index : SortedDictionary<string, Entry> {
        public Index(Stream s) : base(StringComparer.Ordinal) {
            s.Position = 0;
            using (var r = new BinaryReader(s, Latin, true)) {
                if (r.ReadUInt32() != Magic) throw new InvalidDataException("Invalid RPK signature.");
                long table = r.ReadUInt32();
                if (table % 32 != 0 || table > 16777216 || table + 8 > s.Length) throw new InvalidDataException("Invalid RPK table.");
                for (int i = 0; i < table; i += 32) {
                    string name = Latin.GetString(r.ReadBytes(16)).TrimEnd(NullPadding);
                    long pos = 8 + table + r.ReadUInt32(), size = r.ReadUInt32();
                    if (r.ReadUInt64() != 0 || name.Length == 0 || name.Contains("\0") || pos + size > s.Length)
                        throw new InvalidDataException("Invalid RPK entry " + name);
                    Add(name, new Entry { Input = s, Offset = pos, Size = size });
                }
            }
        }
        public void Write(Stream dest, Installer job) {
            using (var w = new BinaryWriter(dest, Latin, true)) {
                w.Write(Magic);
                w.Write(checked(Count * 32));
                long offset = 0;
                foreach (var item in this) {
                    if (item.Key.Length > 16 || item.Key.Length < 1) throw new InvalidDataException(item.Key);
                    w.Write(Latin.GetBytes(item.Key.PadRight(16,'\0')));
                    w.Write(checked((uint)offset));
                    w.Write(checked((uint)item.Value.Size));
                    w.Write(0UL);
                    offset += item.Value.Size;
                }
                w.Flush();
                if (offset > uint.MaxValue) throw new IOException("RPK too large.");
                foreach (var e in Values) e.CopyTo(dest, job);
                if (dest.Length != 8L + 32L * Count + offset) throw new IOException("Incomplete RPK.");
            }
        }
    }
    void MergeActors(Entry original, Entry replacement, MemoryStream result) {
        using (var steam = new MemoryStream())
        using (var hell = new MemoryStream()) {
            original.CopyTo(steam, this);
            replacement.CopyTo(hell, this);
            var merged = new Index(hell);
            foreach (var pair in new Index(steam))
                if (!merged.ContainsKey(pair.Key)) merged.Add(pair.Key, pair.Value);
            if (merged.Count != 23 || !merged.ContainsKey("demon a01") || !merged.ContainsKey("xac_derrin"))
                throw new InvalidDataException("Unexpected actor list.");
            merged.Write(result, this);
        }
    }
    void Repack(string group, string game, string target, params ZipArchive[] packages) {
        string path = group + ".rpk", ext = Packs[group], prefix = "hm_files/" + group + "/";
        Status("Building " + path);
        using (var source = File.OpenRead(Path.Combine(game, path)))
        using (var actors = new MemoryStream()) {
            var index = new Index(source);
            foreach (var zip in packages) {
                foreach (var file in zip.Entries) {
                    if (!file.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || file.Name == "") continue;
                    if (!file.Name.EndsWith(ext, StringComparison.Ordinal) || file.FullName.Length != prefix.Length + file.Name.Length)
                        throw new InvalidDataException("Unexpected file " + file.FullName);
                    string key = file.Name.Substring(0, file.Name.Length - ext.Length);
                    if (group == "Resource" && KeepSteamMenu(key)) continue;
                    var entry = new Entry {Size = file.Length, Zip = file};
                    if (group == "Resource" && key == "actors.rpk") {
                        MergeActors(index[key], entry, actors);
                        entry = new Entry {Input = actors, Size = actors.Length};
                    }
                    index[key] = entry;
                }
            }
            // Repair the final overlay only. Earlier archives have different level layouts.
            if (group == "Resource") RepairLevels(index, false);
            using (var output = new FileStream(Path.Combine(target, path), FileMode.CreateNew, FileAccess.Write))
                index.Write(output, this);
        }
    }


    internal void Verify(string game) {
        foreach (var item in Sources)
            if (!Targets.ContainsKey(item.Key)) CheckOutput(game, item);
        foreach (var item in Targets) CheckOutput(game, item);
    }

    void CheckOutput(string game, KeyValuePair<string,string> item) {
        Status("Verifying " + item.Key);
        Check(Path.Combine(game, item.Key), item.Value, "The installed data differs from the tested build.");
    }

    static string Absolute(string path) {
        if (String.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) || path.Length < 3 ||
            path[1] != ':' || (path[2] != '\\' && path[2] != '/'))
            throw new ArgumentException("Choose a full folder path on a local drive.");
        return Path.GetFullPath(path);
    }

    internal static string Destination(string parent) {
        string folder = Absolute(parent);
        string trimmed = folder.TrimEnd(DirectoryEnd);
        if (String.Equals(Path.GetFileName(trimmed), Folder, StringComparison.OrdinalIgnoreCase))
            return trimmed;
        return Path.Combine(folder, Folder);
    }

    internal static string Validate(string game, string[] zips, string parent) {
        game = Absolute(game);
        if (!File.Exists(Path.Combine(game, "Exanima.exe")))
            throw new FileNotFoundException("Choose Exanima.exe in your Steam game folder.");
        for (int i = 0; i < ZipNames.Length; ++i) {
            if (!File.Exists(zips[i])) throw new FileNotFoundException("Choose the original ZIP for " + Labels[i] + ".");
            if (new FileInfo(zips[i]).Length != ZipSizes[i])
                throw new InvalidDataException("Wrong file or incomplete download for " + Labels[i] + ".\nChoose the original " + ZipNames[i] + ".");
        }
        string output = Destination(parent);
        if (output.Length > 150) throw new IOException("Choose a shorter installation path so the game and saves will fit.");
        if ((output + "\\").StartsWith(game.TrimEnd(DirectoryEnd) + "\\", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a location outside your Steam game folder.");
        if (Directory.Exists(output) || File.Exists(output))
            throw new IOException("This installation already exists. Open its launcher or choose another location.\n\n" + output);
        string upper = Path.GetDirectoryName(output);
        if (File.Exists(upper)) throw new IOException("Choose a folder for the new installation.");
        if (new DriveInfo(Path.GetPathRoot(output)).AvailableFreeSpace < 12L * 1024 * 1024 * 1024)
            throw new IOException("Choose a drive with at least 12 GB of free space.");
        return output;
    }

    void Extract(ZipArchiveEntry entry, string path) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (entry.Name == "") { Directory.CreateDirectory(path); return; }
        using (Stream source = entry.Open())
        using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            CopyRange(source, output, entry.Length);
    }

    void ExtractLauncher(string stage) {
        string path = Path.Combine(stage, Launcher);
        using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(Launcher)) {
            if (resource == null) throw new InvalidDataException("The setup file is missing its launcher.");
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                CopyRange(resource, output, resource.Length);
        }
    }

    // Only temporary folders created by this build can be discarded.
    static void CleanStage(string stage, string destination) {
        string expected = Path.Combine(Path.GetDirectoryName(destination), ".hm-");
        Guid id;
        if (!stage.StartsWith(expected, StringComparison.OrdinalIgnoreCase) ||
            !Guid.TryParseExact(stage.Substring(expected.Length), "N", out id) ||
            !Directory.Exists(stage)) return;
        RemoveTree(new DirectoryInfo(stage));
    }

    static void RemoveTree(DirectoryInfo dir) {
        if ((dir.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Unexpected link in temporary folder.");
        foreach (var sub in dir.GetDirectories()) RemoveTree(sub);
        foreach (var f in dir.GetFiles()) f.Delete();
        dir.Delete(false);
    }
    
    internal string Install(string game, string[] zips, string parent) {
        string output = Validate(game, zips, parent);
        // Keep source archives and game files read-locked through validation and extraction.
        var inputs = new List<FileStream>();
        done = 0;
        total = 2L * 8615057310L;
        try {
            foreach (string zip in zips) {
                var file = File.OpenRead(zip);
                inputs.Add(file);
                total += file.Length;
            }
            foreach (string name in Sources.Keys) {
                var file = File.OpenRead(Path.Combine(game, name));
                inputs.Add(file);
                total += file.Length;
            }
            for (int i = 0; i < ZipNames.Length; ++i) {
                Status("Checking " + Labels[i]);
                Check(zips[i], Archives[ZipNames[i]], "Choose the original ZIP for " + Labels[i] + ". Its contents have changed.");
            }
            foreach (var item in Sources) {
                Status("Checking Steam files  /  " + item.Key);
                Check(Path.Combine(game, item.Key), item.Value,
                    "Choose a clean Steam copy of Exanima 0.9.5.2g (build 25803178). A required game file differs.");
            }
            string stage = Path.Combine(Path.GetDirectoryName(output), ".hm-" + Guid.NewGuid().ToString("N"));
            if (Directory.Exists(stage)) throw new IOException("Temporary folder already exists. Try again.");
            string target = Path.Combine(stage, "Game");
            Directory.CreateDirectory(stage);
            try {
                Status("Copying the base game");
                Directory.CreateDirectory(target);
                foreach (string name in Sources.Keys) {
                    if (Targets.ContainsKey(name)) continue;
                    using (var file = File.OpenRead(Path.Combine(game, name)))
                    using (var dest = File.Open(Path.Combine(target, name), FileMode.CreateNew, FileAccess.Write))
                        CopyRange(file, dest, file.Length);
                }
                if (File.Exists(Path.Combine(game, "oalsoft.ini")))
                    File.Copy(Path.Combine(game, "oalsoft.ini"), Path.Combine(target, "oalsoft.ini"));
                using (var hm = new ZipArchive(inputs[0], ZipArchiveMode.Read, true))
                using (var patch = new ZipArchive(inputs[1], ZipArchiveMode.Read, true)) {
                    Status("Extracting Hell Mode data");
                    foreach (string file in new [] {"HellmodeObjlib.rpk","HellmodeTex.rpk","hm_files/Exanima.rfp"})
                        Extract(hm.GetEntry(file), Path.Combine(target, Path.GetFileName(file)));
                    foreach (string group in Packs.Keys) Repack(group, game, target, hm, patch);
                }
                Verify(target);
                Status("Preparing UEMM 0.7.1");
                string launcher = Path.Combine(stage, "UEMM") + "\\";
                using (var pack = new ZipArchive(inputs[2], ZipArchiveMode.Read, true)) {
                    foreach (var entry in pack.Entries) {
                        string path = Path.GetFullPath(Path.Combine(launcher, entry.FullName));
                        if (!path.StartsWith(launcher, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("Unexpected file path in UEMM.");
                        Extract(entry, path);
                    }
                }
                ExtractLauncher(stage);
                if (!File.Exists(Path.Combine(launcher, "Exanima Co-op.exe")))
                    throw new InvalidDataException("Missing UEMM executable.");
                token.ThrowIfCancellationRequested();
                Directory.Move(stage, output);
            } catch (Exception failure) {
                try { CleanStage(stage, output); }
                catch (Exception cleanup) {
                    throw new IOException(failure.Message + "\nTemporary files remain in " + stage + "\n" + cleanup.Message, failure);
                }
                throw;
            }
            return output;
        } finally {
            foreach (var handle in inputs) handle.Dispose();
        }
    }
}
