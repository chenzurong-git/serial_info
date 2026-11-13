using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace SerialInfo
{
    internal sealed class SerialPortInfo
    {
        public string PortName { get; set; }
        public string FriendlyName { get; set; }
        public string Manufacturer { get; set; }
        public string Status { get; set; }
        public string DeviceId { get; set; }
        public string VidPid { get; set; }
        public string Location { get; set; }

        public string DisplayName
        {
            get
            {
                if (string.IsNullOrEmpty(FriendlyName))
                {
                    return "串口设备";
                }

                string name = Regex.Replace(
                    FriendlyName,
                    @"\s*\(COM\d+\)\s*$",
                    string.Empty,
                    RegexOptions.IgnoreCase).Trim();

                return string.IsNullOrEmpty(name) ? "串口设备" : name;
            }
        }

        public string ShortMeta
        {
            get
            {
                List<string> parts = new List<string>();
                if (!string.IsNullOrEmpty(Manufacturer))
                {
                    parts.Add(Manufacturer.Trim());
                }
                if (!string.IsNullOrEmpty(VidPid))
                {
                    parts.Add(VidPid);
                }
                if (parts.Count == 0 && !string.IsNullOrEmpty(Location))
                {
                    parts.Add(Location.Trim());
                }
                return string.Join("  ·  ", parts.ToArray());
            }
        }

        public string SearchText
        {
            get
            {
                return string.Join(
                    " ",
                    new string[]
                    {
                        PortName,
                        FriendlyName,
                        Manufacturer,
                        VidPid,
                        Location,
                        DeviceId
                    });
            }
        }

        public string CopyText
        {
            get
            {
                StringBuilder builder = new StringBuilder();
                AppendLine(builder, "端口", PortName);
                AppendLine(builder, "设备", DisplayName);
                AppendLine(builder, "制造商", Manufacturer);
                AppendLine(builder, "状态", Status);
                AppendLine(builder, "VID/PID", VidPid);
                AppendLine(builder, "位置", Location);
                AppendLine(builder, "设备实例", DeviceId);
                return builder.ToString().TrimEnd();
            }
        }

        private static void AppendLine(StringBuilder builder, string label, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            builder.Append(label);
            builder.Append(": ");
            builder.AppendLine(value.Trim());
        }
    }
}