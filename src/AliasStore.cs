using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SerialInfo
{
    internal static class AliasStore
    {
        public const int MaxAliasLength = 32;

        private static readonly object SyncRoot = new object();
        private static Dictionary<string, string> _aliases;

        public static string GetAlias(SerialPortInfo info)
        {
            if (info == null)
            {
                return null;
            }

            lock (SyncRoot)
            {
                EnsureLoaded();
                string alias;
                return _aliases.TryGetValue(info.IdentityKey, out alias) ? alias : null;
            }
        }

        public static bool HasAlias(SerialPortInfo info)
        {
            return !string.IsNullOrEmpty(GetAlias(info));
        }

        public static void SetAlias(SerialPortInfo info, string alias)
        {
            if (info == null)
            {
                return;
            }

            lock (SyncRoot)
            {
                EnsureLoaded();
                string key = info.IdentityKey;
                string normalized = (alias ?? string.Empty).Trim();
                if (normalized.Length > MaxAliasLength)
                {
                    normalized = normalized.Substring(0, MaxAliasLength).Trim();
                }

                if (normalized.Length == 0)
                {
                    _aliases.Remove(key);
                }
                else
                {
                    _aliases[key] = normalized;
                }

                Save();
            }
        }

        private static void EnsureLoaded()
        {
            if (_aliases != null)
            {
                return;
            }

            _aliases = new Dictionary<string, string>(StringComparer.Ordinal);
            string path = GetPath();
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrEmpty(line))
                    {
                        continue;
                    }

                    int separator = line.IndexOf('\t');
                    if (separator <= 0 || separator + 1 >= line.Length)
                    {
                        continue;
                    }

                    try
                    {
                        string key = Encoding.UTF8.GetString(
                            Convert.FromBase64String(line.Substring(0, separator)));
                        string alias = Encoding.UTF8.GetString(
                            Convert.FromBase64String(line.Substring(separator + 1)));
                        if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(alias))
                        {
                            _aliases[key] = alias;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Load serial aliases", exception);
            }
        }

        private static void Save()
        {
            try
            {
                string path = GetPath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                List<string> lines = new List<string>();

                foreach (KeyValuePair<string, string> pair in _aliases)
                {
                    string key = Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Key));
                    string alias = Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Value));
                    lines.Add(key + "\t" + alias);
                }

                File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Save serial aliases", exception);
            }
        }

        private static string GetPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SerialInfo",
                "aliases.txt");
        }
    }
}