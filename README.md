# Screen Key

Screen Key 是一个独立的 Windows 桌面键鼠面板。它在桌面或普通应用上方显示你选中的按键，按下时点亮，松开时复原。键帽周围透明，鼠标可以穿过面板。

[下载安装包](https://github.com/Arie328/screen-key/releases/download/v1.1.0/ScreenKey-1.1.0-Setup.exe) · [全部版本与校验文件](https://github.com/Arie328/screen-key/releases)

## 设置窗口

![设置窗口中的实时预览、三套主题、透明度和大小调节](docs/settings.png)

## 安装和设置

1. 在 Windows 10 或 11 上运行 `ScreenKey-1.1.0-Setup.exe`。安装在当前用户目录，安装结束时勾选 **Launch Screen Key** 即可启动。
2. 默认面板在主屏幕右下角。双击通知区域的键盘图标，或再次从开始菜单打开 **Screen Key**，即可进入设置。
3. 在 **外观与位置** 调整不透明度（15%–100%）、大小（50%–200%）和主题，变化立即生效。勾选 **解锁位置** 后可以拖动键帽，关闭设置会重新锁定面板。
4. 在 **键位映射** 选择触发键、填写显示文字并指定行号，点击 **新增**。例如选择 `Space`、填入“跳跃”，即可在按空格时点亮“跳跃”。选中已有键可以更新、删除或在行内左右移动。映射仅用于显示。
5. 在 **鼠标** 可以整体开关鼠标，或单独选择左键、右键、中键和两个侧键。中键指按下滚轮。

托盘菜单支持隐藏、显示和退出。设置自动保存在 `%LOCALAPPDATA%\ScreenKey\settings.xml`。应用只检查已配置键位当前是否按下，不保存按键历史，不需要账号、网络服务或 OBS。

## 三种主题

下图由应用的实际绘制代码导出，示例中按下了 W 和鼠标左键。

| 竞速线框 | 复古奶油 | 午夜霓虹 |
| --- | --- | --- |
| ![倾斜键帽、白色细线和黄色高亮](docs/theme-1.png) | ![奶油色键帽、厚底边和珊瑚色高亮](docs/theme-2.png) | ![深紫键面、青色轮廓和淡紫色高亮](docs/theme-3.png) |

三种主题共用同一份键位和鼠标配置。面板使用系统置顶窗口，独占全屏与 Windows 安全桌面不属于已验证的使用场景。

## 从源码构建

使用 64 位 Windows PowerShell 或 PowerShell 7，在仓库根目录运行 `./build.ps1`。脚本调用 Windows .NET Framework 4.x 自带的 C# 编译器与 WPF 程序集，输出 `dist/ScreenKey.exe`。建议使用启用了 .NET Framework 4.8 或更高兼容版本的 Windows。

- `./build.ps1 -Test` 在交互式 Windows 桌面运行界面回归测试，覆盖按键高亮、外观、键位编辑、鼠标选择和配置读写。测试使用临时配置和模拟按键状态。
- `./build.ps1 -Installer` 使用 Inno Setup 6 生成当前用户安装包。
- 安装版可从 Windows 的「已安装的应用」卸载。应用和安装包均未进行 Authenticode 签名。

源代码、键帽、鼠标轮廓及图标均随本仓库按 [MIT License](LICENSE) 发布。
