# CodexModelHud

轻量、零第三方依赖的 OpenAI Codex 桌面版模型实时悬浮监视条（C# / .NET Framework 4.8 / WinForms / x64）。

用于实时查看每次 Codex 主会话实际命中的模型、`reasoning_effort`、思考 token、上下文大小与缓存命中率，方便及时发现会话掉回低档位或切到非预期模型。

## 功能特点

- **清晰分段顶部栏**：彩色状态徽章 + 加粗命中模型（配置模型与实际命中不一致时自动标 `(配:xxx)`）+ 档位/服务层级 + 思考/输出 token + 上下文与缓存命中率 + 更新时间，并带 `1px` 细边框区分深色标题栏。
- **悬停展开深色详情卡片**：
  - 鼠标悬停约 `0.2s` 自动展开，移开约 `0.3s` 自动收起；
  - 左键单击顶部栏、点击 `▾`/`▴` 或右键菜单可固定展开/收起；
  - 详情卡片展示状态判定、命中/配置模型、档位/层级、本轮思考/输出与思考占比、单步思考/输出、上下文/缓存明细、短响应 ID、会话文件名，以及**最近 5 次响应轨迹（最新在前）**。
- **自动贴靠 Codex 窗口**：
  - 自动适配 Microsoft Store 版 `OpenAI.Codex`（窗口进程 `ChatGPT.exe`）与传统 `Codex` 进程窗口；
  - 默认贴靠右上角标题栏内（避开最小化/最大化/关闭按钮），Codex 最小化或切到后台时自动隐藏；
  - 无激活焦点设计（`WS_EX_NOACTIVATE`），不抢输入光标；按住左键拖动可微调相对偏移位置。
- **智能过滤后台审核子代理**：自动跳过仅包含 `codex-auto-review` 的 `guardian` 子会话，优先显示你的主对话。

## 颜色状态说明

- **绿色（正常）**：实际命中 `gpt-6.3*` 且推理档位与思考量正常。
- **橙色（偏低）**：`gpt-6.3*` 掉回 `medium`/`low` 档，或高档位下输出 > 100 tok 但思考 < 50 tok。
- **红色（切模）**：实际命中非 `gpt-6.3*` 模型（例如 `gpt-6-luna`）。
- **灰色（等待）**：尚未读取到可用会话数据。

## 右键 / 托盘菜单

- **固定展开详情卡片 / 取消固定详情卡片**：手动锁定或收起深色详情面板。
- **跟随 Codex 窗口**：仅在 Codex 前台且未最小化时贴靠显示（默认，切换时提供 3 秒焦点宽限期）。
- **始终置顶显示**：固定在屏幕自由位置常驻显示（双击托盘图标可快速切换）。
- **重置位置**：恢复默认贴靠偏移量。
- **打开会话日志目录**：在资源管理器中打开 `%USERPROFILE%\.codex\sessions`。
- **开机自启**：仅在手动点击勾选时写入 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`。
- **退出**：停止监视并退出。

## 隐私与安全说明

- **纯本地只读**：仅以 `FileShare.ReadWrite | FileShare.Delete` 增量读取 `%USERPROFILE%\.codex\sessions\YYYY\MM\DD\rollout-*.jsonl`。
- **不联网、不改本体、不读凭证**：不发送任何网络请求，不读取 `auth.json`，不修改 Codex 客户端文件，不消耗 API / 套餐额度。
- 本仓库仅包含源码，不含个人会话日志或编译产物。

## 环境要求与构建

- Windows 10 / 11（64 位）
- .NET Framework 4.8 Runtime（运行）
- Visual Studio 2022 / 2026（含 MSBuild 与 .NET Framework 4.8 目标包，用于源码编译）

在 Visual Studio **Developer PowerShell** 中运行：

```powershell
msbuild CodexModelHud.csproj /p:Configuration=Release /p:Platform=x64 /t:Rebuild /v:minimal
```

编译产物位于 `bin\x64\Release\CodexModelHud.exe`。

## 命令行参数

- `--always-show`：启动后直接进入“始终置顶显示”模式。
- `--self-test`：无界面运行一次解析与窗口定位自检，并将结果写入程序同目录的 `self-test-result.txt`。

## License

[MIT License](LICENSE)
