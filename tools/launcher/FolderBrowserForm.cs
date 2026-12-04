using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace RizzAmd
{
    /// <summary>
    /// Built-in folder viewer, so save/log folders can be inspected even when Windows
    /// cannot start explorer.exe (for example from an elevated or restricted process).
    /// </summary>
    internal sealed class FolderBrowserForm : Form
    {
        private readonly TextBox _pathBox;
        private readonly ListView _list;
        private readonly Label _status;

        public FolderBrowserForm(string path)
        {
            Text = "RIZZ AMD \u2014 folder";
            ClientSize = new Size(760, 470);
            MinimumSize = new Size(560, 320);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            ShowInTaskbar = true;

            Label header = new Label();
            header.Text = "Folder contents";
            header.Font = Theme.H2;
            header.ForeColor = Theme.Text;
            header.BackColor = Theme.Bg;
            header.AutoSize = true;
            header.Location = new Point(14, 12);
            Controls.Add(header);

            _pathBox = new TextBox();
            _pathBox.ReadOnly = true;
            _pathBox.BorderStyle = BorderStyle.FixedSingle;
            _pathBox.BackColor = Theme.Field;
            _pathBox.ForeColor = Theme.Text;
            _pathBox.Font = Theme.Mono;
            _pathBox.Location = new Point(14, 40);
            _pathBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _pathBox.Width = ClientSize.Width - 28;
            Controls.Add(_pathBox);

            _list = new ListView();
            _list.View = View.Details;
            _list.FullRowSelect = true;
            _list.GridLines = false;
            _list.BorderStyle = BorderStyle.FixedSingle;
            _list.BackColor = Theme.Card;
            _list.ForeColor = Theme.Text;
            _list.Font = Theme.Body;
            _list.Location = new Point(14, 70);
            _list.Size = new Size(ClientSize.Width - 28, ClientSize.Height - 150);
            _list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _list.Columns.Add("Name", 380);
            _list.Columns.Add("Size", 100, HorizontalAlignment.Right);
            _list.Columns.Add("Modified", 200);
            _list.DoubleClick += delegate { OpenSelected(); };
            Controls.Add(_list);

            _status = new Label();
            _status.Text = "";
            _status.ForeColor = Theme.Muted;
            _status.BackColor = Theme.Bg;
            _status.AutoSize = false;
            _status.Location = new Point(14, ClientSize.Height - 72);
            _status.Size = new Size(ClientSize.Width - 28, 18);
            _status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_status);

            RzButton up = new RzButton("\u2191 Up", BtnStyle.Ghost, 80, 34);
            up.Location = new Point(14, ClientSize.Height - 44);
            up.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            up.Click += delegate { GoUp(); };
            Controls.Add(up);

            RzButton open = new RzButton("Open", BtnStyle.Secondary, 90, 34);
            open.Location = new Point(102, ClientSize.Height - 44);
            open.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            open.Click += delegate { OpenSelected(); };
            Controls.Add(open);

            RzButton copy = new RzButton("Copy path", BtnStyle.Ghost, 110, 34);
            copy.Location = new Point(200, ClientSize.Height - 44);
            copy.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            copy.Click += delegate
            {
                try { Clipboard.SetText(_pathBox.Text); _status.Text = "Path copied."; }
                catch { _status.Text = "Could not copy the path."; }
            };
            Controls.Add(copy);

            RzButton shell = new RzButton("Explorer", BtnStyle.Ghost, 100, 34);
            shell.Location = new Point(318, ClientSize.Height - 44);
            shell.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            shell.Click += delegate { OpenInExplorer(); };
            Controls.Add(shell);

            RzButton close = new RzButton("Close", BtnStyle.Ghost, 90, 34);
            close.Location = new Point(ClientSize.Width - 104, ClientSize.Height - 44);
            close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            close.Click += delegate { Close(); };
            Controls.Add(close);

            LoadFolder(path);
        }

        private void LoadFolder(string path)
        {
            try
            {
                DirectoryInfo dir = new DirectoryInfo(path);
                if (!dir.Exists)
                {
                    _status.Text = "Folder does not exist: " + path;
                    _pathBox.Text = path;
                    return;
                }

                _pathBox.Text = dir.FullName;
                _list.BeginUpdate();
                _list.Items.Clear();
                int folders = 0;
                int files = 0;
                foreach (DirectoryInfo sub in dir.GetDirectories())
                {
                    ListViewItem item = new ListViewItem(sub.Name);
                    item.SubItems.Add("");
                    item.SubItems.Add(sub.LastWriteTime.ToString("g"));
                    item.Tag = sub.FullName;
                    item.ForeColor = Color.FromArgb(255, 190, 120);
                    _list.Items.Add(item);
                    folders++;
                }
                foreach (FileInfo file in dir.GetFiles())
                {
                    ListViewItem item = new ListViewItem(file.Name);
                    item.SubItems.Add(FormatSize(file.Length));
                    item.SubItems.Add(file.LastWriteTime.ToString("g"));
                    item.Tag = file.FullName;
                    _list.Items.Add(item);
                    files++;
                }
                _list.EndUpdate();
                _status.Text = folders + " folder(s), " + files + " file(s)";
            }
            catch (Exception ex)
            {
                _status.Text = "Cannot read this folder: " + ex.Message;
            }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024L * 1024L) return (bytes / (1024.0 * 1024.0 * 1024.0)).ToString("0.##") + " GB";
            if (bytes >= 1024L * 1024L) return (bytes / (1024.0 * 1024.0)).ToString("0.##") + " MB";
            if (bytes >= 1024L) return (bytes / 1024.0).ToString("0.##") + " KB";
            return bytes + " B";
        }

        private void OpenSelected()
        {
            if (_list.SelectedItems.Count == 0) return;
            string path = _list.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(path)) return;
            if (Directory.Exists(path)) LoadFolder(path);
        }

        private void GoUp()
        {
            string current = _pathBox.Text;
            try
            {
                DirectoryInfo dir = new DirectoryInfo(current);
                if (dir.Parent != null) LoadFolder(dir.Parent.FullName);
            }
            catch { }
        }

        private void OpenInExplorer()
        {
            string path = _pathBox.Text;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = path;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch
            {
                MessageBox.Show(this,
                    "Windows could not start Explorer. Use \"Copy path\" and paste it into Explorer manually:\r\n\r\n" + path,
                    "Open in Explorer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
