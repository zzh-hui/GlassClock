using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GlassClock
{
    public class SettingsForm : Form
    {
        private AppConfig _draft;
        private readonly Action<AppConfig> _apply;
        private readonly Action _sync;

        private Panel _nav;
        private Panel _content;
        private Panel[] _pages;
        private Button[] _navButtons;
        private int _selectedNav;

        // 导航配色：未选中透明底、悬停浅灰、选中保持绿色
        private static readonly Color NAV_HOVER = Color.FromArgb(95, 99, 106);
        private static readonly Color NAV_SELECTED = Color.FromArgb(31, 170, 89);

        private TextBox _formatBox;
        private Label _formatPreview;
        private CheckBox _autoStartCheck;
        private CheckBox _useNtpCheck;
        private ComboBox _ntpServerCombo;
        private NumericUpDown _ntpInterval;
        private Label _ntpStatus;
        private RadioButton _layerTop;
        private RadioButton _layerBottom;
        private RadioButton _layerAuto;
        private ComboBox _autoHideCondition;
        private Label _autoHideWarning;
        private VirtualScreenEditor _screenEditor;
        private TrackBar _opacityBar;
        private Label _opacityValue;
        private NumericUpDown _fontSize;
        private Panel _colorPreview;

        public SettingsForm(AppConfig config, Action<AppConfig> apply, Action sync)
        {
            _draft = config.Clone();
            _draft.Normalize();
            _apply = apply;
            _sync = sync;

            Text = "GlassClock 设置";
            Size = new Size(900, 620);
            MinimumSize = new Size(820, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245, 246, 248);
            Font = new Font("Microsoft YaHei", 9);

            BuildUi();
            LoadDraft();
        }

        private void BuildUi()
        {
            _nav = new Panel();
            _nav.Dock = DockStyle.Left;
            _nav.Width = 190;
            _nav.BackColor = Color.FromArgb(30, 33, 39);

            _content = new Panel();
            _content.Dock = DockStyle.Fill;
            _content.BackColor = Color.FromArgb(245, 246, 248);
            Controls.Add(_content);
            Controls.Add(_nav);

            string[] names = { "基本设置", "时间格式", "层级与状态", "位置与显示器", "毛玻璃外观", "关于" };
            _navButtons = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                Button b = new Button();
                b.Text = names[i];
                b.Dock = DockStyle.Top;
                b.Height = 52;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 0;
                b.BackColor = Color.Transparent;
                b.ForeColor = Color.FromArgb(210, 216, 224);
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.Padding = new Padding(18, 0, 8, 0);
                b.Font = new Font("Microsoft YaHei", 10);
                int index = i;
                b.Click += delegate { SelectPage(index); };
                // 悬停底色在 SelectPage 里按选中状态设置：未选中=浅灰，选中=绿色
                b.FlatAppearance.MouseOverBackColor = NAV_HOVER;
                b.FlatAppearance.MouseDownBackColor = NAV_HOVER;
                _navButtons[i] = b;
                _nav.Controls.Add(b);
            }
            for (int i = names.Length - 1; i >= 0; i--) _navButtons[i].BringToFront();

            Label title = new Label();
            title.Text = "GlassClock";
            title.Dock = DockStyle.Top;
            title.Height = 68;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.Padding = new Padding(18, 0, 0, 0);
            title.Font = new Font("Microsoft YaHei", 15, FontStyle.Bold);
            title.ForeColor = Color.White;
            title.BackColor = Color.FromArgb(24, 27, 32);
            _nav.Controls.Add(title);
            title.BringToFront();

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 64;
            bottom.BackColor = Color.White;
            bottom.Padding = new Padding(0, 12, 20, 12);
            Controls.Add(bottom);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Size = new Size(92, 36);
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.BackColor = Color.FromArgb(238, 240, 243);
            cancel.FlatAppearance.BorderColor = Color.FromArgb(210, 214, 220);
            cancel.Click += delegate { Close(); };
            bottom.Controls.Add(cancel);
            cancel.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            cancel.Left = ClientSize.Width - cancel.Width - 20;

            Button apply = new Button();
            apply.Text = "应用";
            apply.Size = new Size(92, 36);
            apply.FlatStyle = FlatStyle.Flat;
            apply.BackColor = Color.FromArgb(31, 170, 89);
            apply.ForeColor = Color.White;
            apply.FlatAppearance.BorderSize = 0;
            apply.Click += delegate { ApplyDraft(); };
            bottom.Controls.Add(apply);
            apply.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            apply.Left = cancel.Left - 104;

            Button ok = new Button();
            ok.Text = "确定";
            ok.Size = new Size(92, 36);
            ok.FlatStyle = FlatStyle.Flat;
            ok.BackColor = Color.FromArgb(24, 120, 70);
            ok.ForeColor = Color.White;
            ok.FlatAppearance.BorderSize = 0;
            ok.Click += delegate { ApplyDraft(); Close(); };
            bottom.Controls.Add(ok);
            ok.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            ok.Left = apply.Left - 104;

            _pages = new Panel[6];
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i] = new Panel();
                _pages[i].Dock = DockStyle.Fill;
                _pages[i].Padding = new Padding(28, 24, 28, 18);
                _pages[i].Visible = false;
                _content.Controls.Add(_pages[i]);
            }

            BuildBasicPage(_pages[0]);
            BuildFormatPage(_pages[1]);
            BuildLayerPage(_pages[2]);
            BuildPositionPage(_pages[3]);
            BuildAppearancePage(_pages[4]);
            BuildAboutPage(_pages[5]);

            SelectPage(0);
        }

        private void BuildBasicPage(Panel p)
        {
            GroupBox startup = Group("开机启动", 10, 10, 780, 100);
            _autoStartCheck = new CheckBox();
            _autoStartCheck.Text = "Windows 登录后自动启动 GlassClock（写入当前用户启动项，无需管理员）";
            _autoStartCheck.Location = new Point(16, 42);
            _autoStartCheck.Size = new Size(740, 30);
            startup.Controls.Add(_autoStartCheck);
            p.Controls.Add(startup);

            GroupBox ntp = Group("NTP 时间服务器", 10, 126, 780, 360);
            _useNtpCheck = new CheckBox();
            _useNtpCheck.Text = "使用 NTP 校准显示时间（不修改系统时间，只修正本软件显示）";
            _useNtpCheck.Location = new Point(16, 40);
            _useNtpCheck.Size = new Size(740, 30);
            ntp.Controls.Add(_useNtpCheck);

            ntp.Controls.Add(LabelAt("服务器", 16, 82, 70));
            _ntpServerCombo = new ComboBox();
            _ntpServerCombo.Location = new Point(92, 78);
            _ntpServerCombo.Size = new Size(360, 30);
            _ntpServerCombo.Items.AddRange(new object[] {
                "ntp.aliyun.com", "ntp1.aliyun.com", "ntp2.aliyun.com",
                "time.windows.com", "time.apple.com", "pool.ntp.org"
            });
            ntp.Controls.Add(_ntpServerCombo);

            Button sync = new Button();
            sync.Text = "立即同步";
            sync.Location = new Point(470, 78);
            sync.Size = new Size(120, 30);
            sync.FlatStyle = FlatStyle.Flat;
            sync.BackColor = Color.FromArgb(31, 170, 89);
            sync.ForeColor = Color.White;
            sync.FlatAppearance.BorderSize = 0;
            sync.Click += delegate
            {
                if (_sync != null) _sync();
                _ntpStatus.Text = "已发起同步请求，稍后显示结果。";
            };
            ntp.Controls.Add(sync);

            ntp.Controls.Add(LabelAt("同步间隔（分钟）", 16, 132, 130));
            _ntpInterval = new NumericUpDown();
            _ntpInterval.Location = new Point(152, 128);
            _ntpInterval.Size = new Size(120, 30);
            _ntpInterval.Minimum = 1;
            _ntpInterval.Maximum = 1440;
            ntp.Controls.Add(_ntpInterval);

            _ntpStatus = new Label();
            _ntpStatus.Location = new Point(16, 186);
            _ntpStatus.Size = new Size(740, 120);
            _ntpStatus.ForeColor = Color.FromArgb(90, 96, 104);
            ntp.Controls.Add(_ntpStatus);

            p.Controls.Add(ntp);
        }

        private void BuildFormatPage(Panel p)
        {
            GroupBox preview = Group("实时预览", 10, 10, 780, 112);
            _formatPreview = new Label();
            _formatPreview.Location = new Point(16, 42);
            _formatPreview.Size = new Size(740, 52);
            _formatPreview.Font = new Font("Microsoft YaHei", 26, FontStyle.Bold);
            _formatPreview.ForeColor = Color.FromArgb(28, 32, 38);
            preview.Controls.Add(_formatPreview);
            p.Controls.Add(preview);

            GroupBox input = Group("自定义格式", 10, 136, 780, 110);
            input.Controls.Add(LabelAt("格式字符串", 16, 40, 90));
            _formatBox = new TextBox();
            _formatBox.Location = new Point(110, 36);
            _formatBox.Size = new Size(520, 32);
            _formatBox.Font = new Font("Consolas", 11);
            _formatBox.TextChanged += delegate { UpdatePreview(); };
            input.Controls.Add(_formatBox);

            string[] presets = { "yyyy-MM-dd HH:mm:ss", "yyyy年MM月dd日 ddd HH:mm", "HH:mm", "MM/dd/yyyy hh:mm tt" };
            for (int i = 0; i < presets.Length; i++)
            {
                Button b = new Button();
                b.Text = presets[i];
                b.Tag = presets[i];
                b.Location = new Point(16 + (i % 2) * 360, 74 + (i / 2) * 34);
                b.Size = new Size(340, 28);
                b.FlatStyle = FlatStyle.Flat;
                b.BackColor = Color.White;
                b.ForeColor = Color.FromArgb(50, 60, 70);
                b.Click += delegate(object sender, EventArgs e)
                {
                    Button bb = sender as Button;
                    if (bb != null) _formatBox.Text = bb.Tag.ToString();
                };
                input.Controls.Add(b);
            }
            p.Controls.Add(input);

            GroupBox help = Group("格式符号说明（大小写敏感）", 10, 260, 780, 300);
            // 固定两列布局：每行一个符号 Label + 一个说明 Label，列宽写死，
            // 不再依赖 Consolas 等宽字体和空格对齐（部分机型字体回退/高 DPI 会错位）。
            Panel guide = new Panel();
            guide.Location = new Point(16, 34);
            guide.Size = new Size(742, 252);
            guide.BackColor = Color.White;
            guide.BorderStyle = BorderStyle.FixedSingle;
            guide.AutoScroll = true;

            string[,] rows = new string[,]
            {
                {"y", "年份，不补零，例如 2026"},
                {"yy", "两位年份，例如 26"},
                {"yyyy", "四位年份，例如 2026"},
                {"M", "月份，不补零，例如 12"},
                {"MM", "两位月份，例如 12"},
                {"MMM", "月份缩写，例如 Dec"},
                {"MMMM", "月份全称，例如 December"},
                {"d", "日期，不补零，例如 9"},
                {"dd", "两位日期，例如 09"},
                {"ddd", "星期缩写，例如 Wed"},
                {"dddd", "星期全称，例如 Wednesday"},
                {"H", "24 小时制小时，不补零，例如 9 / 23"},
                {"HH", "两位 24 小时制小时，例如 09"},
                {"h", "12 小时制小时，不补零"},
                {"hh", "两位 12 小时制小时"},
                {"m", "分钟，不补零；注意小写 m 是分钟"},
                {"mm", "两位分钟"},
                {"s", "秒，不补零"},
                {"ss", "两位秒"},
                {"f / ff / fff", "小数秒，不足位不补零"},
                {"F / FF / FFF", "小数秒，末尾 0 不显示"},
                {"t / tt", "上午/下午标记"},
                {"g / gg / gggg", "纪元（公元等）"},
                {"z / zz / zzz", "时区偏移，例如 +08:00"},
                {"K", "时区信息"},
                {":", "时间分隔符"},
                {"/", "日期分隔符"},
                {"'文字'", "原样输出文字，例如 '现在'"},
                {"\\x", "转义单个字符，避免被当成格式符"},
                {"%", "强制把单个字符解释为格式符"},
            };
            int rowH = 19;
            int line = 0;
            for (int r = 0; r < rows.GetLength(0); r++)
            {
                int top = 6 + line * rowH;
                Label sym = new Label
                {
                    Text = rows[r, 0], Left = 10, Top = top, Width = 118, Height = rowH,
                    Font = new Font("Consolas", 10), ForeColor = Color.FromArgb(28, 32, 38)
                };
                Label desc = new Label
                {
                    Text = rows[r, 1], Left = 132, Top = top, Width = 596, Height = rowH,
                    Font = new Font("Microsoft YaHei", 9), ForeColor = Color.FromArgb(80, 88, 98)
                };
                guide.Controls.Add(sym);
                guide.Controls.Add(desc);
                line++;
            }
            Label tip = new Label
            {
                Text = "提示：M 是月，m 是分；H 是 24 小时，h 是 12 小时。",
                Left = 10, Top = 6 + line * rowH + 6, Width = 718, Height = rowH,
                Font = new Font("Microsoft YaHei", 9, FontStyle.Bold), ForeColor = Color.FromArgb(180, 60, 40)
            };
            guide.Controls.Add(tip);
            help.Controls.Add(guide);
            p.Controls.Add(help);
        }

        private void BuildLayerPage(Panel p)
        {
            GroupBox layer = Group("显示层级", 10, 10, 780, 360);
            _layerTop = new RadioButton();
            _layerTop.Text = "永远在最上层";
            _layerTop.Location = new Point(18, 44);
            _layerTop.Size = new Size(720, 26);
            layer.Controls.Add(_layerTop);

            Label warn = new Label();
            warn.Text = "提示：最上层模式可能遮挡其他窗口内容。时间窗已做鼠标/触摸穿透，不会阻止你点击下面的按钮。";
            warn.Location = new Point(42, 70);
            warn.Size = new Size(700, 34);
            warn.ForeColor = Color.FromArgb(180, 80, 20);
            layer.Controls.Add(warn);

            _layerBottom = new RadioButton();
            _layerBottom.Text = "永远在最下层";
            _layerBottom.Location = new Point(18, 126);
            _layerBottom.Size = new Size(720, 26);
            layer.Controls.Add(_layerBottom);

            Label warn2 = new Label();
            warn2.Text = "提示：最下层模式接近桌面层，最大化窗口通常会盖住时间显示。";
            warn2.Location = new Point(42, 152);
            warn2.Size = new Size(700, 30);
            warn2.ForeColor = Color.FromArgb(110, 116, 124);
            layer.Controls.Add(warn2);

            _layerAuto = new RadioButton();
            _layerAuto.Text = "按窗口状态自动隐藏";
            _layerAuto.Location = new Point(18, 208);
            _layerAuto.Size = new Size(720, 26);
            layer.Controls.Add(_layerAuto);

            layer.Controls.Add(LabelAt("检测条件", 42, 244, 80));
            _autoHideCondition = new ComboBox();
            _autoHideCondition.Location = new Point(128, 240);
            _autoHideCondition.Size = new Size(360, 30);
            _autoHideCondition.DropDownStyle = ComboBoxStyle.DropDownList;
            _autoHideCondition.Items.AddRange(new object[] {
                "有窗口最大化或全屏时隐藏",
                "仅在窗口最大化时隐藏",
                "仅在窗口全屏时隐藏"
            });
            layer.Controls.Add(_autoHideCondition);

            _autoHideWarning = new Label();
            _autoHideWarning.Text = "自动隐藏仅检测时间窗所在屏幕，避免另一块屏幕全屏时误隐藏。";
            _autoHideWarning.Location = new Point(42, 286);
            _autoHideWarning.Size = new Size(700, 44);
            _autoHideWarning.ForeColor = Color.FromArgb(110, 116, 124);
            layer.Controls.Add(_autoHideWarning);

            p.Controls.Add(layer);
        }

        private void BuildPositionPage(Panel p)
        {
            GroupBox box = Group("虚拟屏幕位置编辑", 10, 10, 780, 510);
            _screenEditor = new VirtualScreenEditor(_draft);
            _screenEditor.Location = new Point(16, 38);
            _screenEditor.Size = new Size(740, 430);
            box.Controls.Add(_screenEditor);
            p.Controls.Add(box);
        }

        private void BuildAppearancePage(Panel p)
        {
            GroupBox glass = Group("毛玻璃效果", 10, 10, 780, 240);
            glass.Controls.Add(LabelAt("透明度", 16, 44, 70));
            _opacityBar = new TrackBar();
            _opacityBar.Location = new Point(90, 36);
            _opacityBar.Size = new Size(520, 45);
            _opacityBar.Minimum = 10;
            _opacityBar.Maximum = 100;
            _opacityBar.TickFrequency = 10;
            _opacityBar.ValueChanged += delegate { UpdateOpacityText(); };
            glass.Controls.Add(_opacityBar);

            _opacityValue = new Label();
            _opacityValue.Location = new Point(620, 48);
            _opacityValue.Size = new Size(120, 30);
            _opacityValue.Font = new Font("Microsoft YaHei", 10, FontStyle.Bold);
            glass.Controls.Add(_opacityValue);

            Label tip = new Label();
            tip.Text = "Windows 10/11 会尝试使用亚克力效果；老系统自动降级为半透明背景，不会强制修改分辨率或系统主题。";
            tip.Location = new Point(16, 110);
            tip.Size = new Size(740, 60);
            tip.ForeColor = Color.FromArgb(110, 116, 124);
            glass.Controls.Add(tip);
            p.Controls.Add(glass);

            GroupBox font = Group("字体", 10, 268, 780, 220);
            font.Controls.Add(LabelAt("字号", 16, 46, 60));
            _fontSize = new NumericUpDown();
            _fontSize.Location = new Point(82, 42);
            _fontSize.Size = new Size(120, 30);
            _fontSize.Minimum = 8;
            _fontSize.Maximum = 160;
            font.Controls.Add(_fontSize);

            font.Controls.Add(LabelAt("颜色", 16, 100, 60));
            _colorPreview = new Panel();
            _colorPreview.Location = new Point(82, 96);
            _colorPreview.Size = new Size(64, 34);
            _colorPreview.BorderStyle = BorderStyle.FixedSingle;
            _colorPreview.Click += delegate
            {
                ColorDialog dlg = new ColorDialog();
                dlg.Color = _colorPreview.BackColor;
                if (dlg.ShowDialog(this) == DialogResult.OK) _colorPreview.BackColor = dlg.Color;
            };
            font.Controls.Add(_colorPreview);

            Label colorTip = new Label();
            colorTip.Text = "点击色块选择字体颜色。时间窗文字会随格式变化自动缩放，避免超出窗口。";
            colorTip.Location = new Point(16, 150);
            colorTip.Size = new Size(740, 40);
            colorTip.ForeColor = Color.FromArgb(110, 116, 124);
            font.Controls.Add(colorTip);
            p.Controls.Add(font);
        }

        private void BuildAboutPage(Panel p)
        {
            GroupBox about = Group("关于 GlassClock", 10, 10, 780, 300);
            TextBox text = new TextBox();
            text.Multiline = true;
            text.ReadOnly = true;
            text.Location = new Point(16, 42);
            text.Size = new Size(740, 236);
            text.Font = new Font("Microsoft YaHei", 10);
            text.Text =
                "GlassClock 是一个轻量、可定制的 Windows 毛玻璃时间显示工具。\n\n" +
                "版本：v1.0.0\n" +
                "技术：C# / WinForms / .NET Framework 4.0\n" +
                "仓库：github.com/zzh-hui/GlassClock\n\n" +
                "设计原则：\n" +
                "1. 独立窗口，不注入 explorer.exe，不修改系统主题或任务栏。\n" +
                "2. 时间窗鼠标与触摸事件穿透，不阻挡下方软件操作。\n" +
                "3. 新系统使用亚克力效果，老系统自动降级，保持稳定运行。\n" +
                "4. NTP 只校准本软件显示，不修改 Windows 系统时间。\n" +
                "5. 配置保存在当前用户 AppData 目录，可随时删除恢复默认。";
            about.Controls.Add(text);
            p.Controls.Add(about);
        }

        private GroupBox Group(string title, int x, int y, int w, int h)
        {
            GroupBox g = new GroupBox();
            g.Text = title;
            g.Location = new Point(x, y);
            g.Size = new Size(w, h);
            g.Font = new Font("Microsoft YaHei", 10, FontStyle.Bold);
            g.ForeColor = Color.FromArgb(45, 52, 60);
            return g;
        }

        private Label LabelAt(string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.Size = new Size(w, 28);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private void SelectPage(int index)
        {
            _selectedNav = index;
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].Visible = i == index;
                bool selected = i == index;
                if (selected)
                {
                    _navButtons[i].BackColor = NAV_SELECTED;
                    _navButtons[i].ForeColor = Color.White;
                    // 选中项：悬停仍保持绿色，不改
                    _navButtons[i].FlatAppearance.MouseOverBackColor = NAV_SELECTED;
                    _navButtons[i].FlatAppearance.MouseDownBackColor = NAV_SELECTED;
                }
                else
                {
                    _navButtons[i].BackColor = Color.Transparent;
                    _navButtons[i].ForeColor = Color.FromArgb(210, 216, 224);
                    // 未选中项：悬停浅灰、白字，保证可读
                    _navButtons[i].FlatAppearance.MouseOverBackColor = NAV_HOVER;
                    _navButtons[i].FlatAppearance.MouseDownBackColor = NAV_HOVER;
                }
            }
        }

        private void LoadDraft()
        {
            _autoStartCheck.Checked = _draft.AutoStart;
            _useNtpCheck.Checked = _draft.UseNtp;
            _ntpServerCombo.Text = _draft.NtpServer;
            _ntpInterval.Value = _draft.NtpIntervalMinutes;

            if (_draft.LastNtpSyncUtc == DateTime.MinValue)
                _ntpStatus.Text = "尚未同步。默认使用 ntp.aliyun.com，国内访问延迟较低。";
            else
            {
                TimeSpan offset = TimeSpan.FromTicks(_draft.NtpOffsetTicks);
                _ntpStatus.Text = string.Format("上次同步：{0}（UTC）\n时间偏差：{1} ms\n当前策略：只修正本软件显示，不修改系统时间。",
                    _draft.LastNtpSyncUtc.ToString("yyyy-MM-dd HH:mm:ss"),
                    Math.Round(offset.TotalMilliseconds, 1));
            }

            _formatBox.Text = _draft.TimeFormat;
            UpdatePreview();

            if (_draft.LayerMode == 0) _layerTop.Checked = true;
            else if (_draft.LayerMode == 1) _layerBottom.Checked = true;
            else _layerAuto.Checked = true;
            _autoHideCondition.SelectedIndex = Math.Max(0, Math.Min(2, _draft.AutoHideCondition));

            _opacityBar.Value = _draft.Opacity;
            UpdateOpacityText();
            _fontSize.Value = _draft.FontSize;
            _colorPreview.BackColor = ParseColor(_draft.FontColor, Color.White);
            _screenEditor.RefreshFromConfig();
        }

        private void UpdatePreview()
        {
            if (_formatPreview == null || _formatBox == null) return;
            try
            {
                _formatPreview.Text = DateTime.Now.ToString(_formatBox.Text, CultureInfo.CurrentCulture);
                _formatPreview.ForeColor = Color.FromArgb(28, 32, 38);
            }
            catch
            {
                _formatPreview.Text = "格式字符串无效，将使用 yyyy-MM-dd HH:mm:ss";
                _formatPreview.ForeColor = Color.FromArgb(190, 50, 40);
            }
        }

        private void UpdateOpacityText()
        {
            if (_opacityValue != null) _opacityValue.Text = _opacityBar.Value + "%";
        }

        private Color ParseColor(string value, Color fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(value) && value[0] != '#') value = "#" + value;
                return ColorTranslator.FromHtml(value);
            }
            catch { return fallback; }
        }

        private void ApplyDraft()
        {
            AppConfig c = _draft.Clone();
            c.AutoStart = _autoStartCheck.Checked;
            c.UseNtp = _useNtpCheck.Checked;
            c.NtpServer = string.IsNullOrEmpty(_ntpServerCombo.Text.Trim()) ? "ntp.aliyun.com" : _ntpServerCombo.Text.Trim();
            c.NtpIntervalMinutes = (int)_ntpInterval.Value;
            c.TimeFormat = _formatBox.Text;
            if (_layerTop.Checked) c.LayerMode = 0;
            else if (_layerBottom.Checked) c.LayerMode = 1;
            else c.LayerMode = 2;
            c.AutoHideCondition = Math.Max(0, Math.Min(2, _autoHideCondition.SelectedIndex));
            c.Opacity = _opacityBar.Value;
            c.FontSize = (int)_fontSize.Value;
            c.FontColor = ColorTranslator.ToHtml(_colorPreview.BackColor);
            c.Normalize();

            if (_apply != null) _apply(c);
        }
    }
}
