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

        public static List<SerialPortInfo> Query()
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
                    discovered[portName] = fallback;
                }
            }

            List<SerialPortInfo> result = new List<SerialPortInfo>(discovered.Values);
            result.Sort(ComparePorts);
            return result;
        }

        public static string[] GetPortNames()
        {
            HashSet<string> ports = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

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

            string[] result = new string[ports.Count];
            ports.CopyTo(result);
            Array.Sort(result, ComparePortNames);
            return result;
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

                    discovered[normalizedPort] = info;
                }
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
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