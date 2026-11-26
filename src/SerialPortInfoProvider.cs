using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SerialInfo
{
    internal static class SerialPortInfoProvider
    {
        private static Guid PortsClassGuid =
            new Guid("4d36e978-e325-11ce-bfc1-08002be10318");
        private static readonly object QueryLock = new object();

        public static List<SerialPortInfo> Query()
        {
            lock (QueryLock)
            {
                return QueryCore();
            }
        }

        public static string[] ObservePortNames()
        {
            int visibleCount;
            return ObservePortNames(false, out visibleCount);
        }

        public static string[] ObservePortNames(bool excludeBluetoothFromCount, out int visibleCount)
        {
            lock (QueryLock)
            {
                HashSet<string> bluetoothPorts = excludeBluetoothFromCount
                    ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    : null;
                string[] names = GetPortNames(bluetoothPorts);
                PortInsertionTracker.Observe(names, null);

                if (excludeBluetoothFromCount && bluetoothPorts != null && bluetoothPorts.Count > 0)
                {
                    int count = 0;
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (!bluetoothPorts.Contains(names[i]))
                        {
                            count++;
                        }
                    }
                    visibleCount = count;
                }
                else
                {
                    visibleCount = names.Length;
                }

                return names;
            }
        }

        private static List<SerialPortInfo> QueryCore()
        {
            Dictionary<string, SerialPortInfo> discovered =
                new Dictionary<string, SerialPortInfo>(StringComparer.OrdinalIgnoreCase);

            try
            {
                QuerySetupApi(discovered);
            }
            catch
            {
                // Fall back to the current SERIALCOMM list below.
            }

            string[] currentPorts = GetPortNames();
            for (int i = 0; i < currentPorts.Length; i++)
            {
                string portName = currentPorts[i];
                if (!discovered.ContainsKey(portName))
                {
                    SerialPortInfo fallback = new SerialPortInfo();
                    fallback.PortName = portName;
                    fallback.FriendlyName = "串口设备";
                    fallback.Status = "可用";
                    fallback.Location = "当前系统已注册";
                    fallback.TopologyDisplay = "内置或虚拟串口";
                    discovered[portName] = fallback;
                }
            }

            List<SerialPortInfo> result = new List<SerialPortInfo>(discovered.Values);
            PortInsertionTracker.Observe(currentPorts, result);
            result.Sort(ComparePorts);
            return result;
        }

        public static string[] GetPortNames()
        {
            return GetPortNames(null);
        }

        private static string[] GetPortNames(HashSet<string> bluetoothPorts)
        {
            HashSet<string> ports = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool setupApiAvailable = false;

            try
            {
                setupApiAvailable = TryReadPresentPortNames(ports, bluetoothPorts);
            }
            catch
            {
                ports.Clear();
                if (bluetoothPorts != null)
                {
                    bluetoothPorts.Clear();
                }
            }

            if (!setupApiAvailable)
            {
                ports.Clear();
                try
                {
                    string[] names = SerialPort.GetPortNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        string name = (names[i] ?? string.Empty).Trim();
                        if (name.Length > 0)
                        {
                            ports.Add(name.ToUpperInvariant());
                        }
                    }
                }
                catch
                {
                }

                if (ports.Count == 0)
                {
                    try
                    {
                        using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                            @"HARDWARE\DEVICEMAP\SERIALCOMM"))
                        {
                            if (key != null)
                            {
                                string[] valueNames = key.GetValueNames();
                                for (int i = 0; i < valueNames.Length; i++)
                                {
                                    string name = Convert.ToString(key.GetValue(valueNames[i]));
                                    if (!string.IsNullOrEmpty(name))
                                    {
                                        ports.Add(name.Trim().ToUpperInvariant());
                                    }
                                }
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }

            string[] result = new string[ports.Count];
            ports.CopyTo(result);
            Array.Sort(result, ComparePortNames);
            return result;
        }

        private static bool TryReadPresentPortNames(
            HashSet<string> ports,
            HashSet<string> bluetoothPorts)
        {
            IntPtr deviceInfoSet = NativeMethods.SetupDiGetClassDevs(
                ref PortsClassGuid,
                IntPtr.Zero,
                IntPtr.Zero,
                NativeMethods.DIGCF_PRESENT);

            if (deviceInfoSet == IntPtr.Zero || deviceInfoSet == new IntPtr(-1))
            {
                return false;
            }

            try
            {
                uint index = 0;
                while (true)
                {
                    NativeMethods.SP_DEVINFO_DATA deviceInfoData =
                        new NativeMethods.SP_DEVINFO_DATA();
                    deviceInfoData.cbSize =
                        (uint)Marshal.SizeOf(typeof(NativeMethods.SP_DEVINFO_DATA));

                    if (!NativeMethods.SetupDiEnumDeviceInfo(
                        deviceInfoSet,
                        index,
                        ref deviceInfoData))
                    {
                        break;
                    }

                    index++;

                    string portName = ReadPortName(deviceInfoSet, ref deviceInfoData);
                    if (string.IsNullOrEmpty(portName))
                    {
                        continue;
                    }

                    string normalizedPort = portName.Trim().ToUpperInvariant();
                    if (Regex.IsMatch(normalizedPort, @"^COM\d+$", RegexOptions.IgnoreCase))
                    {
                        ports.Add(normalizedPort);
                        if (bluetoothPorts != null)
                        {
                            string deviceId = ReadDeviceInstanceId(deviceInfoSet, ref deviceInfoData);
                            string friendlyName = SerialPortInfo.IsBluetoothDevice(deviceId, null, null, null)
                                ? null
                                : ReadStringProperty(
                                    deviceInfoSet,
                                    ref deviceInfoData,
                                    NativeMethods.SPDRP_FRIENDLYNAME);
                            if (SerialPortInfo.IsBluetoothDevice(deviceId, friendlyName, null, null))
                            {
                                bluetoothPorts.Add(normalizedPort);
                            }
                        }
                    }
                }

                return true;
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }

        private static void QuerySetupApi(Dictionary<string, SerialPortInfo> discovered)
        {
            IntPtr deviceInfoSet = NativeMethods.SetupDiGetClassDevs(
                ref PortsClassGuid,
                IntPtr.Zero,
                IntPtr.Zero,
                NativeMethods.DIGCF_PRESENT);

            if (deviceInfoSet == IntPtr.Zero || deviceInfoSet == new IntPtr(-1))
            {
                return;
            }

            try
            {
                uint index = 0;
                while (true)
                {
                    NativeMethods.SP_DEVINFO_DATA deviceInfoData =
                        new NativeMethods.SP_DEVINFO_DATA();
                    deviceInfoData.cbSize =
                        (uint)Marshal.SizeOf(typeof(NativeMethods.SP_DEVINFO_DATA));

                    if (!NativeMethods.SetupDiEnumDeviceInfo(deviceInfoSet, index, ref deviceInfoData))
                    {
                        break;
                    }

                    index++;

                    string portName = ReadPortName(deviceInfoSet, ref deviceInfoData);
                    if (string.IsNullOrEmpty(portName))
                    {
                        continue;
                    }

                    string normalizedPort = portName.Trim().ToUpperInvariant();
                    if (!Regex.IsMatch(normalizedPort, @"^COM\d+$", RegexOptions.IgnoreCase))
                    {
                        continue;
                    }

                    string friendlyName = ReadStringProperty(
                        deviceInfoSet, ref deviceInfoData, NativeMethods.SPDRP_FRIENDLYNAME);
                    string deviceDescription = ReadStringProperty(
                        deviceInfoSet, ref deviceInfoData, NativeMethods.SPDRP_DEVICEDESC);
                    string manufacturer = ReadStringProperty(
                        deviceInfoSet, ref deviceInfoData, NativeMethods.SPDRP_MFG);
                    string location = ReadStringProperty(
                        deviceInfoSet, ref deviceInfoData, NativeMethods.SPDRP_LOCATION_INFORMATION);
                    string hardwareId = ReadStringProperty(
                        deviceInfoSet, ref deviceInfoData, NativeMethods.SPDRP_HARDWAREID);
                    string deviceId = ReadDeviceInstanceId(deviceInfoSet, ref deviceInfoData);

                    SerialPortInfo info = new SerialPortInfo();
                    info.PortName = normalizedPort;
                    info.FriendlyName = FirstNonEmpty(friendlyName, deviceDescription, "串口设备");
                    info.Manufacturer = manufacturer;
                    info.Status = ReadStatus(ref deviceInfoData);
                    info.DeviceId = deviceId;
                    info.VidPid = ExtractVidPid(FirstNonEmpty(deviceId, hardwareId, string.Empty));
                    info.Location = location;

                    string topologyDisplay;
                    string topologyRaw;
                    ReadTopology(
                        deviceInfoData.DevInst,
                        location,
                        deviceId,
                        out topologyDisplay,
                        out topologyRaw);
                    info.TopologyDisplay = topologyDisplay;
                    info.TopologyRaw = topologyRaw;

                    discovered[normalizedPort] = info;
                }
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }

        private static void ReadTopology(
            uint devInst,
            string location,
            string deviceId,
            out string topologyDisplay,
            out string topologyRaw)
        {
            List<string> labels = new List<string>();
            List<string> rawNodes = new List<string>();
            uint current = devInst;

            for (int depth = 0; depth < 8; depth++)
            {
                uint parentDevInst;
                if (NativeMethods.CM_Get_Parent(out parentDevInst, current, 0) != 0)
                {
                    break;
                }

                string parentId = ReadDeviceId(parentDevInst);
                if (string.IsNullOrEmpty(parentId))
                {
                    break;
                }

                labels.Add(ReadParentLabel(parentId));
                rawNodes.Add(parentId);
                current = parentDevInst;

                if (parentId.StartsWith(@"USB\ROOT_HUB", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }

            labels.Reverse();
            rawNodes.Reverse();

            string portLabel = FormatLocation(location);
            if (!string.IsNullOrEmpty(portLabel))
            {
                labels.Add(portLabel);
            }

            if (labels.Count == 0)
            {
                labels.Add("内置或虚拟串口");
            }

            if (!string.IsNullOrEmpty(deviceId))
            {
                rawNodes.Add(deviceId);
            }

            List<string> displayLabels = new List<string>(labels);
            displayLabels.Reverse();
            topologyDisplay = string.Join("  \u2190  ", displayLabels.ToArray());
            topologyRaw = string.Join(" > ", rawNodes.ToArray());
        }

        private static string ReadDeviceId(uint devInst)
        {
            StringBuilder builder = new StringBuilder(512);
            return NativeMethods.CM_Get_Device_ID(
                devInst,
                builder,
                builder.Capacity,
                0) == 0
                ? builder.ToString()
                : null;
        }

        private static string ReadParentLabel(string deviceId)
        {
            string friendlyName = null;
            string description = null;
            string location = null;

            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Enum\" + deviceId,
                    false))
                {
                    if (key != null)
                    {
                        friendlyName = NormalizeDeviceText(
                            Convert.ToString(key.GetValue("FriendlyName")));
                        description = NormalizeDeviceText(
                            Convert.ToString(key.GetValue("DeviceDesc")));
                        location = NormalizeDeviceText(
                            Convert.ToString(key.GetValue("LocationInformation")));
                    }
                }
            }
            catch
            {
            }

            string label;
            if (!string.IsNullOrEmpty(friendlyName))
            {
                label = friendlyName;
            }
            else if (!string.IsNullOrEmpty(description))
            {
                label = description;
            }
            else if (deviceId.StartsWith(@"USB\ROOT_HUB", StringComparison.OrdinalIgnoreCase))
            {
                label = "USB 根集线器";
            }
            else
            {
                string vidPid = ExtractVidPid(deviceId);
                label = string.IsNullOrEmpty(vidPid) ? "USB 设备" : "USB Hub " + vidPid;
            }

            bool compactHub =
                label.IndexOf("Generic USB Hub", StringComparison.OrdinalIgnoreCase) >= 0;
            if (compactHub)
            {
                label = "Hub";
            }

            if (deviceId.StartsWith(@"USB\ROOT_HUB", StringComparison.OrdinalIgnoreCase))
            {
                label = deviceId.IndexOf(
                    "ROOT_HUB30",
                    StringComparison.OrdinalIgnoreCase) >= 0
                    ? "本机 USB 3.0"
                    : "本机 USB";
            }

            if (!deviceId.StartsWith(@"USB\ROOT_HUB", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrEmpty(location))
            {
                Match match = Regex.Match(
                    location,
                    @"Port_#(\d+)\.Hub_#(\d+)",
                    RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    int portNumber;
                    if (int.TryParse(match.Groups[1].Value, out portNumber))
                    {
                        label += compactHub
                            ? " " + portNumber
                            : "（端口 " + portNumber + "）";
                    }
                }
            }

            return label;
        }

        private static string NormalizeDeviceText(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            string text = value.Trim();
            if (text.StartsWith("@", StringComparison.Ordinal))
            {
                int separator = text.IndexOf(';');
                if (separator >= 0 && separator + 1 < text.Length)
                {
                    text = text.Substring(separator + 1).Trim();
                }
            }

            return text;
        }

        private static string FormatLocation(string location)
        {
            if (string.IsNullOrEmpty(location))
            {
                return null;
            }

            Match match = Regex.Match(
                location,
                @"Port_#(\d+)\.Hub_#(\d+)",
                RegexOptions.IgnoreCase);
            if (match.Success)
            {
                int portNumber;
                if (int.TryParse(match.Groups[1].Value, out portNumber))
                {
                    return "端口 " + portNumber;
                }
            }

            return location.Trim();
        }
        private static string ReadPortName(
            IntPtr deviceInfoSet,
            ref NativeMethods.SP_DEVINFO_DATA deviceInfoData)
        {
            IntPtr key = NativeMethods.SetupDiOpenDevRegKey(
                deviceInfoSet,
                ref deviceInfoData,
                NativeMethods.DICS_FLAG_GLOBAL,
                0,
                NativeMethods.DIREG_DEV,
                NativeMethods.KEY_READ);

            if (key == IntPtr.Zero || key == new IntPtr(-1))
            {
                return null;
            }

            try
            {
                uint valueType = 0;
                uint dataSize = 0;
                int result = NativeMethods.RegQueryValueEx(
                    key,
                    "PortName",
                    IntPtr.Zero,
                    out valueType,
                    null,
                    ref dataSize);

                if (result != 0 || dataSize == 0 || dataSize > 4096)
                {
                    return null;
                }

                byte[] data = new byte[dataSize];
                result = NativeMethods.RegQueryValueEx(
                    key,
                    "PortName",
                    IntPtr.Zero,
                    out valueType,
                    data,
                    ref dataSize);

                if (result != 0)
                {
                    return null;
                }

                return Encoding.Unicode.GetString(data, 0, (int)dataSize).Trim('\0', ' ', '\r', '\n');
            }
            finally
            {
                NativeMethods.RegCloseKey(key);
            }
        }

        private static string ReadDeviceInstanceId(
            IntPtr deviceInfoSet,
            ref NativeMethods.SP_DEVINFO_DATA deviceInfoData)
        {
            StringBuilder builder = new StringBuilder(1024);
            int requiredSize;
            if (NativeMethods.SetupDiGetDeviceInstanceId(
                deviceInfoSet,
                ref deviceInfoData,
                builder,
                builder.Capacity,
                out requiredSize))
            {
                return builder.ToString();
            }

            return null;
        }

        private static string ReadStringProperty(
            IntPtr deviceInfoSet,
            ref NativeMethods.SP_DEVINFO_DATA deviceInfoData,
            uint property)
        {
            uint propertyType;
            uint requiredSize;
            byte[] buffer = new byte[2048];

            bool success = NativeMethods.SetupDiGetDeviceRegistryProperty(
                deviceInfoSet,
                ref deviceInfoData,
                property,
                out propertyType,
                buffer,
                (uint)buffer.Length,
                out requiredSize);

            if (!success)
            {
                int error = Marshal.GetLastWin32Error();
                if (error != NativeMethods.ERROR_INSUFFICIENT_BUFFER ||
                    requiredSize == 0 ||
                    requiredSize > 65536)
                {
                    return null;
                }

                buffer = new byte[requiredSize];
                success = NativeMethods.SetupDiGetDeviceRegistryProperty(
                    deviceInfoSet,
                    ref deviceInfoData,
                    property,
                    out propertyType,
                    buffer,
                    (uint)buffer.Length,
                    out requiredSize);
            }

            if (!success || requiredSize < 2)
            {
                return null;
            }

            int byteCount = Math.Min((int)requiredSize, buffer.Length);
            string value = Encoding.Unicode.GetString(buffer, 0, byteCount).TrimEnd('\0');

            if (propertyType == NativeMethods.REG_MULTI_SZ)
            {
                string[] values = value.Split(
                    new char[] { '\0' },
                    StringSplitOptions.RemoveEmptyEntries);
                if (values.Length > 0)
                {
                    return values[0].Trim();
                }
            }

            return value.Trim();
        }

        private static string ReadStatus(ref NativeMethods.SP_DEVINFO_DATA deviceInfoData)
        {
            uint status;
            uint problem;
            int result = NativeMethods.CM_Get_DevNode_Status(
                out status,
                out problem,
                deviceInfoData.DevInst,
                0);

            if (result != 0)
            {
                return "可用";
            }

            if ((status & NativeMethods.DN_HAS_PROBLEM) != 0)
            {
                return "异常（代码 " + problem + "）";
            }

            if ((status & NativeMethods.DN_STARTED) != 0)
            {
                return "正常";
            }

            if ((status & NativeMethods.DN_DRIVER_LOADED) != 0)
            {
                return "已加载驱动";
            }

            return "未启动";
        }

        private static string ExtractVidPid(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            Match match = Regex.Match(
                value,
                @"VID_([0-9A-Fa-f]{4}).*?PID_([0-9A-Fa-f]{4})",
                RegexOptions.IgnoreCase);

            if (!match.Success)
            {
                return null;
            }

            return "VID " + match.Groups[1].Value.ToUpperInvariant() +
                   " : PID " + match.Groups[2].Value.ToUpperInvariant();
        }

        private static string FirstNonEmpty(params string[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrEmpty(values[i]))
                {
                    return values[i].Trim();
                }
            }

            return string.Empty;
        }

        private static int ComparePorts(SerialPortInfo left, SerialPortInfo right)
        {
            if (left.InsertionOrder != right.InsertionOrder)
            {
                return right.InsertionOrder.CompareTo(left.InsertionOrder);
            }

            return ComparePortNames(left.PortName, right.PortName);
        }

        private static int ComparePortNames(string left, string right)
        {
            int leftNumber = ParsePortNumber(left);
            int rightNumber = ParsePortNumber(right);

            if (leftNumber >= 0 && rightNumber >= 0)
            {
                return leftNumber.CompareTo(rightNumber);
            }

            if (leftNumber >= 0)
            {
                return -1;
            }

            if (rightNumber >= 0)
            {
                return 1;
            }

            return string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
        }

        private static int ParsePortNumber(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return -1;
            }

            Match match = Regex.Match(value, @"^COM(\d+)$", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return -1;
            }

            int number;
            return int.TryParse(match.Groups[1].Value, out number) ? number : -1;
        }
    }
}