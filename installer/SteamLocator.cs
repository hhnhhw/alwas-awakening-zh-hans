using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Text;
using Microsoft.Win32;

namespace AlwaZhHansInstaller
{
    internal static class SteamLocator
    {
        private const string AppId = "549260";
        private const string GameExecutable = "AlwasAwakening.exe";
        private const int MaxVdfBytes = 4 * 1024 * 1024;
        private const int MaxVdfDepth = 64;

        internal static IEnumerable<string> FindGameDirectories()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string directory = AppDomain.CurrentDomain.BaseDirectory;
            if (IsGameDirectory(ref directory, seen))
                yield return directory;

            const string uninstall = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Steam App " + AppId;
            foreach (string location in ReadRegistryValues(uninstall, "InstallLocation"))
            {
                directory = location;
                if (IsGameDirectory(ref directory, seen))
                    yield return directory;
            }

            var steamRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in ReadRegistryValues(@"Software\Valve\Steam", "SteamPath", "InstallPath"))
            {
                string root = NormalizeDirectory(path);
                if (root == null || !steamRoots.Add(root))
                    continue;

                // The primary library does not depend on libraryfolders.vdf being readable.
                libraries.Add(root);
                var folders = FindEntry(ReadVdf(Path.Combine(root, "steamapps", "libraryfolders.vdf")), "libraryfolders");
                if (folders == null || folders.Children == null)
                    continue;

                foreach (VdfEntry entry in folders.Children)
                {
                    if (!IsLibraryIndex(entry.Key))
                        continue;

                    // Older Steam clients stored the path directly under the index.
                    VdfEntry pathEntry = entry.Children == null ? entry : FindEntry(entry.Children, "path");
                    if (pathEntry != null)
                    {
                        string library = NormalizeDirectory(pathEntry.Value);
                        if (library != null)
                            libraries.Add(library);
                    }
                }
            }

            foreach (string library in libraries)
            {
                string steamapps = Path.Combine(library, "steamapps");
                var state = FindEntry(ReadVdf(Path.Combine(steamapps, "appmanifest_" + AppId + ".acf")), "AppState");
                if (state == null || state.Children == null)
                    continue;

                var id = FindEntry(state.Children, "appid");
                var installDir = FindEntry(state.Children, "installdir");
                if ((id != null && id.Value != AppId) || installDir == null || !IsDirectoryName(installDir.Value))
                    continue;

                directory = Path.Combine(steamapps, "common", installDir.Value);
                if (IsGameDirectory(ref directory, seen))
                    yield return directory;
            }
        }

        private static List<string> ReadRegistryValues(string subkey, params string[] names)
        {
            var paths = new List<string>();
            foreach (RegistryHive hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
            {
                foreach (RegistryView view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
                {
                    try
                    {
                        using (RegistryKey root = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey key = root.OpenSubKey(subkey, false))
                        {
                            if (key == null)
                                continue;

                            foreach (string name in names)
                            {
                                string value = key.GetValue(name, null) as string;
                                if (!String.IsNullOrWhiteSpace(value))
                                    paths.Add(value);
                            }
                        }
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    catch (SecurityException) { }
                }
            }
            return paths;
        }

        private static string NormalizeDirectory(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
                return null;

            path = path.Replace('/', '\\');
            bool drive = path.Length >= 3 && path[1] == ':' && path[2] == '\\';
            bool unc = path.StartsWith(@"\\", StringComparison.Ordinal) &&
                !path.StartsWith(@"\\?\", StringComparison.Ordinal) && !path.StartsWith(@"\\.\", StringComparison.Ordinal);
            if (!drive && !unc)
                return null;

            try
            {
                string full = Path.GetFullPath(path);
                string root = Path.GetPathRoot(full);
                return full.Length > root.Length ? full.TrimEnd('\\') : root;
            }
            catch (ArgumentException) { return null; }
            catch (IOException) { return null; }
            catch (NotSupportedException) { return null; }
            catch (SecurityException) { return null; }
        }

        private static bool IsGameDirectory(ref string path, HashSet<string> seen)
        {
            path = NormalizeDirectory(path);
            // This is a discovery filter only; the installer validates the original game hash.
            return path != null && !seen.Contains(path) && File.Exists(Path.Combine(path, GameExecutable)) && seen.Add(path);
        }

        private static bool IsDirectoryName(string value)
        {
            // Steam stores a single directory name relative to steamapps\common.
            return !String.IsNullOrWhiteSpace(value) && !value.EndsWith(".", StringComparison.Ordinal) &&
                !value.EndsWith(" ", StringComparison.Ordinal) && value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        private static bool IsLibraryIndex(string value)
        {
            if (value.Length == 0)
                return false;
            foreach (char c in value)
                if (c < '0' || c > '9')
                    return false;
            return true;
        }

        private static VdfEntry FindEntry(List<VdfEntry> entries, string key)
        {
            if (entries != null)
                foreach (VdfEntry entry in entries)
                    if (String.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase))
                        return entry;
            return null;
        }

        private static List<VdfEntry> ReadVdf(string path)
        {
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                {
                    if (stream.Length > MaxVdfBytes)
                        return null;
                    using (var reader = new StreamReader(stream, new UTF8Encoding(false, true), true))
                    {
                        string text = reader.ReadToEnd();
                        int position = 0;
                        List<VdfEntry> result;
                        return TryReadEntries(text, ref position, 0, out result) ? result : null;
                    }
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (SecurityException) { return null; }
            catch (ArgumentException) { return null; }
            catch (NotSupportedException) { return null; }
        }

        private sealed class VdfEntry
        {
            internal string Key;
            internal string Value;
            internal List<VdfEntry> Children;
        }

        private enum Token { End, Text, Open, Close, Invalid }

        private static bool TryReadEntries(string text, ref int position, int depth, out List<VdfEntry> entries)
        {
            entries = null;
            if (depth > MaxVdfDepth)
                return false;

            entries = new List<VdfEntry>();
            while (true)
            {
                string key, value;
                Token token = ReadToken(text, ref position, out key);
                if (token == Token.End)
                    return depth == 0;
                if (token == Token.Close)
                    return depth != 0;
                if (token != Token.Text)
                    return false;

                var entry = new VdfEntry { Key = key };
                token = ReadToken(text, ref position, out value);
                if (token == Token.Text)
                    entry.Value = value;
                else if (token != Token.Open || !TryReadEntries(text, ref position, depth + 1, out entry.Children))
                    return false;
                entries.Add(entry);
            }
        }

        private static Token ReadToken(string text, ref int position, out string value)
        {
            value = null;
            while (position < text.Length)
            {
                if (Char.IsWhiteSpace(text[position]))
                    position++;
                else if (text[position] == '/' && position + 1 < text.Length && text[position + 1] == '/')
                    while (position < text.Length && text[position] != '\r' && text[position] != '\n')
                        position++;
                else
                    break;
            }

            if (position == text.Length)
                return Token.End;
            char c = text[position++];
            if (c == '{') return Token.Open;
            if (c == '}') return Token.Close;

            if (c == '"')
            {
                int start = position;
                var builder = new StringBuilder();
                while (position < text.Length)
                {
                    c = text[position++];
                    if (c == '"')
                    {
                        value = builder.ToString();
                        return Token.Text;
                    }
                    // Decode Steam's escaped quotes/backslashes, but don't turn e.g. \t into a tab in a raw path.
                    if (c == '\\' && position < text.Length && (text[position] == '\\' || text[position] == '"'))
                    {
                        // Also accept a raw UNC prefix (two rather than four backslashes).
                        if (position == start + 1 && text[position] == '\\' &&
                            position + 1 < text.Length && text[position + 1] != '\\' && text[position + 1] != '"')
                            builder.Append('\\');
                        c = text[position++];
                    }
                    builder.Append(c);
                }
                return Token.Invalid;
            }

            int unquotedStart = position - 1;
            while (position < text.Length && !Char.IsWhiteSpace(text[position]) &&
                text[position] != '{' && text[position] != '}' && text[position] != '"')
                position++;
            value = text.Substring(unquotedStart, position - unquotedStart);
            return Token.Text;
        }
    }
}
