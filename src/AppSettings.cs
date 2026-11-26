using System;
using System.IO;
using System.Text;

namespace SerialInfo
{
    internal static class AppSettings
    {
        private const string HideBluetoothKey = "HideBluetoothPorts";

        private static readonly object SyncRoot = new object();
        private static bool _loaded;
        private static bool _hideBluetoothPorts;

        public static event EventHandler Changed;

        public static bool HideBluetoothPorts
        {
            get
            {
                lock (SyncRoot)
                {
                    EnsureLoaded();
                    return _hideBluetoothPorts;
                }
            }
            set
            {
                bool changed = false;
                lock (SyncRoot)
                {
                    EnsureLoaded();
                    if (_hideBluetoothPorts != value)
                    {
                        _hideBluetoothPorts = value;
                        Save();
                        changed = true;
                    }
                }

                if (changed)
                {
                    RaiseChanged();
                }
            }
        }

        private static void RaiseChanged()
        {
            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(null, EventArgs.Empty);
            }
        }

        private static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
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
                    string line = (lines[i] ?? string.Empty).Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int separator = line.IndexOf('=');
                    if (separator <= 0 || separator + 1 >= line.Length)
                    {
                        continue;
                    }

                    string key = line.Substring(0, separator).Trim();
                    string value = line.Substring(separator + 1).Trim();
                    if (string.Equals(key, HideBluetoothKey, StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsed;
                        if (bool.TryParse(value, out parsed))
                        {
                            _hideBluetoothPorts = parsed;
                        }
                        else if (string.Equals(value, "1", StringComparison.Ordinal))
                        {
                            _hideBluetoothPorts = true;
                        }
                        else if (string.Equals(value, "0", StringComparison.Ordinal))
                        {
                            _hideBluetoothPorts = false;
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Load app settings", exception);
            }
        }

        private static void Save()
        {
            try
            {
                string path = GetPath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string[] lines = new string[]
                {
                    HideBluetoothKey + "=" + (_hideBluetoothPorts ? "true" : "false")
                };
                File.WriteAllLines(path, lines, Encoding.UTF8);
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Save app settings", exception);
            }
        }

        private static string GetPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SerialInfo",
                "settings.txt");
        }
    }
}
