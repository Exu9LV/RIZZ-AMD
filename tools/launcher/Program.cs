using System;
using System.Drawing;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace RizzAmd
{
    internal static class Program
    {
        [STAThread]
        private static void TryLog(string dir, string message)
        {
            try
            {
                string logs = Path.Combine(dir, "logs");
                Directory.CreateDirectory(logs);
                File.AppendAllText(Path.Combine(logs, "overlay.log"),
                    DateTime.Now.ToString("s") + "  " + message + "\r\n");
            }
            catch { }
        }

        private static void Main(string[] args)
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
                if (args.Length > 0 && args[0] == "--reset")
                {
                    string env = ConfigStore.LoadCustomEnv(Path.Combine(baseDir, ConfigStore.CustomEnvFile));
                    ConfigStore.SaveSettings(baseDir, Catalog.Defaults());
                    ConfigStore.SaveCustomEnv(baseDir, env);
                    return;
                }
                Application.EnableVisualStyles();
                string crashDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
                Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { TryLog(crashDir, "launcher crash: " + e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { TryLog(crashDir, "launcher fatal: " + e.ExceptionObject); };

                Application.SetCompatibleTextRenderingDefault(false);

                if (args.Length > 0 && args[0] == "--overlay")
                {
                    string dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
                    Dictionary<string, string> values = Catalog.Defaults();
                    string gameExe, customEnv;
                    bool consoleExplicit;
                    ConfigStore.Load(dir, values, out gameExe, out customEnv, out consoleExplicit);
                    string overlayText = OverlayForm.Describe(values);
                    TryLog(dir, "overlay start: fg=" + ConfigStore.Get(values, "RIZZ_FRAMEGEN") +
                        " upscaler=" + ConfigStore.Get(values, "VICTORY_UPSCALER") +
                        " scale=" + ConfigStore.Get(values, "VICTORY_RENDER_SCALE") +
                        " pos=" + ConfigStore.Get(values, "RIZZ_OVERLAY_POS") +
                        " text=" + (overlayText ?? "null"));
                    if (overlayText == null) return;
                    try
                    {
                        Application.Run(new OverlayForm(overlayText, OverlayForm.FgConfigured(values), ConfigStore.Get(values, "RIZZ_OVERLAY_POS")));
                    }
                    catch (Exception ex)
                    {
                        TryLog(dir, "overlay crashed: " + ex);
                    }
                    TryLog(dir, "overlay ended");
                    return;
                }

                string shot = null;
                string shotPreset = args.Length > 3 ? args[3] : null;
                string startPage = null;
                if (args.Length > 0 && args[0] == "--shot")
                {
                    shot = args.Length > 1 ? args[1] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shot.png");
                    startPage = args.Length > 2 ? args[2] : "game";
                }

                bool useClassic = shot != null || (args.Length > 0 && args[0] == "--classic");
                if (!useClassic)
                {
                    using (SimpleForm simple = new SimpleForm())
                    {
                        Application.Run(simple);
                    }
                    return;
                }

                using (MainForm form = new MainForm(startPage))
                {
                    if (shotPreset != null) form.ApplyPresetByKey(shotPreset);
                    if (shot != null)
                    {
                        form.Show();
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(250);
                        Application.DoEvents();
                        using (Bitmap bmp = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                        {
                            form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                            bmp.Save(shot, ImageFormat.Png);
                        }
                        form.Close();
                        return;
                    }
                    Application.Run(form);
                }
            }
            catch (Exception ex)
            {
                LogCrash(ex);
                MessageBox.Show("RIZZ AMD launcher failed to start:\r\n\r\n" + ex.Message,
                    "RIZZ AMD", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void LogCrash(Exception ex)
        {
            try
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "launcher_error.log"),
                    DateTime.Now.ToString("s") + "  " + ex + Environment.NewLine + Environment.NewLine);
            }
            catch { }
        }
    }
}
