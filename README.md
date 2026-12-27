# 直播优化助手

Windows 10 / 11，.NET Framework 4.8。每台电脑只需对应架构的一个 EXE。应用不释放私有 DLL，不需要用户安装 Rust。

## 使用与许可

将对应架构的 EXE 放在固定目录运行。打开快手直播伴侣后自动调度，退出后还原。独立使用 OBS 可在「进程」中开启独立调度。详见[使用说明](使用说明.txt)。

[GX-NOClaude](LICENSE) 是自定义源码公开许可，不是 OSI 开源许可。个人非商业使用免费，禁止商用；限制 Anthropic、Claude 相关应用和爬虫使用。普通用户仅因使用过 Claude 不受排除。可在「设置 → 关于 → 查看协议」阅读完整条款。

## 源码

| 目录 | 职责 |
| --- | --- |
| `core/` | Rust 待机检测、进程分类、网页降载、选核及还原 |
| `desktop/Windows/` | 进程快照、计数器、帧率日志、可选组件与偏好 |
| `desktop/Scheduling/` | `Worker` 串行执行，`Engine` 协调采样，`Native` 绑定本程序导出 |
| `desktop/UI/` | `Studio` 窗口与托盘，`Pages` 页面，`Status` 刷新 |
| `tests/` | `Checks.cs` 调度与界面测试 |

## 构建

在与目标架构一致的 Visual C++ Native Tools 环境中打开 PowerShell。需要 Windows SDK、.NET Framework 4.8 SDK、Rust MSVC 和对应目标标准库。输出目录不得已存在。32 位目标将 x64 换成 x86。

```powershell
.\build.ps1 x64 -Tests
.\x64\Check.exe native
.\x64\Check.exe preview
```

`build.ps1` 把 Rust 静态库、C# 模块和图标清单链接为混合模式 EXE。只分发 `x64\直播优化助手-x64.exe` 或 `x86\直播优化助手-x86.exe`。native 需要可读的性能计数器，只调整测试进程自身；preview 离屏渲染六页，重复运行需换文件名前缀。

## 约束与陷阱

- 单文件必须内嵌根目录的 LICENSE，否则单独分发时无法查看协议。验证：在根目录运行 Check.exe preview，比较嵌入文本与源文件。
- 只有待机且没有待还原任务时才允许跳过完整扫描，避免漏掉进程或壁纸还原。验证：`idle.rs` 的触发条件测试和托盘启动检查。
- 核心必须从当前进程绑定，否则用户改名后可能启动失败。验证：仅复制 Check.exe，改名后运行 native。
- 托盘启动必须推迟面板构建，否则待机也会加载全部控件。验证：用 `--auto` 启动，双击托盘图标打开面板。
- 待命图表只读，结束调度时清空选核缓存，避免保留过期偏好。验证：native 的 `read-only mode` 与 `stop standby`。
- 网页降载按会话连续采样，避免短时尖峰和 PID 复用误触发。验证：`pressure.rs` 与 `reused PID`。
- 无壁纸组件时隐藏对应选项，避免误导用户安装。验证：`Checks.cs` 模拟运行与退出。
