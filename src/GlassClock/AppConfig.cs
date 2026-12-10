using System;
using System.IO;
using System.Xml.Serialization;

namespace GlassClock
{
    [XmlRoot("GlassClock")]
    public class AppConfig
    {
        public string TimeFormat { get; set; }
        public bool AutoStart { get; set; }
        public int LayerMode { get; set; } // 0=top, 1=bottom, 2=auto-hide
        public int AutoHideCondition { get; set; } // 0=maximized-or-fullscreen, 1=maximized, 2=fullscreen
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Opacity { get; set; } // 10-100
        public int FontSize { get; set; }
        public string FontColor { get; set; }
        public bool UseNtp { get; set; }
        public string NtpServer { get; set; }
        public int NtpIntervalMinutes { get; set; }
        public long NtpOffsetTicks { get; set; }
        public DateTime LastNtpSyncUtc { get; set; }

        public AppConfig()
        {
            TimeFormat = "yyyy-MM-dd HH:mm:ss";
            AutoStart = false;
            LayerMode = 0;
            AutoHideCondition = 0;
            X = 0;
            Y = 0;
            Width = 420;
            Height = 110;
            Opacity = 68;
            FontSize = 34;
            FontColor = "#FFFFFF";
            UseNtp = true;
            NtpServer = "ntp.aliyun.com";
            NtpIntervalMinutes = 60;
            NtpOffsetTicks = 0;
            LastNtpSyncUtc = DateTime.MinValue;
        }

        public AppConfig Clone()
        {
            AppConfig c = new AppConfig();
            c.TimeFormat = TimeFormat;
            c.AutoStart = AutoStart;
            c.LayerMode = LayerMode;
            c.AutoHideCondition = AutoHideCondition;
            c.X = X;
            c.Y = Y;
            c.Width = Width;
            c.Height = Height;
            c.Opacity = Opacity;
            c.FontSize = FontSize;
            c.FontColor = FontColor;
            c.UseNtp = UseNtp;
            c.NtpServer = NtpServer;
            c.NtpIntervalMinutes = NtpIntervalMinutes;
            c.NtpOffsetTicks = NtpOffsetTicks;
            c.LastNtpSyncUtc = LastNtpSyncUtc;
            return c;
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(TimeFormat)) TimeFormat = "yyyy-MM-dd HH:mm:ss";
            if (Width < 120) Width = 120;
            if (Width > 4000) Width = 4000;
            if (Height < 50) Height = 50;
            if (Height > 2000) Height = 2000;
            if (Opacity < 10) Opacity = 10;
            if (Opacity > 100) Opacity = 100;
            if (FontSize < 8) FontSize = 8;
            if (FontSize > 160) FontSize = 160;
            if (string.IsNullOrEmpty(FontColor)) FontColor = "#FFFFFF";
            if (!FontColor.StartsWith("#")) FontColor = "#" + FontColor;
            if (string.IsNullOrEmpty(NtpServer)) NtpServer = "ntp.aliyun.com";
            if (NtpIntervalMinutes < 1) NtpIntervalMinutes = 1;
            if (NtpIntervalMinutes > 1440) NtpIntervalMinutes = 1440;
            if (LayerMode < 0 || LayerMode > 2) LayerMode = 0;
            if (AutoHideCondition < 0 || AutoHideCondition > 2) AutoHideCondition = 0;
        }
    }

    public static class ConfigStore
    {
        private static readonly string Dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GlassClock");
        private static readonly string ConfigFile = Path.Combine(Dir, "config.xml");

        public static string ConfigPath { get { return ConfigFile; } }

        public static AppConfig Load()
        {
            try
            {
                if (!System.IO.File.Exists(ConfigFile)) return new AppConfig();
                XmlSerializer ser = new XmlSerializer(typeof(AppConfig));
                using (FileStream fs = new FileStream(ConfigFile, FileMode.Open, FileAccess.Read))
                {
                    AppConfig c = ser.Deserialize(fs) as AppConfig;
                    if (c == null) return new AppConfig();
                    c.Normalize();
                    return c;
                }
            }
            catch
            {
                return new AppConfig();
            }
        }

        public static void Save(AppConfig c)
        {
            try
            {
                if (c == null) return;
                c.Normalize();
                if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
                XmlSerializer ser = new XmlSerializer(typeof(AppConfig));
                using (FileStream fs = new FileStream(ConfigFile, FileMode.Create, FileAccess.Write))
                {
                    ser.Serialize(fs, c);
                }
            }
            catch
            {
                // 配置保存失败不应导致程序退出
            }
        }
    }
}
