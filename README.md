# GlassClock

一个轻量、可定制的 Windows 毛玻璃时间显示工具。

它只有一个独立窗口：显示时间、日期或其他自定义格式；鼠标与触摸事件完全穿透，不会挡住下面软件的按钮。设置窗口使用左侧导航 + 右侧内容区的布局，可以在里面调整时间格式、层级、位置、透明度和 NTP 时间服务器。

---

## 当前版本

**v1.1.0 · 透明效果与设置界面优化**

- 目标框架：.NET Framework 4.0
- 技术：C# / WinForms / 少量 Win32 API
- 交付形式：一个小 exe + 配置文件
- 配置文件：`%AppData%\GlassClock\config.xml`

Win10/11 自带可运行的 .NET Framework 4.x 兼容环境；XP SP3 需要安装 .NET Framework 4.0。

---

## 功能

### 1. 时间显示

- 无边框透明窗口
- 鼠标 / 触摸 / 触控笔全部穿透
- 可设置自定义的日期时间格式
- 字体大小、字体颜色、透明度可调
- 逐像素 alpha 半透明玻璃面板：圆角外真正透明，无彩色描边，Win10/11 表现一致
- 不会锁定鼠标，也不会拦截触摸事件

### 2. 时间格式

支持 .NET 日期时间格式字符串，例如：

```text
yyyy-MM-dd HH:mm:ss
yyyy年MM月dd日 ddd HH:mm
HH:mm
MM/dd/yyyy hh:mm tt
```

设置页内置格式符号说明，包括：

- `y` 年
- `M` 月
- `d` 日 / 星期
- `H` 24 小时制
- `h` 12 小时制
- `m` 分钟
- `s` 秒
- `f` / `F` 小数秒
- `t` / `tt` 上午下午
- `z` / `zzz` / `K` 时区
- `g` 纪元
- `:`、`/`、`'文字'`、`\x`、`%`

### 3. 层级

- 永远在最上层
- 永远在最下层
- 按窗口状态自动隐藏：
  - 有窗口最大化或全屏时隐藏
  - 仅在窗口最大化时隐藏
  - 仅在窗口全屏时隐藏

自动隐藏只检测时间窗所在屏幕，避免另一块屏幕全屏时误隐藏。

### 4. 位置

设置页提供虚拟屏幕编辑器：

- 按比例显示所有显示器
- 标记主显示器
- 拖动绿色矩形移动时间窗
- 拖动白色控制点缩放时间窗
- 显示当前坐标和尺寸

### 5. NTP 时间校准

默认使用：

```text
ntp.aliyun.com
```

说明：阿里云 NTP 在国内访问延迟低、稳定性好，但不是“世界公认最准”的绝对时间源；全球参考级时间源通常来自国家授时中心、GPS/北斗或原子钟集群。

GlassClock 的 NTP 功能：

- 使用 UDP 123 端口
- 只修正本软件显示的时间
- **不修改 Windows 系统时间**
- 支持自定义服务器
- 支持同步间隔
- 显示上次同步状态与时间偏差

---

## 兼容性

GlassClock 刻意避开容易导致大屏故障的做法：

- 不注入 `explorer.exe`
- 不安装驱动
- 不注册全局 Hook
- 不修改任务栏
- 不修改系统主题
- 不修改分辨率或 DPI
- 不注册 Shell 扩展
- 不写系统 PATH

透明效果用系统自带的逐像素 alpha 实现，不依赖可能被禁用的透明色键；即使环境不支持也会降级为普通窗口，不会导致闪屏、内存暴涨或分辨率被修改。

### 系统支持

| 系统 | 状态 |
|---|---|
| Windows XP SP3 | 可运行基础时钟，需安装 .NET Framework 4.0 |
| Windows 7 | 可运行，半透明效果 |
| Windows 8 / 8.1 | 可运行，半透明效果 |
| Windows 10 1803+ | 逐像素半透明玻璃效果 |
| Windows 11 | 逐像素半透明玻璃效果 |

---

## 目录结构

```text
GlassClock/
├─ README.md
├─ build.bat
├─ .gitignore
├─ src/GlassClock/
│  ├─ AppConfig.cs
│  ├─ AppContext.cs
│  ├─ NativeMethods.cs
│  ├─ NtpClient.cs
│  ├─ OverlayForm.cs
│  ├─ Program.cs
│  ├─ SettingsForm.cs
│  ├─ VirtualScreenEditor.cs
│  └─ GlassClock.csproj
├─ installer/
│  ├─ GlassClock.nsi     NSIS 安装包脚本（实际用来出安装版）
│  └─ GlassClock.iss     Inno Setup 脚本（备选）
├─ installer-output/
│  └─ GlassClockSetup-1.0.0.exe
└─ bin/Release/
   └─ GlassClock.exe
```

---

## 构建

### 在 Windows 上

双击：

```text
build.bat
```

它会调用 .NET Framework 的 `csc.exe` 编译出：

```text
bin\Release\GlassClock.exe
```

也可以用 Visual Studio 打开：

```text
src/GlassClock/GlassClock.csproj
```

### 在 Linux 沙盒中验证

```bash
cd src/GlassClock
mcs -sdk:4 -target:winexe -out:GlassClock.exe \
  -r:System.dll -r:System.Core.dll -r:System.Drawing.dll \
  -r:System.Windows.Forms.dll -r:System.Xml.dll *.cs
```

### 打安装包

用 NSIS 3（Windows 上装 NSIS 后右键 `.nsi` → Compile，或命令行）：

```text
makensis installer\GlassClock.nsi
```

产物在 `installer-output\GlassClockSetup-1.0.0.exe`。安装向导里有目录选择页，可以改安装路径；桌面快捷方式在组件页里单独勾选，默认不勾。卸载时会问要不要一并删掉 `%AppData%\GlassClock` 的配置。

---

## 使用

到 [Releases](https://github.com/zzh-hui/GlassClock/releases/latest) 下载，两种版本任选：

- **安装版** `GlassClockSetup-1.0.0.exe`：双击安装，向导里可以改安装路径；会写卸载信息，之后能在「应用和功能」里卸载。桌面快捷方式在组件页单独勾选，默认不建。
- **绿色版** `GlassClock.exe`：单文件，放哪都能跑，删掉即卸载。

两个版本的配置都存在 `%AppData%\GlassClock\config.xml`，不写系统设置，不动别的软件。

托盘图标：

- 双击：打开设置
- 右键 → 设置：打开设置
- 右键 → 立即同步时间：手动同步 NTP
- 右键 → 退出：关闭程序

命令行参数：

```text
GlassClock.exe --background
```

只启动时钟，不打开设置界面。此参数由开机自启项使用。

---

## 隐私

- 不采集任何信息
- 不上传文件
- 配置只保存在本机
- NTP 只会向用户指定的时间服务器发送标准 UDP 时间请求

---

## 已知限制

1. “永远在最下层”是普通窗口层的最下层，最大化窗口通常会盖住时间显示。
2. 玻璃面板用逐像素 alpha 绘制，看到的是半透明深色玻璃，不含对窗口背后画面的实时模糊。
3. 鼠标穿透表示时间窗本身不可点击，位置只能在设置窗口里调整。
4. 如果 NTP 服务器不可达，软件会自动继续使用本机时间。
