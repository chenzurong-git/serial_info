using System;
using System.IO;
using System.Text;

namespace SerialInfo
{
    internal static class ErrorReporter
    {
        public static string LogPath
        {
            get
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SerialInfo");
                return Path.Combine(folder, "error.log");
            }
        }

        public static void Write(string context, Exception exception)
        {
            try
            {
                string path = LogPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                StringBuilder message = new StringBuilder();
                message.AppendLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + context);
                message.AppendLine(exception.ToString());
                message.AppendLine();
                File.AppendAllText(path, message.ToString(), Encoding.UTF8);
            }
            catch
            {
            }
        }
    }
}