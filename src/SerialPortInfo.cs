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
        public string TopologyDisplay { get; set; }
        public string TopologyRaw { get; set; }
        public DateTime? InsertedAt { get; set; }
        public long InsertionOrder { get; set; }
        public bool IsLatestInsertion { get; set; }

        public bool HasInsertionTime
        {
            get { return InsertedAt.HasValue; }
        }

        public string InsertionText
        {
            get
            {
                if (!InsertedAt.HasValue)
                {
                    return "启动时已连接";
                }

                DateTime insertedAt = InsertedAt.Value;
                string format = insertedAt.Date == DateTime.Today
                    ? "HH:mm:ss"
                    : "MM-dd HH:mm";
                return "插入 " + insertedAt.ToString(format);
            }
        }

        public string IdentityKey
        {
            get
            {
                if (!string.IsNullOrEmpty(DeviceId))
                {
                    return "device:" + DeviceId;
                }

                return "port:" + PortName;
            }
        }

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
                        TopologyDisplay,
                        TopologyRaw,
                        DeviceId,
                        InsertionText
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
                AppendLine(builder, "插入时间", InsertedAt.HasValue
                    ? InsertedAt.Value.ToString("yyyy-MM-dd HH:mm:ss")
                    : "启动时已连接");
                AppendLine(builder, "VID/PID", VidPid);
                AppendLine(builder, "USB 路径", TopologyDisplay);
                AppendLine(builder, "位置", Location);
                AppendLine(builder, "拓扑", TopologyRaw);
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