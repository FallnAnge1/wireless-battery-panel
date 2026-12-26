# 无线设备电量面板

Windows 10 / 11 x64 桌面工具，支持键盘、鼠标和蓝牙设备。单文件运行，常驻系统托盘。

**v2.16.4**　[下载 EXE](https://github.com/FallnAnge1/wireless-battery-panel/releases/download/v2.16.4/WirelessBatteryPanel.exe) · [下载 ZIP](https://github.com/FallnAnge1/wireless-battery-panel/releases/download/v2.16.4/wireless-battery-panel-v2.16.4-win-x64.zip) · [校验值](downloads/SHA256SUMS.txt) · [更新记录](CHANGELOG.md)

![休眠与等待响应时的上次电量显示示例](docs/screenshot.png)

上图使用模拟数据展示设备休眠和等待响应时的界面。

## 使用

1. 下载并运行 WirelessBatteryPanel.exe。升级时先从托盘菜单退出旧版，替换原位置的程序。启用开机启动的用户建议保持程序路径一致。
2. 单击托盘图标显示或隐藏悬浮窗，右键打开设置、电量记录和退出菜单。双击设备名称可重命名。
3. 在设置中选择深色、浅色或跟随系统，调整窗口大小、透明度、设备顺序和刷新频率。托盘可合并显示前两台设备，或为每台设备显示独立图标。
4. 在电量记录中切换最近 24 小时和 7 天的曲线。电量变化时记录，稳定时约每 5 分钟记录一次。

## 读取与缓存

- 键盘和鼠标按设备分别保存最近的成功读数。临时读取失败时显示「上次电量」和采样时间，后台按 2、4、8 秒间隔重试，成功后恢复实时显示。
- 重启后先显示缓存并重新检测。接收器持续缺失满 60 秒且经多次扫描确认后清除缓存。蓝牙设备明确断开时清除对应缓存。
- 历史曲线只记录实际采样，使用缓存的时段会留空。首次成功读取前或设备仅上报连接状态时显示「—」。
- 设置、历史和上次电量存放于当前用户的 %LOCALAPPDATA%\WirelessBatteryPanel 目录。分享诊断文件前请检查设备标识和名称。

## 设备支持与验证范围

| 设备 | 功能及验证范围 |
| --- | --- |
| LEOBOG HI98 Pro、G3M PRO | 本机实测电量。共享接收器可通过右键菜单选择键盘型号 |
| 罗技 HID++ 2.x | 查询 0x1004 / 0x1000 电量、充电状态和设备名称，已做协议模拟测试，具体型号待实机验证 |
| 蓝牙设备 | 读取 Windows 提供的电量和充电属性，取决于驱动与设备支持 |
| 标准 HID | 解析设备描述符声明的 Battery Strength 和 Relative State of Charge 字段 |
| 其他 USB 无线接收器 | 按可用协议显示连接状态或电量 |

详细说明见 [协议与设备适配](docs/protocols.md)。

## 本地构建

在 Windows 10/11 64 位系统运行：

```powershell
.\scripts\build.ps1 -Test
```

使用 Windows 自带 .NET Framework C# 编译器与系统 WinRT 元数据。产物为 `dist/WirelessBatteryPanel.exe`。脚本不会安装驱动或启动常驻程序。自检验证解析、充电映射、接收器去重与离线生命周期，不替代真实硬件测试。

可选的本机检查命令：

```powershell
.\dist\WirelessBatteryPanel.exe --inventory-probe inventory.txt
.\dist\WirelessBatteryPanel.exe --ui-test ui-check
```

GUI 测试会临时创建窗口，并在 EXE 同目录保存测试设置和图片；日常使用不需要运行。诊断文件可能含设备标识，提交问题前请自行删去个人信息。

## GitHub 发布

普通提交和 PR 仅构建、运行自检并保存 EXE 产物。以 `Release v` 开头的 main 分支提交，或手动运行工作流时勾选 publish，会在构建通过后创建对应源码版本的 Release。发布前检查 EXE 版本及下载目录的 SHA-256；已存在的版本不会覆盖。发布作业使用仅本仓库的临时 GitHub Actions 令牌，PR 不执行发布作业。

## 项目结构

```text
src/Hi98Battery.cs        主程序及内置自检
src/StandardHidBattery.cs 标准 HID 描述符识别和只读电量提供器
assets/app.ico           内嵌 Windows 软件图标
scripts/build.ps1        本地及 CI 构建
scripts/CreateAppIcon.cs  图标绘制源文件
docs/screenshot.png      总览示例
docs/protocols.md         协议与充电状态边界
```

## 参考

- G3M PRO 协议参考：[G3M-PRO-Controller](https://github.com/BlueEve04/G3M-PRO-Controller)。
- 点阵数字和蓝牙子节点补查借鉴用户提供的 `2.4G-battery-viewer-main` 项目思路，运行时不依赖该 Python 项目。
- Windows 属性：[设备信息属性](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/device-information-properties)、[ChargingState](https://learn.microsoft.com/en-us/windows/win32/properties/props-system-devices-chargingstate)。
