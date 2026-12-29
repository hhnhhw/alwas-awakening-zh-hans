using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace AlwaZhHansInstaller
{
    internal enum PatchState { Absent, Installed, Conflict }

    internal static class PatchInstaller
    {
        internal const string Dll = "version.dll";
        internal const string Data = "AlwasAwakeningZH";
        internal const string GameExe = "AlwasAwakening.exe";
        private const string Marker = ".installed-sha256";
        private const string ExpectedDll = "F7E4AC0033A147C13C6EFBD0F4B268B16D261B9B6186B5B7D5847C3844E50084";
        private static readonly string[] DataFiles = { "zh-Hans.txt", "misaki_gothic_2nd.bdf", "zh-Hans-extra.bdf", "misaki.txt", "NOTO-OFL.txt", "PATCH-LICENSE.txt" };
        private static readonly KeyValuePair<string, string>[] GameFiles = {
            new KeyValuePair<string, string>(GameExe, "1626EC99B2DF23F6024DA5EB6889021CE462BAFA4A891FD98F44C7E749988CE7"),
            new KeyValuePair<string, string>(@"AlwasAwakening_Data\Managed\Assembly-CSharp.dll", "6407C6E1A80FFA956247FFFDE215116A76A5302C03B63F2A7562F3C4195E5A2F"),
            new KeyValuePair<string, string>(@"AlwasAwakening_Data\resources.assets", "94A41BBEB6F8B1BE30BEA5067DA00C568BE4DCF4BD13B27BECC186B6A69B9A71")
        };

        internal static Stream Resource(string name)
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AlwaPayload." + name);
            if (stream == null) throw new InvalidDataException("安装程序缺少文件：" + name);
            return stream;
        }

        private static string Digest(Stream stream)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        internal static string FileDigest(string path)
        {
            using (Stream stream = File.OpenRead(path)) return Digest(stream);
        }

        private static FileAttributes? Attributes(string path)
        {
            try { return File.GetAttributes(path); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        private static bool PlainFile(string path)
        {
            FileAttributes? a = Attributes(path);
            return a.HasValue && (a.Value & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0;
        }

        internal static PatchState State(string game)
        {
            string dll = Path.Combine(game, Dll);
            string dir = Path.Combine(game, Data);
            FileAttributes? dirAttributes = Attributes(dir);
            if (!Attributes(dll).HasValue && !dirAttributes.HasValue) return PatchState.Absent;
            if (!PlainFile(dll) || !dirAttributes.HasValue || (dirAttributes.Value & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory ||
                !String.Equals(FileDigest(dll), ExpectedDll, StringComparison.OrdinalIgnoreCase)) return PatchState.Conflict;

            // The marker belongs to the v1.0.0 script installer and to this installer.
            // Legacy installs without a marker are recognized by the patch DLL and all core assets.
            string marker = Path.Combine(dir, Marker);
            if (Attributes(marker).HasValue)
            {
                if (PlainFile(marker) && new FileInfo(marker).Length <= 128 && String.Equals(File.ReadAllText(marker).Trim(), ExpectedDll, StringComparison.OrdinalIgnoreCase) &&
                    DataMatchesInstallation(dir))
                    return PatchState.Installed;
                return PatchState.Conflict;
            }
            for (int i = 0; i < 3; i++)
                if (!MatchesResource(dir, DataFiles[i])) return PatchState.Conflict;
            return PatchState.Installed;
        }

        private static bool DataMatchesInstallation(string directory)
        {
            for (int i = 0; i < 3; i++)
                if (!PlainFile(Path.Combine(directory, DataFiles[i]))) return false;
            return true;
        }

        private static bool MatchesResource(string directory, string name)
        {
            string path = Path.Combine(directory, name);
            if (!PlainFile(path)) return false;
            using (Stream resource = Resource(name))
                return new FileInfo(path).Length == resource.Length &&
                    String.Equals(FileDigest(path), Digest(resource), StringComparison.OrdinalIgnoreCase);
        }

        internal static void VerifyGame(string directory)
        {
            foreach (KeyValuePair<string, string> item in GameFiles)
            {
                string path = Path.Combine(directory, item.Key);
                if (!File.Exists(path)) throw new InvalidOperationException("请选择包含 AlwasAwakening.exe 和游戏数据的目录。\n缺少：" + item.Key);
                if (!String.Equals(FileDigest(path), item.Value, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("游戏文件与已验证的 Windows Steam 版（Build 9019761）不匹配。没有修改游戏文件。\n文件：" + item.Key);
            }
        }

        private static void RequireGameClosed(string game)
        {
            if (!File.Exists(Path.Combine(game, GameExe))) throw new InvalidOperationException("请选择有效的游戏目录。");
            Process[] processes = Process.GetProcessesByName("AlwasAwakening");
            try { if (processes.Length != 0) throw new InvalidOperationException("请完全退出游戏后再试。"); }
            finally { foreach (Process process in processes) process.Dispose(); }
        }

        private static void CopyResource(string name, string output)
        {
            using (Stream input = Resource(name))
            using (Stream file = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None)) input.CopyTo(file);
        }

        internal static bool Install(string game)
        {
            RequireGameClosed(game);
            VerifyGame(game);
            PatchState state = State(game);
            if (state == PatchState.Installed) return false;
            if (state != PatchState.Absent) throw new InvalidOperationException("发现已有 version.dll 或汉化目录，可能属于其他模组。安装程序不会覆盖它们。");
            string stage = Path.Combine(game, ".alwa-zh-install-" + Guid.NewGuid().ToString("N"));
            string stageData = Path.Combine(stage, Data);
            string stageDll = Path.Combine(stage, Dll);
            string targetData = Path.Combine(game, Data);
            string targetDll = Path.Combine(game, Dll);
            Directory.CreateDirectory(stageData);
            try
            {
                foreach (string name in DataFiles) CopyResource(name, Path.Combine(stageData, name));
                CopyResource(Dll, stageDll);
                if (FileDigest(stageDll) != ExpectedDll) throw new InvalidDataException("安装程序内的补丁校验失败，请重新下载。");
                File.WriteAllText(Path.Combine(stageData, Marker), ExpectedDll);
                // Move without replacing any pre-existing files; publish the loader last.
                RequireGameClosed(game);
                Directory.Move(stageData, targetData);
                try { File.Move(stageDll, targetDll); }
                catch { Directory.Move(targetData, stageData); throw; }
            }
            finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
            return true;
        }

        internal static bool Uninstall(string game)
        {
            RequireGameClosed(game);
            PatchState state = State(game);
            if (state == PatchState.Absent) return false;
            if (state != PatchState.Installed) throw new InvalidOperationException("当前文件无法确认为本补丁；没有删除任何文件。");
            string dll = Path.Combine(game, Dll);
            string dir = Path.Combine(game, Data);
            var known = new HashSet<string>(DataFiles, StringComparer.OrdinalIgnoreCase) { Marker, "log.txt", "language.txt" };
            foreach (string entry in Directory.GetFileSystemEntries(dir))
                if (!known.Contains(Path.GetFileName(entry)) || !PlainFile(entry))
                    throw new InvalidOperationException("汉化目录中有额外文件。请先移走该文件，避免误删：" + Path.GetFileName(entry));
            for (int i = 0; i < 3; i++)
                if (!MatchesResource(dir, DataFiles[i]))
                    throw new InvalidOperationException("发现修改过的译文或字库。请先备份并恢复补丁原文件，再卸载：" + DataFiles[i]);

            string stage = Path.Combine(game, ".alwa-zh-remove-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            string stageDll = Path.Combine(stage, Dll);
            string stageData = Path.Combine(stage, Data);
            try
            {
                // Disable the loader before moving its data; roll back if either move fails.
                File.Move(dll, stageDll);
                try { Directory.Move(dir, stageData); }
                catch { File.Move(stageDll, dll); throw; }
            }
            catch { if (Directory.GetFileSystemEntries(stage).Length == 0) Directory.Delete(stage); throw; }
            try { Directory.Delete(stage, true); }
            catch (IOException) { throw new IOException("补丁已停用，但无法清理临时目录：" + stage); }
            catch (UnauthorizedAccessException) { throw new IOException("补丁已停用，但无法清理临时目录：" + stage); }
            return true;
        }
    }
}
