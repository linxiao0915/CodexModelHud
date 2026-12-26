// 职责：Codex 模型实时监视条程序入口，支持 --self-test 非 UI 自检与 --always-show 常驻启动参数。
// 主要组成：Program 静态类。

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using CodexModelHud.Models;
using CodexModelHud.Services;
using CodexModelHud.UI;

namespace CodexModelHud
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Local\CodexModelHud_SingleInstance";

        [STAThread]
        private static int Main(string[] args)
        {
            bool selfTest = args != null && args.Any(a => string.Equals(a, "--self-test", StringComparison.OrdinalIgnoreCase));
            if (selfTest)
            {
                return RunSelfTest();
            }

            bool alwaysShow = args != null && args.Any(a => string.Equals(a, "--always-show", StringComparison.OrdinalIgnoreCase));
            bool createdNew;
            using (var mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new HudForm(alwaysShow));
                return 0;
            }
        }

        private static int RunSelfTest()
        {
            try
            {
                var monitor = new CodexRolloutMonitor();
                CodexUsageSnapshot snapshot = monitor.Refresh();
                var windowTracker = new CodexWindowTracker();
                CodexWindowState winState = windowTracker.TryGetCodexWindow(IntPtr.Zero);
                string winBounds = winState.Found
                    ? string.Format("{0},{1},{2},{3}", winState.Bounds.Left, winState.Bounds.Top, winState.Bounds.Width, winState.Bounds.Height)
                    : "-";
                string winProc = winState.Found
                    ? (string.IsNullOrEmpty(winState.ProcessPath) ? winState.ProcessName : winState.ProcessPath)
                    : "-";
                string latestStep = snapshot.RecentSteps.Count > 0
                    ? string.Format(
                        "{0} [{1}] step={2}/{3} turn={4}/{5} ctx={6} ({7}%)",
                        snapshot.RecentSteps[0].Model,
                        snapshot.RecentSteps[0].Effort,
                        snapshot.RecentSteps[0].StepReasoningTokens,
                        snapshot.RecentSteps[0].StepOutputTokens,
                        snapshot.RecentSteps[0].TurnReasoningTokens,
                        snapshot.RecentSteps[0].TurnOutputTokens,
                        snapshot.RecentSteps[0].ContextInputTokens,
                        snapshot.RecentSteps[0].CacheHitPercent)
                    : "(none)";

                var lines = new[]
                {
                    "SessionsRoot: " + monitor.SessionsRoot,
                    "SessionFile: " + snapshot.SessionFileName,
                    "Model: " + snapshot.Model,
                    "ConfiguredModel: " + snapshot.ConfiguredModel,
                    "Effort: " + snapshot.Effort,
                    "ServiceTier: " + snapshot.ServiceTier,
                    "TurnReasoningTokens: " + snapshot.TurnReasoningTokens,
                    "TurnOutputTokens: " + snapshot.TurnOutputTokens,
                    "ReasoningRatioPercent: " + snapshot.ReasoningRatioPercent + "%",
                    "ContextInputTokens: " + snapshot.ContextInputTokens,
                    "CachedInputTokens: " + snapshot.CachedInputTokens,
                    "CacheHitPercent: " + snapshot.CacheHitPercent + "%",
                    "StatusBadge: " + snapshot.GetStatusBadgeText(),
                    "StatusLevel: " + snapshot.StatusLevel,
                    "StatusSummary: " + snapshot.StatusSummary,
                    "BannerText: " + snapshot.BuildBannerText(),
                    "RecentStepsCount: " + snapshot.RecentSteps.Count,
                    "LatestStep: " + latestStep,
                    "CodexWindowFound: " + winState.Found,
                    "CodexWindowMinimized: " + winState.IsMinimized,
                    "CodexWindowBounds: " + winBounds,
                    "CodexWindowProcess: " + winProc
                };

                string output = string.Join(Environment.NewLine, lines);
                try
                {
                    Console.WriteLine(output);
                }
                catch (IOException)
                {
                }

                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test-result.txt");
                File.WriteAllText(logPath, output, System.Text.Encoding.UTF8);

                return string.IsNullOrWhiteSpace(snapshot.Model) ? 1 : 0;
            }
            catch (Exception ex)
            {
                try
                {
                    string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test-result.txt");
                    File.WriteAllText(logPath, "ERROR: " + ex, System.Text.Encoding.UTF8);
                }
                catch (IOException)
                {
                }
                return 1;
            }
        }
    }
}
