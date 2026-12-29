using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Alwa's Awakening Simplified Chinese Patch Installer")]
[assembly: AssemblyProduct("Alwa's Awakening Simplified Chinese Patch")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace AlwaZhHansInstaller
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerWindow());
        }
    }

    internal sealed class InstallerWindow : Form
    {
        private readonly ComboBox directory = new ComboBox();
        private readonly Label status = new Label();
        private readonly Button install = new Button();
        private readonly Button uninstall = new Button();

        internal InstallerWindow()
        {
            Text = "阿尔瓦的觉醒 · 简体中文补丁安装器";
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 10f);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(620, 282);
            MinimumSize = new Size(550, 310);
            MaximizeBox = false;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 18, 22, 14), ColumnCount = 1, RowCount = 6 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            root.Controls.Add(new Label { Text = "《阿尔瓦的觉醒》简体中文补丁", Font = new Font(Font, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 7) }, 0, 0);
            root.Controls.Add(new Label { Text = "Windows Steam 版 · 请关闭游戏后安装或卸载补丁。", AutoSize = true, Margin = new Padding(0, 0, 0, 15) }, 0, 1);
            root.Controls.Add(new Label { Text = "游戏目录（包含 AlwasAwakening.exe）：", AutoSize = true, Margin = new Padding(0, 0, 0, 4) }, 0, 2);

            var pathRow = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            directory.Dock = DockStyle.Fill;
            directory.AccessibleName = "游戏目录";
            directory.Margin = new Padding(0, 2, 9, 2);
            var browse = new Button { Text = "浏览…", AutoSize = true, Margin = new Padding(0), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            browse.Click += delegate { Browse(); };
            pathRow.Controls.Add(directory, 0, 0);
            pathRow.Controls.Add(browse, 1, 0);
            root.Controls.Add(pathRow, 0, 3);

            status.Dock = DockStyle.Fill;
            status.Padding = new Padding(0, 5, 0, 5);
            status.ForeColor = SystemColors.GrayText;
            root.Controls.Add(status, 0, 4);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Margin = new Padding(0) };
            var close = new Button { Text = "关闭", Width = 90, Height = 34, DialogResult = DialogResult.Cancel };
            install.Text = "安装补丁";
            uninstall.Text = "卸载补丁";
            install.Size = uninstall.Size = new Size(108, 34);
            install.Click += delegate { RunOperation(true); };
            uninstall.Click += delegate { RunOperation(false); };
            actions.Controls.AddRange(new Control[] { close, install, uninstall });
            root.Controls.Add(actions, 0, 5);
            CancelButton = close;
            AcceptButton = install;

            List<string> paths = SteamLocator.FindGameDirectories().ToList();
            directory.Items.AddRange(paths.Cast<object>().ToArray());
            if (paths.Count == 1) directory.SelectedIndex = 0;
            directory.TextChanged += delegate { RefreshState(); };
            RefreshState();
        }

        private void Browse()
        {
            using (var dialog = new FolderBrowserDialog { Description = "请选择 Steam 游戏目录（包含 AlwasAwakening.exe）", ShowNewFolderButton = false })
            {
                if (Directory.Exists(directory.Text)) dialog.SelectedPath = directory.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK) directory.Text = dialog.SelectedPath;
            }
        }

        private string SelectedDirectory()
        {
            string input = directory.Text.Trim().Trim('"');
            return input.Length == 0 ? null : Path.GetFullPath(input);
        }

        private void RefreshState()
        {
            install.Enabled = uninstall.Enabled = false;
            try
            {
                string game = SelectedDirectory();
                if (game == null)
                {
                    status.Text = directory.Items.Count > 1 ? "找到多个游戏目录，请从下拉列表选择。" : "未找到游戏目录。请点击「浏览…」手动选择。";
                    return;
                }
                if (!File.Exists(Path.Combine(game, PatchInstaller.GameExe))) { status.Text = "所选目录没有 AlwasAwakening.exe。"; return; }
                PatchState state = PatchInstaller.State(game);
                install.Enabled = state == PatchState.Absent;
                uninstall.Enabled = state == PatchState.Installed;
                status.Text = state == PatchState.Installed ? "此目录已安装本简体中文补丁。" : state == PatchState.Conflict ? "发现现有模组或不完整的补丁，本安装器不会覆盖或删除。" : "已找到游戏。点击「安装补丁」时会校验游戏版本。";
            }
            catch (Exception) { status.Text = "无法读取所选目录，请确认路径和访问权限。"; }
        }

        private void RunOperation(bool installing)
        {
            try
            {
                string game = SelectedDirectory();
                if (game == null) return;
                if (!installing && MessageBox.Show(this, "确定卸载简体中文补丁？不会删除原版游戏文件或存档。", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                UseWaitCursor = true;
                install.Enabled = uninstall.Enabled = false;
                bool changed = installing ? PatchInstaller.Install(game) : PatchInstaller.Uninstall(game);
                string message = installing ? (changed ? "安装完成。请从 Steam 启动游戏，默认启用简体中文。" : "已安装本补丁。") : (changed ? "已卸载简体中文补丁。" : "没有发现本补丁。");
                UseWaitCursor = false;
                MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error)
            {
                UseWaitCursor = false;
                string note = error is UnauthorizedAccessException ? "当前账户没有写入该游戏目录的权限。\n\n" : "";
                MessageBox.Show(this, note + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { UseWaitCursor = false; RefreshState(); }
        }
    }
}
