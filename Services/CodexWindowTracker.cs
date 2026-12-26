// 职责：通过 Win32 API 检测 Codex 桌面版主窗口（含 Store 版 OpenAI.Codex 包内 ChatGPT.exe）的位置、最小化状态及是否处于前台。
// 主要组成：CodexWindowState 结构体与 CodexWindowTracker 类。

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace CodexModelHud.Services
{
    /// <summary>
    /// 表示当前检测到的 Codex 桌面版主窗口状态。
    /// </summary>
    public struct CodexWindowState
    {
        /// <summary>是否找到符合条件的 Codex 顶级窗口。</summary>
        public bool Found;

        /// <summary>窗口是否处于最小化状态。</summary>
        public bool IsMinimized;

        /// <summary>前台窗口是否为 Codex 或本监视条自身。</summary>
        public bool IsForegroundOrSelf;

        /// <summary>窗口的真实可见边界（优先取 DWM 扩展边框）。</summary>
        public Rectangle Bounds;

        /// <summary>匹配的 Codex 主窗口句柄。</summary>
        public IntPtr WindowHandle;

        /// <summary>匹配的窗口进程名。</summary>
        public string ProcessName;

        /// <summary>匹配的窗口进程可执行路径（受权限限制时可能为空）。</summary>
        public string ProcessPath;
    }

    /// <summary>
    /// 提供 Codex 桌面版主窗口定位与前景检测能力。
    /// </summary>
    public sealed class CodexWindowTracker
    {
        private const int DwmwaExtendedFrameBounds = 9;
        private const int MinWindowWidth = 300;
        private const int MinWindowHeight = 200;
        private const uint ProcessQueryLimitedInformation = 0x1000;

        /// <summary>
        /// 获取最近一次枚举窗口时捕获的非致命诊断错误（供排查使用）。
        /// </summary>
        public string LastError { get; private set; }

        /// <summary>
        /// 尝试查找面积最大的可见 Codex 主窗口及其状态（优先 OpenAI.Codex 包进程）。
        /// </summary>
        /// <param name="selfHandle">悬浮监视条自身窗口句柄。</param>
        /// <returns>检测到的窗口状态。</returns>
        public CodexWindowState TryGetCodexWindow(IntPtr selfHandle)
        {
            var state = new CodexWindowState();
            IntPtr bestHandle = IntPtr.Zero;
            Rectangle bestBounds = Rectangle.Empty;
            bool bestMinimized = false;
            bool bestPreferred = false;
            long bestArea = 0;
            string bestName = string.Empty;
            string bestPath = string.Empty;

            EnumWindows((hWnd, lParam) =>
            {
                if (hWnd == selfHandle || !IsWindowVisible(hWnd))
                {
                    return true;
                }

                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid == 0)
                {
                    return true;
                }

                string procName;
                string procPath;
                if (!TryGetProcessInfo(pid, out procName, out procPath))
                {
                    return true;
                }

                bool isOpenAiPackage = !string.IsNullOrEmpty(procPath)
                    && procPath.IndexOf("OpenAI.Codex", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isCodexName = string.Equals(procName, "Codex", StringComparison.OrdinalIgnoreCase);
                bool isChatGptFallback = string.IsNullOrEmpty(procPath)
                    && string.Equals(procName, "ChatGPT", StringComparison.OrdinalIgnoreCase)
                    && TitleLooksLikeCodex(hWnd);

                if (!isOpenAiPackage && !isCodexName && !isChatGptFallback)
                {
                    return true;
                }

                bool minimized = IsIconic(hWnd);
                Rectangle bounds = minimized ? Rectangle.Empty : GetAccurateBounds(hWnd);
                if (!minimized && (bounds.Width < MinWindowWidth || bounds.Height < MinWindowHeight))
                {
                    return true;
                }

                bool preferred = isOpenAiPackage || isCodexName;
                long area = minimized ? 1 : (long)bounds.Width * bounds.Height;

                bool isBetter = bestHandle == IntPtr.Zero
                    || (preferred && !bestPreferred)
                    || (preferred == bestPreferred && area > bestArea);

                if (isBetter)
                {
                    bestHandle = hWnd;
                    bestBounds = bounds;
                    bestMinimized = minimized;
                    bestPreferred = preferred;
                    bestArea = area;
                    bestName = procName;
                    bestPath = procPath;
                }
                return true;
            }, IntPtr.Zero);

            if (bestHandle == IntPtr.Zero)
            {
                return state;
            }

            state.Found = true;
            state.WindowHandle = bestHandle;
            state.Bounds = bestBounds;
            state.IsMinimized = bestMinimized;
            state.ProcessName = bestName;
            state.ProcessPath = bestPath;
            state.IsForegroundOrSelf = IsForegroundCodexOrSelf(selfHandle, bestHandle);
            return state;
        }

        private bool IsForegroundCodexOrSelf(IntPtr selfHandle, IntPtr matchedCodexHandle)
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero)
            {
                return false;
            }
            if (fg == selfHandle || fg == matchedCodexHandle)
            {
                return true;
            }

            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            if (pid == 0)
            {
                return false;
            }

            string procName;
            string procPath;
            if (!TryGetProcessInfo(pid, out procName, out procPath))
            {
                return false;
            }

            if (string.Equals(procName, "Codex", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (!string.IsNullOrEmpty(procPath)
                && procPath.IndexOf("OpenAI.Codex", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            return string.IsNullOrEmpty(procPath)
                && string.Equals(procName, "ChatGPT", StringComparison.OrdinalIgnoreCase)
                && TitleLooksLikeCodex(fg);
        }

        private bool TryGetProcessInfo(uint pid, out string procName, out string procPath)
        {
            procName = string.Empty;
            procPath = string.Empty;

            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    procName = p.ProcessName ?? string.Empty;
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (Win32Exception ex)
            {
                LastError = ex.Message;
                return false;
            }

            // 先用进程名快速过滤无关进程，避免频繁 OpenProcess。
            if (!string.Equals(procName, "Codex", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(procName, "ChatGPT", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            IntPtr hProc = OpenProcess(ProcessQueryLimitedInformation, false, pid);
            if (hProc != IntPtr.Zero)
            {
                try
                {
                    var sb = new StringBuilder(1024);
                    int size = sb.Capacity;
                    if (QueryFullProcessImageName(hProc, 0, sb, ref size))
                    {
                        procPath = sb.ToString();
                    }
                }
                finally
                {
                    CloseHandle(hProc);
                }
            }

            return true;
        }

        private static bool TitleLooksLikeCodex(IntPtr hWnd)
        {
            int len = GetWindowTextLength(hWnd);
            if (len <= 0)
            {
                return false;
            }
            var sb = new StringBuilder(len + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            string title = sb.ToString();
            return title.IndexOf("ChatGPT", StringComparison.OrdinalIgnoreCase) >= 0
                || title.IndexOf("Codex", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Rectangle GetAccurateBounds(IntPtr hWnd)
        {
            RECT rect;
            int hr = DwmGetWindowAttribute(hWnd, DwmwaExtendedFrameBounds, out rect, Marshal.SizeOf(typeof(RECT)));
            if (hr != 0)
            {
                if (!GetWindowRect(hWnd, out rect))
                {
                    return Rectangle.Empty;
                }
            }
            return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }
}
