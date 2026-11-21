using System;
using System.Threading;
using System.Windows.Forms;

namespace SerialInfo
{
    internal static class Program
    {
        private const string MutexName = @"Local\SerialInfoTray.SingleInstance";
        private const string ShowEventName = @"Local\SerialInfoTray.Show";

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SignalExistingInstance();
                    return;
                }

                NativeMethods.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += OnThreadException;
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

                using (EventWaitHandle showEvent = new EventWaitHandle(
                    false,
                    EventResetMode.AutoReset,
                    ShowEventName))
                {
                    TrayApplicationContext context = new TrayApplicationContext(showEvent);
                    try
                    {
                        Application.Run(context);
                    }
                    catch (Exception exception)
                    {
                        ShowFatalError(exception);
                    }
                    finally
                    {
                        context.Dispose();
                    }
                }
            }
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle showEvent = EventWaitHandle.OpenExisting(ShowEventName))
                {
                    showEvent.Set();
                }
            }
            catch (Exception exception)
            {
                ErrorReporter.Write("Signal existing instance", exception);
            }
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ErrorReporter.Write("UI thread exception", e.Exception);
            MessageBox.Show(
                "串口信息遇到一个错误，但托盘程序仍在运行。\n\n" +
                e.Exception.Message + "\n\n日志: " + ErrorReporter.LogPath,
                "串口信息",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = e.ExceptionObject as Exception;
            if (exception != null)
            {
                ErrorReporter.Write("Unhandled exception", exception);
            }
        }

        private static void ShowFatalError(Exception exception)
        {
            ErrorReporter.Write("Fatal startup exception", exception);
            MessageBox.Show(
                "串口信息启动失败。\n\n" + exception.Message + "\n\n日志: " + ErrorReporter.LogPath,
                "串口信息",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}