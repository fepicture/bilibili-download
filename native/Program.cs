using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace BilibiliDownload
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.SystemDefault;
            Application.Run(new DownloadWindow());
        }
    }

    internal sealed class DownloadWindow : Form
    {
        private static readonly Color Ink = Color.FromArgb(24, 37, 54);
        private static readonly Color Muted = Color.FromArgb(74, 95, 115);
        private static readonly Color Accent = Color.FromArgb(12, 102, 123);
        private readonly TextBox link = new TextBox();
        private readonly TextBox folder = new TextBox { ReadOnly = true };
        private readonly ComboBox format = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ProgressBar progress = new ProgressBar();
        private readonly Label status = new Label();
        private readonly TextBox details = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        private readonly Button browse = new Button { Text = "选择目录…" };
        private readonly Button openFolder = new Button { Text = "打开目录" };
        private readonly Button start = new Button { Text = "开始下载" };
        private bool busy;

        internal DownloadWindow()
        {
            Text = "Bilibili Download Lite";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(660, 490);
            MinimumSize = new Size(620, 505);
            Font = new Font("Microsoft YaHei UI", 10f);
            ForeColor = Ink;
            BackColor = Color.FromArgb(244, 248, 251);

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 15, 24, 18), ColumnCount = 1, RowCount = 12 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (int height in new[] { 44, 26, 26, 34, 26, 38, 26, 42, 28, 32 })
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            Controls.Add(grid);

            var heading = Caption("B 站视频下载", Ink);
            heading.Font = new Font(Font.FontFamily, 23f, FontStyle.Bold);
            grid.Controls.Add(heading, 0, 0);
            grid.Controls.Add(Caption("一次保存一个视频或音频", Muted), 0, 1);
            grid.Controls.Add(Caption("视频链接或 BV／av 号", Ink), 0, 2);

            link.Dock = DockStyle.Fill;
            link.AccessibleName = "视频链接或 BV／av 号";
            grid.Controls.Add(link, 0, 3);
            grid.Controls.Add(Caption("保存目录", Ink), 0, 4);

            folder.Dock = DockStyle.Fill;
            folder.AccessibleName = "保存目录";
            folder.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            browse.Click += ChooseFolder;
            grid.Controls.Add(Pair(folder, browse, 114), 0, 5);
            grid.Controls.Add(Caption("保存为", Ink), 0, 6);

            format.Dock = DockStyle.Fill;
            format.AccessibleName = "保存格式";
            format.Items.AddRange(new object[] { "视频 MP4", "仅音频 M4A" });
            format.SelectedIndex = 0;
            start.FlatStyle = FlatStyle.Flat;
            start.FlatAppearance.BorderSize = 0;
            start.BackColor = Accent;
            start.ForeColor = Color.White;
            start.Click += StartDownload;
            grid.Controls.Add(Pair(format, start, 114), 0, 7);

            status.Dock = DockStyle.Fill;
            status.ForeColor = Muted;
            status.TextAlign = ContentAlignment.MiddleLeft;
            grid.Controls.Add(status, 0, 8);
            progress.Dock = DockStyle.Fill;
            progress.Margin = new Padding(3, 6, 3, 11);
            progress.AccessibleName = "当前媒体流的下载进度";
            grid.Controls.Add(progress, 0, 9);

            details.Dock = DockStyle.Fill;
            details.AccessibleName = "下载日志";
            grid.Controls.Add(details, 0, 10);

            var dependencies = new LinkLabel
            {
                Text = "安装下载组件",
                TextAlign = ContentAlignment.MiddleLeft,
                Dock = DockStyle.Fill,
                LinkColor = Accent,
                ActiveLinkColor = Ink
            };
            dependencies.LinkClicked += (sender, args) => Open(
                "https://github.com/fepicture/bilibili-download#安装下载组件");
            openFolder.Dock = DockStyle.Fill;
            openFolder.Click += (sender, args) =>
            {
                if (Directory.Exists(folder.Text)) Open(folder.Text);
                else SetStatus("请先选择保存目录。", true);
            };
            grid.Controls.Add(Pair(dependencies, openFolder, 114), 0, 11);

            format.SelectedIndexChanged += (sender, args) => RefreshToolStatus();
            Activated += (sender, args) => { if (!busy && details.TextLength == 0) RefreshToolStatus(); };
            AcceptButton = start;
            ActiveControl = link;
            RefreshToolStatus();
        }

        private static Label Caption(string text, Color color)
        {
            return new Label { Text = text, ForeColor = color, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        }

        private static Control Pair(Control left, Control right, int rightWidth)
        {
            var pair = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 2 };
            pair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pair.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, rightWidth));
            right.Dock = DockStyle.Fill;
            pair.Controls.Add(left, 0, 0);
            pair.Controls.Add(right, 1, 0);
            return pair;
        }

        private void ChooseFolder(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog { Description = "选择保存视频或音频的目录" })
            {
                if (Directory.Exists(folder.Text)) dialog.SelectedPath = folder.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK) folder.Text = dialog.SelectedPath;
            }
        }

        private async void StartDownload(object sender, EventArgs e)
        {
            if (busy) return;
            try
            {
                var uri = VideoLink.Parse(link.Text);
                string downloader = ToolPaths.Find("yt-dlp.exe");
                if (downloader == null)
                    throw new InvalidOperationException("未找到 yt-dlp.exe。请先打开左下角的下载组件说明。");
                if (!Directory.Exists(folder.Text))
                    throw new InvalidOperationException("请选择一个存在的保存目录。");

                var mode = format.SelectedIndex == 1 ? DownloadMode.Audio : DownloadMode.Video;
                string ffmpeg = ToolPaths.Find("ffmpeg.exe");
                SetBusy(true);
                details.Clear();
                progress.Value = 0;
                progress.Style = ProgressBarStyle.Marquee;
                SetStatus("正在读取视频信息…");
                uri = await VideoLink.ResolveAsync(uri);
                var result = await DownloadEngine.RunAsync(downloader, ffmpeg, uri, folder.Text, mode, new Progress<string>(Report));
                progress.Style = ProgressBarStyle.Continuous;
                progress.Value = 100;
                SetStatus("已保存 " + Path.GetFileName(result));
                Log("已保存到 " + result);
            }
            catch (Exception error)
            {
                progress.Style = ProgressBarStyle.Continuous;
                progress.Value = 0;
                SetStatus(error.Message.Split('\n')[0].TrimEnd('\r'), true);
                Log(error.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void Report(string line)
        {
            if (!busy) return;
            var percent = DownloadEngine.Percent(line);
            if (percent.HasValue)
            {
                progress.Style = ProgressBarStyle.Continuous;
                progress.Value = percent.Value;
                SetStatus("当前媒体流 " + percent.Value + "%");
            }
            else if (DownloadEngine.IsMerging(line))
            {
                progress.Style = ProgressBarStyle.Marquee;
                SetStatus("正在整理媒体文件…");
            }
            else Log(line);
        }

        private void SetBusy(bool downloading)
        {
            busy = downloading;
            link.Enabled = browse.Enabled = format.Enabled = start.Enabled = !downloading;
        }

        private void RefreshToolStatus()
        {
            if (ToolPaths.Find("yt-dlp.exe") == null)
                SetStatus("请先准备 yt-dlp.exe。", true);
            else if (format.SelectedIndex == 0 && ToolPaths.Find("ffmpeg.exe") == null)
                SetStatus("未检测到 FFmpeg。分离的音视频需要 FFmpeg 才能合并。");
            else SetStatus("可以开始下载");
        }

        private void SetStatus(string text, bool error = false)
        {
            status.Text = text;
            status.ForeColor = error ? Color.FromArgb(153, 53, 42) : Muted;
            status.AutoEllipsis = true;
        }

        private void Log(string line)
        {
            if (details.TextLength > 16000) details.Clear();
            details.AppendText(line + Environment.NewLine);
        }

        private void Open(string path)
        {
            try { Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception error) { SetStatus(error.Message, true); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                SetStatus("下载进行中，完成后可以关闭窗口。");
            }
            base.OnFormClosing(e);
        }
    }
}
