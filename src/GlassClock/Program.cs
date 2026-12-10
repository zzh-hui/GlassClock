using System;
using System.Threading;
using System.Windows.Forms;

namespace GlassClock
{
    internal static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            _mutex = new Mutex(true, "GlassClock_SingleInstance_6F2A8C31", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("GlassClock 已经在运行。请在托盘图标中打开设置。", "GlassClock",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try { NativeMethods.SetProcessDPIAware(); }
            catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AppContext());

            GC.KeepAlive(_mutex);
        }
    }
}
