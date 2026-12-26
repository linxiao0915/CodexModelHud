namespace CodexModelHud.UI
{
    partial class HudForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlTopBar;
        private System.Windows.Forms.Panel pnlStatusBar;
        private System.Windows.Forms.FlowLayoutPanel flpHeader;
        private System.Windows.Forms.Label lblBadge;
        private System.Windows.Forms.Label lblModel;
        private System.Windows.Forms.Label lblMetrics;
        private System.Windows.Forms.Label lblToggle;
        private System.Windows.Forms.Panel pnlDetails;
        private System.Windows.Forms.Label lblDetails;
        private System.Windows.Forms.Timer tmrRefresh;
        private System.Windows.Forms.Timer tmrHover;
        private System.Windows.Forms.NotifyIcon notifyIcon;
        private System.Windows.Forms.ContextMenuStrip ctxMenu;
        private System.Windows.Forms.ToolStripMenuItem miToggleDetails;
        private System.Windows.Forms.ToolStripSeparator miSep0;
        private System.Windows.Forms.ToolStripMenuItem miFollowCodex;
        private System.Windows.Forms.ToolStripMenuItem miAlwaysShow;
        private System.Windows.Forms.ToolStripSeparator miSep1;
        private System.Windows.Forms.ToolStripMenuItem miResetPosition;
        private System.Windows.Forms.ToolStripMenuItem miOpenSessions;
        private System.Windows.Forms.ToolStripMenuItem miAutoStart;
        private System.Windows.Forms.ToolStripSeparator miSep2;
        private System.Windows.Forms.ToolStripMenuItem miExit;
        private System.Windows.Forms.ToolTip toolTip;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlTopBar = new System.Windows.Forms.Panel();
            this.flpHeader = new System.Windows.Forms.FlowLayoutPanel();
            this.lblBadge = new System.Windows.Forms.Label();
            this.lblModel = new System.Windows.Forms.Label();
            this.lblMetrics = new System.Windows.Forms.Label();
            this.lblToggle = new System.Windows.Forms.Label();
            this.pnlStatusBar = new System.Windows.Forms.Panel();
            this.pnlDetails = new System.Windows.Forms.Panel();
            this.lblDetails = new System.Windows.Forms.Label();
            this.tmrRefresh = new System.Windows.Forms.Timer(this.components);
            this.tmrHover = new System.Windows.Forms.Timer(this.components);
            this.notifyIcon = new System.Windows.Forms.NotifyIcon(this.components);
            this.ctxMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.miToggleDetails = new System.Windows.Forms.ToolStripMenuItem();
            this.miSep0 = new System.Windows.Forms.ToolStripSeparator();
            this.miFollowCodex = new System.Windows.Forms.ToolStripMenuItem();
            this.miAlwaysShow = new System.Windows.Forms.ToolStripMenuItem();
            this.miSep1 = new System.Windows.Forms.ToolStripSeparator();
            this.miResetPosition = new System.Windows.Forms.ToolStripMenuItem();
            this.miOpenSessions = new System.Windows.Forms.ToolStripMenuItem();
            this.miAutoStart = new System.Windows.Forms.ToolStripMenuItem();
            this.miSep2 = new System.Windows.Forms.ToolStripSeparator();
            this.miExit = new System.Windows.Forms.ToolStripMenuItem();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.pnlTopBar.SuspendLayout();
            this.flpHeader.SuspendLayout();
            this.pnlDetails.SuspendLayout();
            this.ctxMenu.SuspendLayout();
            this.SuspendLayout();
            this.pnlTopBar.BackColor = System.Drawing.Color.FromArgb(24, 27, 34);
            this.pnlTopBar.Controls.Add(this.flpHeader);
            this.pnlTopBar.Controls.Add(this.pnlStatusBar);
            this.pnlTopBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTopBar.Location = new System.Drawing.Point(0, 0);
            this.pnlTopBar.Name = "pnlTopBar";
            this.pnlTopBar.Size = new System.Drawing.Size(560, 30);
            this.pnlTopBar.TabIndex = 0;
            this.pnlTopBar.Paint += new System.Windows.Forms.PaintEventHandler(this.PnlTopBar_Paint);
            this.pnlTopBar.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDoubleClick);
            this.pnlTopBar.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDown);
            this.pnlTopBar.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseMove);
            this.pnlTopBar.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseUp);
            this.flpHeader.AutoSize = true;
            this.flpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.flpHeader.BackColor = System.Drawing.Color.Transparent;
            this.flpHeader.Controls.Add(this.lblBadge);
            this.flpHeader.Controls.Add(this.lblModel);
            this.flpHeader.Controls.Add(this.lblMetrics);
            this.flpHeader.Controls.Add(this.lblToggle);
            this.flpHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpHeader.Location = new System.Drawing.Point(4, 0);
            this.flpHeader.Name = "flpHeader";
            this.flpHeader.Padding = new System.Windows.Forms.Padding(8, 5, 6, 4);
            this.flpHeader.Size = new System.Drawing.Size(556, 30);
            this.flpHeader.TabIndex = 1;
            this.flpHeader.WrapContents = false;
            this.flpHeader.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDoubleClick);
            this.flpHeader.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDown);
            this.flpHeader.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseMove);
            this.flpHeader.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseUp);
            this.lblBadge.AutoSize = true;
            this.lblBadge.BackColor = System.Drawing.Color.FromArgb(120, 130, 145);
            this.lblBadge.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 134);
            this.lblBadge.ForeColor = System.Drawing.Color.FromArgb(18, 22, 28);
            this.lblBadge.Location = new System.Drawing.Point(8, 6);
            this.lblBadge.Margin = new System.Windows.Forms.Padding(0, 1, 8, 0);
            this.lblBadge.Name = "lblBadge";
            this.lblBadge.Padding = new System.Windows.Forms.Padding(4, 1, 4, 1);
            this.lblBadge.Size = new System.Drawing.Size(39, 18);
            this.lblBadge.TabIndex = 0;
            this.lblBadge.Text = "等待";
            this.lblBadge.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDoubleClick);
            this.lblBadge.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDown);
            this.lblBadge.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseMove);
            this.lblBadge.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseUp);
            this.lblModel.AutoSize = true;
            this.lblModel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 134);
            this.lblModel.ForeColor = System.Drawing.Color.FromArgb(245, 248, 252);
            this.lblModel.Location = new System.Drawing.Point(55, 6);
            this.lblModel.Margin = new System.Windows.Forms.Padding(0, 1, 10, 0);
            this.lblModel.Name = "lblModel";
            this.lblModel.Size = new System.Drawing.Size(47, 17);
            this.lblModel.TabIndex = 1;
            this.lblModel.Text = "Codex";
            this.lblModel.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDoubleClick);
            this.lblModel.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDown);
            this.lblModel.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseMove);
            this.lblModel.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseUp);
            this.lblMetrics.AutoSize = true;
            this.lblMetrics.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 134);
            this.lblMetrics.ForeColor = System.Drawing.Color.FromArgb(204, 212, 224);
            this.lblMetrics.Location = new System.Drawing.Point(112, 6);
            this.lblMetrics.Margin = new System.Windows.Forms.Padding(0, 1, 8, 0);
            this.lblMetrics.Name = "lblMetrics";
            this.lblMetrics.Size = new System.Drawing.Size(96, 17);
            this.lblMetrics.TabIndex = 2;
            this.lblMetrics.Text = "正在读取日志...";
            this.lblMetrics.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDoubleClick);
            this.lblMetrics.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDown);
            this.lblMetrics.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseMove);
            this.lblMetrics.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseUp);
            this.lblToggle.AutoSize = true;
            this.lblToggle.Cursor = System.Windows.Forms.Cursors.Hand;
            this.lblToggle.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 134);
            this.lblToggle.ForeColor = System.Drawing.Color.FromArgb(165, 176, 194);
            this.lblToggle.Location = new System.Drawing.Point(216, 6);
            this.lblToggle.Margin = new System.Windows.Forms.Padding(2, 1, 2, 0);
            this.lblToggle.Name = "lblToggle";
            this.lblToggle.Padding = new System.Windows.Forms.Padding(3, 0, 3, 0);
            this.lblToggle.Size = new System.Drawing.Size(22, 17);
            this.lblToggle.TabIndex = 3;
            this.lblToggle.Text = "▾";
            this.lblToggle.Click += new System.EventHandler(this.LblToggle_Click);
            this.pnlStatusBar.BackColor = System.Drawing.Color.FromArgb(120, 130, 145);
            this.pnlStatusBar.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlStatusBar.Location = new System.Drawing.Point(0, 0);
            this.pnlStatusBar.Name = "pnlStatusBar";
            this.pnlStatusBar.Size = new System.Drawing.Size(4, 30);
            this.pnlStatusBar.TabIndex = 0;
            this.pnlDetails.BackColor = System.Drawing.Color.FromArgb(20, 23, 29);
            this.pnlDetails.Controls.Add(this.lblDetails);
            this.pnlDetails.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlDetails.Location = new System.Drawing.Point(0, 30);
            this.pnlDetails.Name = "pnlDetails";
            this.pnlDetails.Padding = new System.Windows.Forms.Padding(12, 8, 12, 10);
            this.pnlDetails.Size = new System.Drawing.Size(560, 120);
            this.pnlDetails.TabIndex = 1;
            this.pnlDetails.Visible = false;
            this.pnlDetails.Paint += new System.Windows.Forms.PaintEventHandler(this.PnlDetails_Paint);
            this.pnlDetails.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDown);
            this.pnlDetails.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseMove);
            this.pnlDetails.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseUp);
            this.lblDetails.AutoSize = true;
            this.lblDetails.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 134);
            this.lblDetails.ForeColor = System.Drawing.Color.FromArgb(216, 224, 235);
            this.lblDetails.Location = new System.Drawing.Point(12, 8);
            this.lblDetails.Name = "lblDetails";
            this.lblDetails.Size = new System.Drawing.Size(89, 17);
            this.lblDetails.TabIndex = 0;
            this.lblDetails.Text = "等待会话数据";
            this.lblDetails.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDown);
            this.lblDetails.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseMove);
            this.lblDetails.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseUp);
            this.tmrRefresh.Interval = 1200;
            this.tmrRefresh.Tick += new System.EventHandler(this.TmrRefresh_Tick);
            this.tmrHover.Interval = 120;
            this.tmrHover.Tick += new System.EventHandler(this.TmrHover_Tick);
            this.ctxMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.miToggleDetails,
                this.miSep0,
                this.miFollowCodex,
                this.miAlwaysShow,
                this.miSep1,
                this.miResetPosition,
                this.miOpenSessions,
                this.miAutoStart,
                this.miSep2,
                this.miExit
            });
            this.ctxMenu.Name = "ctxMenu";
            this.ctxMenu.Size = new System.Drawing.Size(180, 176);
            this.miToggleDetails.Name = "miToggleDetails";
            this.miToggleDetails.Size = new System.Drawing.Size(179, 22);
            this.miToggleDetails.Text = "展开详情卡片";
            this.miToggleDetails.Click += new System.EventHandler(this.MiToggleDetails_Click);
            this.miSep0.Name = "miSep0";
            this.miSep0.Size = new System.Drawing.Size(176, 6);
            this.miFollowCodex.Checked = true;
            this.miFollowCodex.CheckState = System.Windows.Forms.CheckState.Checked;
            this.miFollowCodex.Name = "miFollowCodex";
            this.miFollowCodex.Size = new System.Drawing.Size(179, 22);
            this.miFollowCodex.Text = "跟随 Codex 窗口";
            this.miFollowCodex.Click += new System.EventHandler(this.MiFollowCodex_Click);
            this.miAlwaysShow.Name = "miAlwaysShow";
            this.miAlwaysShow.Size = new System.Drawing.Size(179, 22);
            this.miAlwaysShow.Text = "始终置顶显示";
            this.miAlwaysShow.Click += new System.EventHandler(this.MiAlwaysShow_Click);
            this.miSep1.Name = "miSep1";
            this.miSep1.Size = new System.Drawing.Size(176, 6);
            this.miResetPosition.Name = "miResetPosition";
            this.miResetPosition.Size = new System.Drawing.Size(179, 22);
            this.miResetPosition.Text = "重置位置";
            this.miResetPosition.Click += new System.EventHandler(this.MiResetPosition_Click);
            this.miOpenSessions.Name = "miOpenSessions";
            this.miOpenSessions.Size = new System.Drawing.Size(179, 22);
            this.miOpenSessions.Text = "打开会话日志目录";
            this.miOpenSessions.Click += new System.EventHandler(this.MiOpenSessions_Click);
            this.miAutoStart.Name = "miAutoStart";
            this.miAutoStart.Size = new System.Drawing.Size(179, 22);
            this.miAutoStart.Text = "开机自启";
            this.miAutoStart.Click += new System.EventHandler(this.MiAutoStart_Click);
            this.miSep2.Name = "miSep2";
            this.miSep2.Size = new System.Drawing.Size(176, 6);
            this.miExit.Name = "miExit";
            this.miExit.Size = new System.Drawing.Size(179, 22);
            this.miExit.Text = "退出";
            this.miExit.Click += new System.EventHandler(this.MiExit_Click);
            this.notifyIcon.ContextMenuStrip = this.ctxMenu;
            this.notifyIcon.Text = "Codex 模型实时监视条";
            this.notifyIcon.Visible = true;
            this.notifyIcon.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.NotifyIcon_MouseDoubleClick);
            this.toolTip.AutoPopDelay = 8000;
            this.toolTip.InitialDelay = 400;
            this.toolTip.ReshowDelay = 200;
            this.toolTip.ShowAlways = true;
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(24, 27, 34);
            this.ClientSize = new System.Drawing.Size(560, 30);
            this.ContextMenuStrip = this.ctxMenu;
            this.Controls.Add(this.pnlDetails);
            this.Controls.Add(this.pnlTopBar);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "HudForm";
            this.Opacity = 0.96D;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            this.Text = "Codex 模型监视条";
            this.TopMost = true;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.HudForm_FormClosing);
            this.Load += new System.EventHandler(this.HudForm_Load);
            this.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDoubleClick);
            this.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseDown);
            this.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseMove);
            this.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Hud_MouseUp);
            this.pnlTopBar.ResumeLayout(false);
            this.pnlTopBar.PerformLayout();
            this.flpHeader.ResumeLayout(false);
            this.flpHeader.PerformLayout();
            this.pnlDetails.ResumeLayout(false);
            this.pnlDetails.PerformLayout();
            this.ctxMenu.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
