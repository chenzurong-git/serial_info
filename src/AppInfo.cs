using System;

namespace SerialInfo
{
    internal static class AppInfo
    {
        public static string Version
        {
            get
            {
                System.Version version = typeof(AppInfo).Assembly.GetName().Version;
                return version.Major + "." + version.Minor + "." + version.Build;
            }
        }

        public static string DisplayVersion
        {
            get { return "v" + Version; }
        }

        public static string WindowTitle
        {
            get { return "串口信息 " + DisplayVersion; }
        }
    }
}