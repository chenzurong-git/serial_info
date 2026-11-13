# 串口信息

一个轻量的 Windows 托盘串口查看器。程序启动后常驻系统右下角通知区域，单击托盘图标即可查看当前电脑上的串口设备。

![串口信息面板](assets/preview.png)

## 功能

- 托盘常驻：单击图标打开面板，点击面板外部自动收起。
- 实时列表：自动刷新当前可用串口，设备插拔后列表同步更新。
- 设备信息：显示 COM 号、设备名称、工作状态、制造商、VID/PID。
- 快速搜索：按 COM 号或设备名称过滤。
- 一键复制：单击设备卡片复制完整信息；也可用方向键选中后按 Enter。
- 开机自启：右键托盘图标可切换当前用户的开机自动启动。
- 单实例运行：重复双击 exe 会直接唤起已有面板，不会启动多个实例。

## 运行

已构建好的程序位于：

```text
dist\SerialInfo.exe
```

直接双击运行即可。Windows 10/11 自带 .NET Framework 4.8，无需安装额外运行库。

启动后：

1. 在右下角通知区域找到蓝色串口图标。
2. 单击图标打开串口面板。
3. 单击任意设备卡片复制信息。
4. 右键托盘图标可刷新、设置开机启动或退出。

## 构建

环境要求：Windows 10/11，内置 .NET Framework 4.8 编译器。

双击 `build.cmd`，或在 PowerShell 中执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

构建输出：

```text
dist\SerialInfo.exe
```

重新构建前需要先从托盘菜单退出正在运行的 `SerialInfo.exe`。

## 实现说明

- 程序使用 .NET Framework WinForms 实现，无第三方依赖。
- 串口枚举通过 Windows SetupAPI 完成，不依赖 WMI，也不需要管理员权限。
- 界面按系统 DPI 缩放，支持高分辨率屏幕。
- 开机启动只写入当前用户注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`。
- 程序不会主动打开串口，因此不会占用或干扰正在使用串口的软件。
- 运行异常日志位于 `%LOCALAPPDATA%\SerialInfo\error.log`。

## 目录

```text
src\                  C# 源码
tools\GenerateIcon.ps1 图标生成脚本
assets\SerialInfo.ico 程序与托盘图标
build.ps1            构建脚本
build.cmd            带执行策略绕过的构建入口
dist\SerialInfo.exe  构建产物
```

如果不再使用，请先在托盘菜单中关闭“开机自动启动”，再退出程序并删除 exe。