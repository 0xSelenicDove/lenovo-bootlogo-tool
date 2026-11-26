using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// Boot Logo Tool - sets the Lenovo boot logo using Lenovo's AIToolAPI.dll
// (the newer SetLogDIYCheck call, as used by Lenovo PC Manager).
// Must run elevated and as a 32-bit process (the DLL is 32-bit).
namespace BootLogoTool
{
    static class Native
    {
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr LoadLibrary(string path);
        [DllImport("kernel32", CharSet = CharSet.Ansi)]
        static extern IntPtr GetProcAddress(IntPtr module, string name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int GetInfoFn(ref byte enable, ref uint format, ref int height, ref int width);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int SetInfoFn(byte enable);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int SetCheckFn([MarshalAs(UnmanagedType.LPStr)] string path);

        static GetInfoFn getInfo; static SetInfoFn setInfo; static SetCheckFn setCheck;

        public static void Init(string dll)
        {
            IntPtr m = LoadLibrary(dll);
            if (m == IntPtr.Zero)
                throw new Exception("Cannot load " + dll + " (error " + Marshal.GetLastWin32Error() + ")");
            getInfo = (GetInfoFn)Marshal.GetDelegateForFunctionPointer(Need(m, "GetLogoDIYInfo"), typeof(GetInfoFn));
            setInfo = (SetInfoFn)Marshal.GetDelegateForFunctionPointer(Need(m, "SetLogoDIYInfo"), typeof(SetInfoFn));
            setCheck = (SetCheckFn)Marshal.GetDelegateForFunctionPointer(Need(m, "SetLogDIYCheck"), typeof(SetCheckFn));
        }
        static IntPtr Need(IntPtr m, string n)
        {
            IntPtr p = GetProcAddress(m, n);
            if (p == IntPtr.Zero) throw new Exception("AIToolAPI.dll lacks " + n + " (wrong DLL version?)");
            return p;
        }

        public class Info { public bool Ok; public bool Enabled; public uint Format; public int Height, Width; }
        public static Info GetInfo()
        {
            byte e = 0; uint f = 0; int h = 0, w = 0;
            int r = getInfo(ref e, ref f, ref h, ref w);
            return new Info { Ok = r != 0, Enabled = e != 0, Format = f, Height = h, Width = w };
        }
        public static bool SetEnabled(bool on) { return setInfo((byte)(on ? 1 : 0)) != 0; }
        public static bool SetCheck(string path) { return setCheck(path) > 0; }
    }

    static class Esp
    {
        public static string Mount()
        {
            for (char c = 'Z'; c >= 'D'; c--)
            {
                if (Directory.Exists(c + ":\\")) continue;
                Run("mountvol", c + ": /S");
                if (Directory.Exists(c + ":\\EFI")) return c.ToString();
                Run("mountvol", c + ": /D");
                break;
            }
            throw new Exception("Could not mount the EFI system partition.");
        }
        public static void Unmount(string letter) { Run("mountvol", letter + ": /D"); }
        static void Run(string exe, string args)
        {
            var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true };
            using (var p = Process.Start(psi)) p.WaitForExit();
        }
    }

    class MainForm : Form
    {
        TextBox pathBox = new TextBox();
        Button browseBtn = new Button(), applyBtn = new Button(), restoreBtn = new Button();
        CheckBox fitBox = new CheckBox();
        Label statusLbl = new Label();
        PictureBox preview = new PictureBox();
        TextBox logBox = new TextBox();
        Native.Info info;

        public MainForm()
        {
            Text = "Lenovo Boot Logo Tool";
            AutoScaleMode = AutoScaleMode.None;
            float k;
            using (var g0 = CreateGraphics()) k = g0.DpiX / 96f;
            Func<int, int> S = v => (int)Math.Round(v * k);
            Font = SystemFonts.MessageBoxFont;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            int W = S(540);

            var root = new TableLayoutPanel();
            root.ColumnCount = 1; root.AutoSize = true; root.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            root.Padding = new Padding(S(12)); root.Dock = DockStyle.Fill;

            statusLbl.AutoSize = true; statusLbl.MaximumSize = new Size(W, 0); statusLbl.Margin = new Padding(0, 0, 0, S(8));

            var pathRow = new TableLayoutPanel();
            pathRow.ColumnCount = 2; pathRow.RowCount = 1; pathRow.AutoSize = true;
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathRow.Width = W; pathRow.Margin = new Padding(0, 0, 0, S(8));
            pathBox.ReadOnly = true; pathBox.Dock = DockStyle.Fill;
            browseBtn.Text = "Browse..."; browseBtn.AutoSize = true; browseBtn.MinimumSize = new Size(S(80), 0);
            browseBtn.Click += (s, e) => Browse();
            pathRow.Controls.Add(pathBox, 0, 0); pathRow.Controls.Add(browseBtn, 1, 0);

            preview.Size = new Size(W, S(220)); preview.BorderStyle = BorderStyle.FixedSingle;
            preview.SizeMode = PictureBoxSizeMode.Zoom; preview.BackColor = Color.Black;
            preview.Margin = new Padding(0, 0, 0, S(8));

            fitBox.AutoSize = true; fitBox.MaximumSize = new Size(W, 0); fitBox.Checked = true;
            fitBox.Text = "Fit image to the screen size (keeps proportions, black background)";
            fitBox.Margin = new Padding(0, 0, 0, S(8));

            var btnRow = new FlowLayoutPanel();
            btnRow.AutoSize = true; btnRow.WrapContents = false; btnRow.Margin = new Padding(0, 0, 0, S(8));
            applyBtn.Text = "Apply logo"; applyBtn.AutoSize = true; applyBtn.MinimumSize = new Size(S(120), S(32));
            applyBtn.Click += (s, e) => Apply();
            restoreBtn.Text = "Restore default logo"; restoreBtn.AutoSize = true; restoreBtn.MinimumSize = new Size(S(160), S(32));
            restoreBtn.Click += (s, e) => Restore();
            btnRow.Controls.Add(applyBtn); btnRow.Controls.Add(restoreBtn);

            logBox.Size = new Size(W, S(110)); logBox.Multiline = true; logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical; logBox.BackColor = SystemColors.Window; logBox.Margin = new Padding(0);

            root.Controls.Add(statusLbl); root.Controls.Add(pathRow); root.Controls.Add(preview);
            root.Controls.Add(fitBox); root.Controls.Add(btnRow); root.Controls.Add(logBox);
            Controls.Add(root);
            applyBtn.Enabled = false;
            Load += (s, e) => Init();
        }

        void Log(string m) { logBox.AppendText(m + "\r\n"); }

        void Init()
        {
            try
            {
                Native.Init(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AIToolAPI.dll"));
                RefreshInfo();
            }
            catch (Exception ex)
            {
                statusLbl.Text = "Startup problem: " + ex.Message;
                restoreBtn.Enabled = false;
            }
        }

        void RefreshInfo()
        {
            info = Native.GetInfo();
            if (!info.Ok)
            {
                statusLbl.Text = "Could not read the BIOS logo setting (unsupported BIOS or not running as administrator).";
                restoreBtn.Enabled = false; applyBtn.Enabled = false;
                return;
            }
            statusLbl.Text = "Custom boot logo: " + (info.Enabled ? "ON" : "off (default Lenovo logo)") +
                "     Screen size: " + info.Width + " x " + info.Height;
            restoreBtn.Enabled = true;
            applyBtn.Enabled = pathBox.Text.Length > 0;
        }

        void Browse()
        {
            using (var d = new OpenFileDialog())
            {
                d.Filter = "Images (*.png;*.bmp;*.jpg;*.jpeg)|*.png;*.bmp;*.jpg;*.jpeg";
                if (d.ShowDialog() != DialogResult.OK) return;
                try
                {
                    using (var fs = new FileStream(d.FileName, FileMode.Open, FileAccess.Read))
                    using (var img = Image.FromStream(fs))
                    {
                        pathBox.Text = d.FileName;
                        preview.Image = new Bitmap(img);
                        Log("Selected " + Path.GetFileName(d.FileName) + " (" + img.Width + "x" + img.Height + ")");
                    }
                    applyBtn.Enabled = info != null && info.Ok;
                }
                catch (Exception ex) { MessageBox.Show("Not a valid image: " + ex.Message); }
            }
        }

        static string ExtFor(Image img)
        {
            if (img.RawFormat.Equals(ImageFormat.Png)) return ".png";
            if (img.RawFormat.Equals(ImageFormat.Bmp)) return ".bmp";
            if (img.RawFormat.Equals(ImageFormat.Jpeg)) return ".jpg";
            return null;
        }

        void Apply()
        {
            string tmp = null, esp = null;
            try
            {
                info = Native.GetInfo();
                if (!info.Ok) throw new Exception("Cannot read BIOS logo info.");
                string src = pathBox.Text, ext;
                using (var fs = new FileStream(src, FileMode.Open, FileAccess.Read))
                using (var img = Image.FromStream(fs))
                {
                    ext = ExtFor(img);
                    bool fit = fitBox.Checked;
                    if (fit || ext == null)
                    {
                        tmp = Path.Combine(Path.GetTempPath(), "bootlogo_" + Guid.NewGuid().ToString("N") + ".png");
                        using (var canvas = new Bitmap(info.Width, info.Height, PixelFormat.Format24bppRgb))
                        using (var g = Graphics.FromImage(canvas))
                        {
                            g.Clear(Color.Black);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            double scale = Math.Min((double)info.Width / img.Width, (double)info.Height / img.Height);
                            int w = (int)Math.Round(img.Width * scale), h = (int)Math.Round(img.Height * scale);
                            g.DrawImage(img, (info.Width - w) / 2, (info.Height - h) / 2, w, h);
                            canvas.Save(tmp, ImageFormat.Png);
                        }
                        src = tmp; ext = ".png";
                    }
                    else if (img.Width > info.Width || img.Height > info.Height)
                    {
                        throw new Exception("Image is larger than the screen (" + info.Width + "x" + info.Height + "). Tick 'Fit image to the screen size'.");
                    }
                }

                if (MessageBox.Show("This writes the boot logo to your BIOS settings. Keep the laptop plugged in.\r\n\r\nContinue?",
                    "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

                Cursor = Cursors.WaitCursor;
                if (!Native.SetEnabled(true)) throw new Exception("BIOS refused to enable the custom logo.");
                esp = Esp.Mount();
                string dir = esp + ":\\EFI\\Lenovo\\Logo";
                if (Directory.Exists(dir)) { foreach (var f in Directory.GetFiles(dir)) File.Delete(f); }
                else Directory.CreateDirectory(dir);
                string dest = Path.Combine(dir, "mylogo_" + info.Width + "x" + info.Height + ext);
                File.Copy(src, dest, true);
                Log("Copied logo to the boot partition.");
                if (!Native.SetCheck(dest)) throw new Exception("BIOS check step failed.");
                Log("Logo registered with the BIOS.");
                RefreshInfo();
                if (info.Enabled)
                    MessageBox.Show("Done. Shut down completely (hold Shift while clicking Shut down) and power on to see the new logo.",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    Log("Warning: the BIOS flag reads off after applying.");
            }
            catch (Exception ex) { Log("ERROR: " + ex.Message); MessageBox.Show(ex.Message, "Failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally
            {
                if (esp != null) Esp.Unmount(esp);
                if (tmp != null) try { File.Delete(tmp); } catch { }
                Cursor = Cursors.Default;
            }
        }

        void Restore()
        {
            if (MessageBox.Show("Restore the default Lenovo boot logo?", "Confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string esp = null;
            try
            {
                Cursor = Cursors.WaitCursor;
                esp = Esp.Mount();
                string dir = esp + ":\\EFI\\Lenovo\\Logo";
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                if (!Native.SetEnabled(false)) throw new Exception("BIOS refused to disable the custom logo.");
                Log("Default logo restored.");
                RefreshInfo();
            }
            catch (Exception ex) { Log("ERROR: " + ex.Message); MessageBox.Show(ex.Message, "Failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { if (esp != null) Esp.Unmount(esp); Cursor = Cursors.Default; }
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
