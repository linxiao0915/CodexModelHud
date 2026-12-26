// 职责：实现无焦点悬浮监视条的交互、清晰分段顶部栏、可展开深色详情卡片、动态贴靠 Codex 窗口与托盘菜单控制。
// 主要组成：HudForm 部分类。

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using CodexModelHud.Models;
using CodexModelHud.Services;
using Microsoft.Win32;

namespace CodexModelHud.UI
{
    /// <summary>
    /// Codex 模型与思考量实时悬浮监视条窗体。
    /// </summary>
    public partial class HudForm : Form
    {
        private const int WsExNoActivate = 0x08000000;
        private const int WsExToolWindow = 0x00000080;
        private const int DefaultOffsetFromRight = 155;
        private const int DefaultOffsetFromTop = 2;
        private const string AutoStartRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartValueName = "CodexModelHud";

        private static readonly Color ColorIdle = Color.FromArgb(120, 130, 145);
        private static readonly Color ColorNormal = Color.FromArgb(52, 211, 153);
        private static readonly Color ColorWarning = Color.FromArgb(251, 146, 60);
        private static readonly Color ColorAlert = Color.FromArgb(248, 113, 113);
        private static readonly Color ColorBorder = Color.FromArgb(62, 68, 82);
        private static readonly Color ColorDivider = Color.FromArgb(46, 52, 64);

        private readonly CodexRolloutMonitor _monitor;
        private readonly CodexWindowTracker _windowTracker;
        private readonly CancellationTokenSource _cts;

        private bool _alwaysShow;
        private bool _isPinnedExpanded;
        private bool _isHoverExpanded;
        private bool _suppressHoverUntilLeave;
        private DateTime? _hoverEnterSinceUtc;
        private DateTime? _hoverLeaveSinceUtc;
        private bool _isRefreshing;
        private bool _isDragging;
        private bool _dragMoved;
        private Point _dragStartScreen;
        private Point _dragStartLocation;
        private int _offsetFromRight = DefaultOffsetFromRight;
        private int _offsetFromTop = DefaultOffsetFromTop;
        private Point _freeLocation;
        private Icon _currentTrayIcon;
        private HudStatusLevel _lastIconLevel = (HudStatusLevel)(-1);
        private CodexWindowState _lastCodexState;
        private DateTime _followGraceUntilUtc = DateTime.MinValue;

        private bool IsDetailsVisible => _isPinnedExpanded || _isHoverExpanded;

        /// <summary>
        /// 获取窗体是否不抢占激活焦点。
        /// </summary>
        protected override bool ShowWithoutActivation => true;

        /// <summary>
        /// 获取包含无激活与工具窗样式的创建参数。
        /// </summary>
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WsExNoActivate | WsExToolWindow;
                return cp;
            }
        }

        /// <summary>
        /// 设计器兼容的无参构造函数。
        /// </summary>
        public HudForm() : this(false)
        {
        }

        /// <summary>
        /// 初始化悬浮监视条窗体。
        /// </summary>
        /// <param name="alwaysShow">启动时是否直接进入“始终置顶显示”模式。</param>
        public HudForm(bool alwaysShow)
        {
            InitializeComponent();
            _alwaysShow = alwaysShow;
            _monitor = new CodexRolloutMonitor();
            _windowTracker = new CodexWindowTracker();
            _cts = new CancellationTokenSource();

            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            _freeLocation = new Point(Math.Max(workArea.Left, workArea.Right - Width - 24), workArea.Top + 16);
        }

        private void HudForm_Load(object sender, EventArgs e)
        {
            SyncModeMenuChecks();
            SyncAutoStartMenuCheck();
            SyncToggleState();
            UpdateTrayIcon(HudStatusLevel.Idle);
            ApplySnapshot(CodexUsageSnapshot.CreateIdle("正在读取日志..."));

            if (_alwaysShow)
            {
                SetWindowLocationClamped(_freeLocation);
                Show();
            }
            else
            {
                _followGraceUntilUtc = DateTime.UtcNow.AddSeconds(3);
                UpdateWindowAttachment();
            }

            tmrRefresh.Start();
            tmrHover.Start();
            TriggerRefreshAsync();
        }

        private void HudForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            tmrHover.Stop();
            tmrRefresh.Stop();
            _cts.Cancel();
            _cts.Dispose();
            notifyIcon.Visible = false;
            if (_currentTrayIcon != null)
            {
                _currentTrayIcon.Dispose();
                _currentTrayIcon = null;
            }
        }

        private void TmrRefresh_Tick(object sender, EventArgs e)
        {
            UpdateWindowAttachment();
            TriggerRefreshAsync();
        }

        private void TmrHover_Tick(object sender, EventArgs e)
        {
            if (!Visible || _isDragging)
            {
                _hoverEnterSinceUtc = null;
                _hoverLeaveSinceUtc = null;
                return;
            }

            DateTime now = DateTime.UtcNow;
            bool cursorInside = Bounds.Contains(Cursor.Position);

            if (cursorInside)
            {
                _hoverLeaveSinceUtc = null;
                if (_suppressHoverUntilLeave || IsDetailsVisible)
                {
                    _hoverEnterSinceUtc = null;
                    return;
                }

                if (!_hoverEnterSinceUtc.HasValue)
                {
                    _hoverEnterSinceUtc = now;
                    return;
                }

                if ((now - _hoverEnterSinceUtc.Value).TotalMilliseconds >= 200)
                {
                    _hoverEnterSinceUtc = null;
                    _isHoverExpanded = true;
                    SyncToggleState();
                    RecalculateWindowSize();
                }
                return;
            }

            _hoverEnterSinceUtc = null;
            _suppressHoverUntilLeave = false;

            if (ctxMenu.Visible)
            {
                _hoverLeaveSinceUtc = null;
                return;
            }

            if (_isHoverExpanded && !_isPinnedExpanded)
            {
                if (!_hoverLeaveSinceUtc.HasValue)
                {
                    _hoverLeaveSinceUtc = now;
                    return;
                }

                if ((now - _hoverLeaveSinceUtc.Value).TotalMilliseconds >= 300)
                {
                    _hoverLeaveSinceUtc = null;
                    _isHoverExpanded = false;
                    SyncToggleState();
                    RecalculateWindowSize();
                }
            }
            else
            {
                _hoverLeaveSinceUtc = null;
            }
        }

        private async void TriggerRefreshAsync()
        {
            if (_isRefreshing || IsDisposed || _cts.IsCancellationRequested)
            {
                return;
            }

            _isRefreshing = true;
            try
            {
                CodexUsageSnapshot snapshot = await Task.Run(() => _monitor.Refresh(), _cts.Token);
                if (!IsDisposed && !_cts.IsCancellationRequested)
                {
                    ApplySnapshot(snapshot);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    lblBadge.Text = "异常";
                    lblBadge.BackColor = ColorAlert;
                    lblModel.Text = "Codex";
                    lblMetrics.Text = "读取异常";
                    lblDetails.Text = "读取日志异常：" + ex.Message;
                    RecalculateWindowSize();
                }
            }
            finally
            {
                _isRefreshing = false;
            }
        }

        private void ApplySnapshot(CodexUsageSnapshot snapshot)
        {
            Color accent = GetAccentColor(snapshot.StatusLevel);
            pnlStatusBar.BackColor = accent;

            lblBadge.Text = snapshot.GetStatusBadgeText();
            lblBadge.BackColor = accent;
            lblBadge.ForeColor = Color.FromArgb(18, 22, 28);

            lblModel.Text = snapshot.GetModelDisplayText();
            lblModel.ForeColor = snapshot.StatusLevel == HudStatusLevel.Alert
                ? Color.FromArgb(255, 165, 165)
                : snapshot.StatusLevel == HudStatusLevel.Warning
                    ? Color.FromArgb(255, 206, 150)
                    : Color.FromArgb(245, 248, 252);

            lblMetrics.Text = snapshot.GetMetricsSummaryText();
            lblDetails.Text = snapshot.BuildDetailsText();

            RecalculateWindowSize();

            string trayText = string.Format(
                "Codex [{0}]: {1} ({2})",
                snapshot.GetStatusBadgeText(),
                string.IsNullOrEmpty(snapshot.Model) ? "等待" : snapshot.Model,
                string.IsNullOrEmpty(snapshot.Effort) ? "-" : snapshot.Effort);
            if (trayText.Length > 63)
            {
                trayText = trayText.Substring(0, 63);
            }
            notifyIcon.Text = trayText;

            if (_lastIconLevel != snapshot.StatusLevel)
            {
                UpdateTrayIcon(snapshot.StatusLevel);
            }
        }

        private void RecalculateWindowSize()
        {
            int headerRowHeight = Math.Max(
                Math.Max(lblBadge.PreferredHeight, lblModel.PreferredHeight),
                Math.Max(lblMetrics.PreferredHeight, lblToggle.PreferredHeight));
            int topBarHeight = Math.Max(30, headerRowHeight + 12);

            int headerWidth = pnlStatusBar.Width + flpHeader.Padding.Horizontal
                + lblBadge.Width + lblBadge.Margin.Horizontal
                + lblModel.Width + lblModel.Margin.Horizontal
                + lblMetrics.Width + lblMetrics.Margin.Horizontal
                + lblToggle.Width + lblToggle.Margin.Horizontal + 6;

            int targetWidth = Math.Max(260, headerWidth);
            int targetHeight = topBarHeight;

            if (IsDetailsVisible)
            {
                int detailsWidth = lblDetails.PreferredWidth + pnlDetails.Padding.Horizontal + 8;
                targetWidth = Math.Max(targetWidth, detailsWidth);
                targetHeight = topBarHeight + lblDetails.PreferredHeight + pnlDetails.Padding.Vertical + 4;
            }

            if (pnlTopBar.Height != topBarHeight)
            {
                pnlTopBar.Height = topBarHeight;
            }

            if (Width != targetWidth || Height != targetHeight)
            {
                Size = new Size(targetWidth, targetHeight);
                pnlTopBar.Invalidate();
                pnlDetails.Invalidate();
                UpdateWindowAttachment();
            }
        }

        private void TogglePinnedExpanded()
        {
            if (_isPinnedExpanded)
            {
                _isPinnedExpanded = false;
                _isHoverExpanded = false;
                _suppressHoverUntilLeave = true;
            }
            else
            {
                _isPinnedExpanded = true;
                _isHoverExpanded = false;
                _suppressHoverUntilLeave = false;
            }
            _hoverEnterSinceUtc = null;
            _hoverLeaveSinceUtc = null;
            SyncToggleState();
            RecalculateWindowSize();
        }

        private void SyncToggleState()
        {
            bool visible = IsDetailsVisible;
            pnlDetails.Visible = visible;
            lblToggle.Text = visible ? "▴" : "▾";
            miToggleDetails.Text = _isPinnedExpanded ? "取消固定详情卡片" : "固定展开详情卡片";
            pnlTopBar.Invalidate();
            pnlDetails.Invalidate();
        }

        private void PnlTopBar_Paint(object sender, PaintEventArgs e)
        {
            bool visible = IsDetailsVisible;
            using (var borderPen = new Pen(ColorBorder, 1f))
            {
                e.Graphics.DrawLine(borderPen, 0, 0, pnlTopBar.Width - 1, 0);
                e.Graphics.DrawLine(borderPen, 0, 0, 0, pnlTopBar.Height - 1);
                e.Graphics.DrawLine(borderPen, pnlTopBar.Width - 1, 0, pnlTopBar.Width - 1, pnlTopBar.Height - 1);
                if (!visible)
                {
                    e.Graphics.DrawLine(borderPen, 0, pnlTopBar.Height - 1, pnlTopBar.Width - 1, pnlTopBar.Height - 1);
                }
            }

            if (visible)
            {
                using (var divPen = new Pen(ColorDivider, 1f))
                {
                    e.Graphics.DrawLine(divPen, 1, pnlTopBar.Height - 1, pnlTopBar.Width - 2, pnlTopBar.Height - 1);
                }
            }
        }

        private void PnlDetails_Paint(object sender, PaintEventArgs e)
        {
            using (var borderPen = new Pen(ColorBorder, 1f))
            {
                e.Graphics.DrawLine(borderPen, 0, 0, 0, pnlDetails.Height - 1);
                e.Graphics.DrawLine(borderPen, pnlDetails.Width - 1, 0, pnlDetails.Width - 1, pnlDetails.Height - 1);
                e.Graphics.DrawLine(borderPen, 0, pnlDetails.Height - 1, pnlDetails.Width - 1, pnlDetails.Height - 1);
            }
        }

        private void UpdateWindowAttachment()
        {
            if (_isDragging)
            {
                return;
            }

            if (_alwaysShow)
            {
                SetWindowLocationClamped(_freeLocation);
                if (!Visible)
                {
                    Show();
                }
                return;
            }

            _lastCodexState = _windowTracker.TryGetCodexWindow(Handle);
            bool inGracePeriod = DateTime.UtcNow <= _followGraceUntilUtc;
            bool allowShowByFocus = _lastCodexState.IsForegroundOrSelf || inGracePeriod || ctxMenu.Visible;
            if (!_lastCodexState.Found || _lastCodexState.IsMinimized || !allowShowByFocus)
            {
                if (Visible)
                {
                    Hide();
                }
                return;
            }

            int x = _lastCodexState.Bounds.Right - Width - _offsetFromRight;
            int y = _lastCodexState.Bounds.Top + _offsetFromTop;
            SetWindowLocationClamped(new Point(x, y));
            if (!Visible)
            {
                Show();
            }
        }

        private void SetWindowLocationClamped(Point desired)
        {
            Screen targetScreen = Screen.FromPoint(desired);
            Rectangle work = targetScreen.WorkingArea;
            int clampedX = Math.Max(work.Left, Math.Min(desired.X, work.Right - Width));
            int clampedY = Math.Max(work.Top, Math.Min(desired.Y, work.Bottom - Height));
            if (Left != clampedX || Top != clampedY)
            {
                Location = new Point(clampedX, clampedY);
            }
        }

        private void LblToggle_Click(object sender, EventArgs e)
        {
            TogglePinnedExpanded();
        }

        private void MiToggleDetails_Click(object sender, EventArgs e)
        {
            TogglePinnedExpanded();
        }

        private void Hud_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            // 单击已在 MouseUp 中切换固定展开，此处留空避免双击二次翻转。
        }

        private void Hud_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            _isDragging = true;
            _dragMoved = false;
            _dragStartScreen = Cursor.Position;
            _dragStartLocation = Location;
        }

        private void Hud_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging)
            {
                return;
            }
            Point current = Cursor.Position;
            int dx = current.X - _dragStartScreen.X;
            int dy = current.Y - _dragStartScreen.Y;
            if (!_dragMoved && Math.Abs(dx) <= 4 && Math.Abs(dy) <= 4)
            {
                return;
            }
            _dragMoved = true;
            Point next = new Point(_dragStartLocation.X + dx, _dragStartLocation.Y + dy);
            SetWindowLocationClamped(next);
        }

        private void Hud_MouseUp(object sender, MouseEventArgs e)
        {
            if (!_isDragging || e.Button != MouseButtons.Left)
            {
                return;
            }
            _isDragging = false;
            if (!_dragMoved)
            {
                TogglePinnedExpanded();
                return;
            }
            if (_alwaysShow)
            {
                _freeLocation = Location;
            }
            else if (_lastCodexState.Found)
            {
                _offsetFromRight = _lastCodexState.Bounds.Right - Right;
                _offsetFromTop = Top - _lastCodexState.Bounds.Top;
            }
        }

        private void MiFollowCodex_Click(object sender, EventArgs e)
        {
            _alwaysShow = false;
            _followGraceUntilUtc = DateTime.UtcNow.AddSeconds(3);
            SyncModeMenuChecks();
            UpdateWindowAttachment();
        }

        private void MiAlwaysShow_Click(object sender, EventArgs e)
        {
            _alwaysShow = true;
            SyncModeMenuChecks();
            SetWindowLocationClamped(_freeLocation);
            Show();
        }

        private void MiResetPosition_Click(object sender, EventArgs e)
        {
            _offsetFromRight = DefaultOffsetFromRight;
            _offsetFromTop = DefaultOffsetFromTop;
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            _freeLocation = new Point(Math.Max(work.Left, work.Right - Width - 24), work.Top + 16);
            UpdateWindowAttachment();
        }

        private void MiOpenSessions_Click(object sender, EventArgs e)
        {
            string dir = _monitor.SessionsRoot;
            if (!Directory.Exists(dir))
            {
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = dir,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "打开目录失败：" + ex.Message, "Codex 模型监视条", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void MiAutoStart_Click(object sender, EventArgs e)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegKey, true))
                {
                    if (key == null)
                    {
                        return;
                    }
                    if (miAutoStart.Checked)
                    {
                        key.DeleteValue(AutoStartValueName, false);
                    }
                    else
                    {
                        key.SetValue(AutoStartValueName, "\"" + Application.ExecutablePath + "\"");
                    }
                }
                SyncAutoStartMenuCheck();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "更新开机自启失败：" + ex.Message, "Codex 模型监视条", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void MiExit_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void NotifyIcon_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            _alwaysShow = !_alwaysShow;
            SyncModeMenuChecks();
            UpdateWindowAttachment();
        }

        private void SyncModeMenuChecks()
        {
            miFollowCodex.Checked = !_alwaysShow;
            miAlwaysShow.Checked = _alwaysShow;
        }

        private void SyncAutoStartMenuCheck()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegKey, false))
                {
                    object value = key != null ? key.GetValue(AutoStartValueName) : null;
                    miAutoStart.Checked = value != null && !string.IsNullOrWhiteSpace(value.ToString());
                }
            }
            catch (Exception)
            {
                miAutoStart.Checked = false;
            }
        }

        private void UpdateTrayIcon(HudStatusLevel level)
        {
            Color color = GetAccentColor(level);
            Icon newIcon = CreateDotIcon(color);
            Icon oldIcon = _currentTrayIcon;
            _currentTrayIcon = newIcon;
            notifyIcon.Icon = newIcon;
            _lastIconLevel = level;
            if (oldIcon != null)
            {
                oldIcon.Dispose();
            }
        }

        private static Color GetAccentColor(HudStatusLevel level)
        {
            switch (level)
            {
                case HudStatusLevel.Normal:
                    return ColorNormal;
                case HudStatusLevel.Warning:
                    return ColorWarning;
                case HudStatusLevel.Alert:
                    return ColorAlert;
                default:
                    return ColorIdle;
            }
        }

        private static Icon CreateDotIcon(Color color)
        {
            using (var bmp = new Bitmap(16, 16))
            using (var g = Graphics.FromImage(bmp))
            using (var brush = new SolidBrush(color))
            using (var pen = new Pen(Color.FromArgb(24, 27, 34), 1.5f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.FillEllipse(brush, 2, 2, 12, 12);
                g.DrawEllipse(pen, 2, 2, 12, 12);

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }
}
