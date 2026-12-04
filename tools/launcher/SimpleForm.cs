using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace RizzAmd
{
    /// <summary>
    /// Minimal launcher: console model, output size, FSR, frame generation, shader warm-up
    /// and save import. It writes the same config files the batch file reads.
    /// </summary>
    internal sealed class SimpleForm : Form
    {
        private readonly string _root;
        private readonly Dictionary<string, string> _values;
        private readonly string _gameExe;

        private readonly ComboBox _console;
        private readonly ComboBox _output;
        private readonly CheckBox _fsr;
        private readonly ComboBox _fsrScale;
        private readonly CheckBox _fg;
        private readonly CheckBox _rt;
        private readonly Label _status;
        private readonly Label _game;

        private static readonly string[] Outputs = { "1280x720", "1920x1080", "2560x1440", "3840x2160" };

        public SimpleForm()
        {
            _root = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            _values = Catalog.Defaults();
            string gameExe, customEnv;
            bool consoleExplicit;
            ConfigStore.Load(_root, _values, out gameExe, out customEnv, out consoleExplicit);
            _gameExe = gameExe;

            Text = "RIZZ AMD";
            ClientSize = new Size(600, 540);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body;

            Label title = new Label();
            title.Text = "RIZZ AMD";
            title.Font = Theme.H2;
            title.ForeColor = Theme.Text;
            title.BackColor = Theme.Bg;
            title.AutoSize = true;
            title.Location = new Point(22, 14);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "Console profile, output, upscaling and frame generation.";
            sub.Font = Theme.Small;
            sub.ForeColor = Theme.Muted;
            sub.BackColor = Theme.Bg;
            sub.AutoSize = true;
            sub.Location = new Point(24, 48);
            Controls.Add(sub);

            AddLabel("Console", 22, 88);
            _console = AddCombo(170, 84, new string[] { "Series S (Lockhart)", "Series X (Anaconda)" }, 250);
            _console.SelectedIndex = ConfigStore.Get(_values, "RIZZ_CONSOLE") == "series-x" ? 1 : 0;
            _console.SelectedIndexChanged += delegate { ApplyConsoleDefaults(); };

            AddLabel("Output resolution", 22, 128);
            _output = AddCombo(170, 124, Outputs, 250);
            SelectOutput(ConfigStore.Get(_values, "VICTORY_OUTPUT"));

            AddLabel("Upscaling", 22, 168);
            _fsr = new CheckBox();
            _fsr.Text = "FidelityFX upscaling (FSR 3.1 on RDNA2)";
            _fsr.AutoSize = true;
            _fsr.ForeColor = Theme.Muted;
            _fsr.BackColor = Theme.Bg;
            _fsr.Location = new Point(170, 166);
            _fsr.Checked = ConfigStore.Get(_values, "VICTORY_FSR_PC") == "1";
            _fsr.CheckedChanged += delegate { if (_fsr.Checked) ApplyFsrRequirements(); };
            Controls.Add(_fsr);

            AddLabel("Upscale", 22, 200);
            _fsrScale = AddCombo(170, 196, new string[] { "720 \u2192 1080", "1080 \u2192 1440" }, 250);
            string scale = ConfigStore.Get(_values, "VICTORY_FFX_SCALE");
            _fsrScale.SelectedIndex = scale == "0.75" ? 1 : 0;
            _fsrScale.SelectedIndexChanged += delegate { ApplyUpscaleConsole(); };

            AddLabel("Frame generation", 22, 238);
            _fg = new CheckBox();
            _fg.Text = "FSR frame generation 2x (requires upscaling)";
            _fg.AutoSize = true;
            _fg.ForeColor = Theme.Muted;
            _fg.BackColor = Theme.Bg;
            _fg.Location = new Point(170, 236);
            _fg.Checked = ConfigStore.Get(_values, "RIZZ_FRAMEGEN") == "1";
            Controls.Add(_fg);

            AddLabel("Ray tracing", 22, 266);
            _rt = new CheckBox();
            _rt.Text = "Build the ray-tracing structure (off = faster, console look)";
            _rt.AutoSize = true;
            _rt.ForeColor = Theme.Muted;
            _rt.BackColor = Theme.Bg;
            _rt.Location = new Point(170, 264);
            _rt.Checked = ConfigStore.Get(_values, "VICTORY_BVH_BUILDER") == "1";
            Controls.Add(_rt);

            _game = new Label();
            _game.Text = _gameExe.Length > 0 ? "Game: " + _gameExe : "Game path not set - open the classic launcher (--classic).";
            _game.ForeColor = _gameExe.Length > 0 ? Theme.Dim : Theme.Warn;
            _game.BackColor = Theme.Bg;
            _game.AutoSize = false;
            _game.AutoEllipsis = true;
            _game.Location = new Point(22, 306);
            _game.Size = new Size(556, 18);
            Controls.Add(_game);

            _status = new Label();
            _status.Text = "";
            _status.ForeColor = Theme.Dim;
            _status.BackColor = Theme.Bg;
            _status.AutoSize = false;
            _status.Location = new Point(22, 330);
            _status.Size = new Size(556, 18);
            Controls.Add(_status);

            Button warm = MakeButton("Warm shaders", 22, 358, 170);
            warm.Click += delegate { Warm(); };
            Controls.Add(warm);

            Button import = MakeButton("Import save (ZIP)", 202, 358, 170);
            import.Click += delegate { ImportSave(); };
            Controls.Add(import);

            Button save = MakeButton("Save", 382, 358, 90);
            save.Click += delegate { if (SaveSettings()) SetStatus("Saved.", Theme.Success); };
            Controls.Add(save);

            Button compiler = MakeButton("AMD compiler DLL...", 22, 398, 190);
            compiler.Click += delegate { InstallCompilerDll(); };
            Controls.Add(compiler);

            Label compilerHint = new Label();
            compilerHint.Text = "Optional: install a specific amdxc64.dll next to the launcher (a copy there wins over the system one).";
            compilerHint.ForeColor = Theme.Dim;
            compilerHint.BackColor = Theme.Bg;
            compilerHint.AutoSize = false;
            compilerHint.Location = new Point(222, 398);
            compilerHint.Size = new Size(356, 34);
            Controls.Add(compilerHint);

            Button launch = MakeButton("Launch", 22, 452, 550);
            launch.Height = 44;
            launch.BackColor = Theme.Accent;
            launch.ForeColor = Color.White;
            launch.Click += delegate { Launch(); };
            Controls.Add(launch);

            SetStatus(_gameExe.Length > 0 ? "Ready." : "Set the game path in the classic launcher first.", _gameExe.Length > 0 ? Theme.Dim : Theme.Warn);
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.ForeColor = Theme.Text;
            label.BackColor = Theme.Bg;
            label.AutoSize = true;
            label.Location = new Point(x, y);
            Controls.Add(label);
        }

        private ComboBox AddCombo(int x, int y, string[] items, int width)
        {
            ComboBox box = new ComboBox();
            box.DropDownStyle = ComboBoxStyle.DropDownList;
            box.FlatStyle = FlatStyle.Flat;
            box.BackColor = Theme.Field;
            box.ForeColor = Theme.Text;
            box.Items.AddRange(items);
            box.Location = new Point(x, y);
            box.Width = width;
            Controls.Add(box);
            return box;
        }

        private Button MakeButton(string text, int x, int y, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Theme.Field;
            button.BackColor = Theme.Card;
            button.ForeColor = Theme.Text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, 34);
            return button;
        }

        private void SelectOutput(string mode)
        {
            int index = Array.IndexOf(Outputs, mode);
            _output.SelectedIndex = index >= 0 ? index : 1;
        }

        private void ApplyConsoleDefaults()
        {
            SelectOutput(_console.SelectedIndex == 1 ? "3840x2160" : "1920x1080");
        }

        /// <summary>720 into 1080 (0.6667) or 1080 into 1440 (0.75); FSR 3.1 handles both.</summary>
        private void ApplyFsrRequirements()
        {
            ApplyUpscaleConsole();
            SetStatus("Upscale preset: " + Convert.ToString(_fsrScale.SelectedItem) + " (FSR 3.1).", Theme.Dim);
        }

        /// <summary>Series S cannot output 1440p, so the 1080-into-1440 preset needs Series X.</summary>
        private void ApplyUpscaleConsole()
        {
            if (_fsrScale.SelectedIndex == 1 && _console.SelectedIndex != 1)
            {
                _console.SelectedIndex = 1;
                SetStatus("1080 \u2192 1440 needs Series X; console switched to Series X.", Theme.Warn);
            }
        }

        private void SetStatus(string text, Color color)
        {
            _status.Text = text;
            _status.ForeColor = color;
        }

        private string UpscaleOutput()
        {
            return _fsrScale.SelectedIndex == 1 ? "2560x1440" : "1920x1080";
        }

        private string UpscaleScale()
        {
            return _fsrScale.SelectedIndex == 1 ? "0.75" : "0.6667";
        }

        private bool SaveSettings()
        {
            _values["RIZZ_CONSOLE"] = _console.SelectedIndex == 1 ? "series-x" : "series-s";
            _values["VICTORY_OUTPUT"] = Convert.ToString(_output.SelectedItem);
            _values["VICTORY_SKIP_INTRO"] = "0";
            _values["VICTORY_FRAMEGEN_AHEAD"] = _fg.Checked ? "0" : "1";
            _values["VICTORY_SUBMIT_FRAMES"] = _fg.Checked ? "1" : "2";
            _values["RIZZ_FRAMEGEN"] = _fg.Checked ? "1" : "0";
            _values["RIZZ_PROFILE"] = "custom";
            _values["VICTORY_BVH_BUILDER"] = _rt.Checked ? "1" : "0";

            if (_fsr.Checked)
            {
                // Series S with FSR 3.1: 720 into 1080 or 1080 into 1440.
                if (_fsrScale.SelectedIndex == 1) _values["RIZZ_CONSOLE"] = "series-x";
                _values["VICTORY_OUTPUT"] = UpscaleOutput();
                _values["VICTORY_FSR_PC"] = "1";
                _values["VICTORY_FSR_4K"] = "";
                _values["VICTORY_UPSCALER"] = "7";
                _values["VICTORY_FFX_SCALE"] = UpscaleScale();
                _values["VICTORY_FIDELITYFX_DIR"] = Path.Combine(_root, "fidelityfx");
                _values["VICTORY_COMPILER_GUARD"] = "1";
            }
            else
            {
                _values["VICTORY_FSR_PC"] = "0";
                _values["VICTORY_FSR_4K"] = "";
                _values["VICTORY_UPSCALER"] = "";
                _values["VICTORY_FFX_SCALE"] = "";
                _values["VICTORY_FIDELITYFX_DIR"] = "";
            }

            try
            {
                ConfigStore.SaveGame(_root, _gameExe);
                ConfigStore.SaveSettings(_root, _values);
                return true;
            }
            catch (Exception ex)
            {
                SetStatus("Save failed: " + ex.Message, Theme.Danger);
                return false;
            }
        }

        private void Warm()
        {
            if (!SaveSettings()) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    "/c \"\"" + Path.Combine(_root, "rizz-amd.bat") + "\" --warm --no-pause --no-gui\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = _root;
                Process.Start(psi);
                SetStatus("Warming shaders in the background - this can take a while.", Theme.Warn);
            }
            catch (Exception ex)
            {
                SetStatus("Warm-up failed: " + ex.Message, Theme.Danger);
            }
        }

        private void ImportSave()
        {
            if (Process.GetProcessesByName("RIZZ_AMD").Length > 0)
            {
                MessageBox.Show(this, "Close the game before importing a save.", "Import save",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Import save archive";
                dlg.Filter = "Save archive (*.zip)|*.zip|All files (*.*)|*.*";
                string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                dlg.InitialDirectory = Directory.Exists(downloads) ? downloads : _root;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    int files;
                    if (SaveArchive.HasSaves(_root))
                    {
                        SaveArchive.Export(_root, "before-import-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                        files = SaveArchive.Import(_root, dlg.FileName);
                    }
                    else
                    {
                        files = SaveArchive.Import(_root, dlg.FileName);
                    }
                    SetStatus("Save imported: " + files + " files.", Theme.Success);
                    MessageBox.Show(this, "Imported " + files + " file(s) into\r\n" + SaveArchive.SavesRoot(_root),
                        "Import save", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    SetStatus("Import failed: " + ex.Message, Theme.Danger);
                    MessageBox.Show(this, "Import failed:\r\n\r\n" + ex.Message, "Import save",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void InstallCompilerDll()
        {
            using (Form dialog = new Form())
            {
                dialog.Text = "AMD compiler DLL";
                dialog.ClientSize = new Size(540, 150);
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.BackColor = Theme.Bg;
                dialog.ForeColor = Theme.Text;
                dialog.Font = Theme.Body;

                Label tip = new Label();
                tip.Text = "Full path to amdxc64.dll (it will be copied next to the launcher):";
                tip.AutoSize = true;
                tip.ForeColor = Theme.Text;
                tip.BackColor = Theme.Bg;
                tip.Location = new Point(16, 16);
                dialog.Controls.Add(tip);

                TextBox path = new TextBox();
                path.Location = new Point(16, 46);
                path.Width = 500;
                path.BackColor = Theme.Field;
                path.ForeColor = Theme.Text;
                path.BorderStyle = BorderStyle.FixedSingle;
                dialog.Controls.Add(path);

                Button install = new Button();
                install.Text = "Install";
                install.FlatStyle = FlatStyle.Flat;
                install.FlatAppearance.BorderColor = Theme.Field;
                install.BackColor = Theme.Card;
                install.ForeColor = Theme.Text;
                install.Location = new Point(326, 100);
                install.Size = new Size(90, 32);
                install.DialogResult = DialogResult.OK;
                dialog.Controls.Add(install);

                Button cancel = new Button();
                cancel.Text = "Cancel";
                cancel.FlatStyle = FlatStyle.Flat;
                cancel.FlatAppearance.BorderColor = Theme.Field;
                cancel.BackColor = Theme.Card;
                cancel.ForeColor = Theme.Text;
                cancel.Location = new Point(426, 100);
                cancel.Size = new Size(90, 32);
                cancel.DialogResult = DialogResult.Cancel;
                dialog.Controls.Add(cancel);

                dialog.AcceptButton = install;
                dialog.CancelButton = cancel;

                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                string source = path.Text.Trim().Trim('"');
                if (source.Length == 0 || !File.Exists(source))
                {
                    SetStatus("That file does not exist.", Theme.Danger);
                    return;
                }

                try
                {
                    string target = Path.Combine(_root, "amdxc64.dll");
                    if (File.Exists(target))
                    {
                        string backup = target + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
                        File.Copy(target, backup, true);
                    }
                    File.Copy(source, target, true);
                    SetStatus("Installed amdxc64.dll from " + source, Theme.Success);
                }
                catch (Exception ex)
                {
                    SetStatus("Install failed (close the game first): " + ex.Message, Theme.Danger);
                }
            }
        }

        private void Launch()
        {
            if (_gameExe.Trim().Length == 0 || !File.Exists(_gameExe))
            {
                SetStatus("Game path is not set. Open the classic launcher (--classic) and pick it.", Theme.Danger);
                return;
            }
            if (!SaveSettings()) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    "/c \"\"" + Path.Combine(_root, "rizz-amd.bat") + "\" --no-gui --no-pause --no-wait\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = _root;
                Process.Start(psi);
                SetStatus("Launching " + Path.GetFileName(_gameExe) + " ...", Theme.Success);
                Timer timer = new Timer();
                timer.Interval = 900;
                timer.Tick += delegate { timer.Stop(); timer.Dispose(); Close(); };
                timer.Start();
            }
            catch (Exception ex)
            {
                SetStatus("Launch failed: " + ex.Message, Theme.Danger);
            }
        }
    }
}
