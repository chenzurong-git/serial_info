using System;
using System.Collections.Generic;

namespace SerialInfo
{
    internal static class PortInsertionTracker
    {
        private static readonly object SyncRoot = new object();
        private static readonly Dictionary<string, Entry> ActivePorts =
            new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private static bool _initialized;
        private static long _lastOrder;

        public static void Observe(string[] portNames, List<SerialPortInfo> ports)
        {
            lock (SyncRoot)
            {
                HashSet<string> current = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                if (portNames != null)
                {
                    for (int i = 0; i < portNames.Length; i++)
                    {
                        string name = Normalize(portNames[i]);
                        if (name.Length > 0)
                        {
                            current.Add(name);
                        }
                    }
                }

                if (ports != null)
                {
                    for (int i = 0; i < ports.Count; i++)
                    {
                        string name = Normalize(ports[i].PortName);
                        if (name.Length > 0)
                        {
                            current.Add(name);
                        }
                    }
                }

                if (!_initialized)
                {
                    foreach (string name in current)
                    {
                        ActivePorts[name] = new Entry(null, 0);
                    }
                    _initialized = true;
                }
                else
                {
                    List<string> removed = new List<string>();
                    foreach (KeyValuePair<string, Entry> pair in ActivePorts)
                    {
                        if (!current.Contains(pair.Key))
                        {
                            removed.Add(pair.Key);
                        }
                    }

                    for (int i = 0; i < removed.Count; i++)
                    {
                        ActivePorts.Remove(removed[i]);
                    }

                    DateTime insertedAt = DateTime.Now;
                    foreach (string name in current)
                    {
                        if (!ActivePorts.ContainsKey(name))
                        {
                            _lastOrder++;
                            ActivePorts[name] = new Entry(insertedAt, _lastOrder);
                        }
                    }
                }

                if (ports != null)
                {
                    long latestOrder = 0;
                    int latestIndex = -1;
                    for (int i = 0; i < ports.Count; i++)
                    {
                        SerialPortInfo info = ports[i];
                        info.IsLatestInsertion = false;
                        Entry entry;
                        if (ActivePorts.TryGetValue(Normalize(info.PortName), out entry))
                        {
                            info.InsertedAt = entry.InsertedAt;
                            info.InsertionOrder = entry.Order;
                            if (info.InsertionOrder > latestOrder)
                            {
                                latestOrder = info.InsertionOrder;
                                latestIndex = i;
                            }
                        }
                        else
                        {
                            info.InsertedAt = null;
                            info.InsertionOrder = 0;
                        }
                    }

                    if (latestIndex >= 0)
                    {
                        ports[latestIndex].IsLatestInsertion = true;
                    }
                }
            }
        }

        private static string Normalize(string portName)
        {
            return string.IsNullOrEmpty(portName)
                ? string.Empty
                : portName.Trim().ToUpperInvariant();
        }

        private sealed class Entry
        {
            public Entry(DateTime? insertedAt, long order)
            {
                InsertedAt = insertedAt;
                Order = order;
            }

            public DateTime? InsertedAt { get; private set; }
            public long Order { get; private set; }
        }
    }
}