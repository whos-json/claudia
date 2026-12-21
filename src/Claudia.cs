using System.Drawing.Drawing2D;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

partial class Switcher : Form
{
    static string Loaded(string payload)
    {
        object rows;
        if (!Parse(payload).TryGetValue("data", out rows) || !(rows is System.Collections.ArrayList))
            return "";
        foreach (object row in (System.Collections.ArrayList)rows)
        {
            var item = row as Dictionary<string, object>;
            object status, id;
            if (item == null || !item.TryGetValue("id", out id) || !(id is string) || !item.TryGetValue("status", out status))
                continue;
            var map = status as Dictionary<string, object>;
            object value;
            if (map != null && map.TryGetValue("value", out value) && (string)value == "loaded")
                return (string)id;
        }

        return "";
    }

    static string Probe(Uri u)
    {
        try
        {
            var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(new Uri(u, "/v1/models"));
            req.Proxy = null;
            req.AllowAutoRedirect = false;
            req.Timeout = 1500;
            req.ReadWriteTimeout = 1500;
            using (var res = (System.Net.HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(res.GetResponseStream()))
            {
                if (res.StatusCode != System.Net.HttpStatusCode.OK)
                    return "";
                char[] buffer = new char[65537];
                int count = reader.ReadBlock(buffer, 0, buffer.Length);
                return count >= buffer.Length ? "" : Loaded(new string (buffer, 0, count));
            }
        }
        catch
        {
            return "";
        }
    }

    static void RequireClosed()
    {
        using (var check = Desktop())
        {
            if (check != null || File.Exists(Path.Combine(local, "lockfile")) || File.Exists(Path.Combine(cloud, "lockfile")))
                throw new Exception("Claude Desktop is still in use. Quit Claude from the system tray and retry.");
        }
    }

    // A launcher failure can be rolled back only while both profiles are closed.
    static void Commit(string path, string bak, string before, string target, Action guard, Action launch)
    {
        guard();
        UpdateFile(path, bak, before, target);
        try
        {
            guard();
            launch();
        }
        catch
        {
            guard();
            UpdateFile(path, bak, target, before);
            throw new Exception("Launch failed. Restored your original mode.");
        }
    }

    string model = "";
    static string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static string local = Path.Combine(root, "Claude-3p"), cloud = Path.Combine(root, @"Claude-Data\claude_pzs8sxrjxfjjc");
    static string file = Path.Combine(local, "claude_desktop_config.json");
    static string library = Path.Combine(local, "configLibrary");
    static string backup = Path.Combine(root, "Claudia", "previous.json");
    static JavaScriptSerializer json = new JavaScriptSerializer();
    static Dictionary<string, object> Parse(string s)
    {
        return json.Deserialize<Dictionary<string, object>>(s);
    }

    static string Mode(string s)
    {
        var obj = Parse(s);
        string m = obj.ContainsKey("deploymentMode") ? obj["deploymentMode"] as string : null;
        if (m != "1p" && m != "3p")
            throw new Exception("Unrecognized Claude profile setting. Open Claude Setup first.");
        return m;
    }

    static Uri Server()
    {
        string id = (string)Parse(File.ReadAllText(Path.Combine(library, "_meta.json")))["appliedId"];
        var cfg = Parse(File.ReadAllText(Path.Combine(library, Guid.Parse(id).ToString() + ".json")));
        Uri u = new Uri((string)cfg["inferenceGatewayBaseUrl"]);
        if ((string)cfg["inferenceProvider"] != "gateway" || !u.IsLoopback || u.Host != "127.0.0.1" || u.Scheme != "http" || u.AbsolutePath != "/" || u.UserInfo != "" || u.Query != "" || u.Fragment != "")
            throw new Exception("Expected a local HTTP gateway on 127.0.0.1. Check Claude Setup.");
        return u;
    }

    static string Change(string s, string target)
    {
        var re = new Regex(@"(""deploymentMode""\s*:\s*"")[13]p""");
        if (re.Matches(s).Count != 1)
            throw new Exception("Ambiguous profile setting.");
        string next = re.Replace(s, m => m.Groups[1].Value + target + "\"");
        if (Mode(next) != target)
            throw new Exception("Invalid profile setting.");
        return next;
    }

    static void UpdateFile(string path, string bak, string before, string target)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new Exception("Linked profile files are unsupported.");
        string s = File.ReadAllText(path);
        if (Mode(s) != before)
            throw new Exception("Profile changed. Try again.");
        string next = Change(s, target);
        Directory.CreateDirectory(Path.GetDirectoryName(bak));
        string tmp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(tmp, next, new UTF8Encoding(false));
            if (File.ReadAllText(path) != s)
                throw new Exception("Claude changed its settings. Try again.");
            File.Replace(tmp, path, bak);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }

    static readonly int currentSession = Process.GetCurrentProcess().SessionId;

    static Process Desktop()
    {
        Process found = null;
        foreach (var p in Process.GetProcessesByName("Claude"))
        {
            try
            {
                if (p.SessionId == currentSession && p.MainModule.FileName.IndexOf(@"\WindowsApps\Claude_", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (found == null || p.StartTime < found.StartTime)
                    {
                        if (found != null)
                            found.Dispose();
                        found = p;
                        continue;
                    }
                }
            }
            catch
            {
            }

            p.Dispose();
        }

        return found;
    }

    static string Active(Process p)
    {
        if (p == null)
            return "closed";
        bool l = File.Exists(Path.Combine(local, "lockfile")), c = File.Exists(Path.Combine(cloud, "lockfile"));
        if (l != c)
            return l ? "3p" : "1p";
        return "?";
    }

    static DateTime stamp;
    static string auth = "";
    static string Account(DateTime started)
    {
        string log = Path.Combine(root, @"Claude\logs\main.log");
        var t = File.GetLastWriteTimeUtc(log);
        if (!File.Exists(log))
            return "Sign-in unconfirmed";
        if (t == stamp && t >= started.ToUniversalTime())
            return auth;
        string last = "Sign-in unconfirmed";
        using (var f = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var reader = new StreamReader(f))
        {
            if (f.Length > 524288)
                f.Seek(-524288, SeekOrigin.End);
            string minimum = started.AddSeconds(-3).ToString("yyyy-MM-dd HH:mm:ss");
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length < 20 || String.CompareOrdinal(line.Substring(0, 19), minimum) < 0)
                    continue;
                if (line.Contains("Starting app {"))
                    last = "Sign-in unconfirmed";
                if (line.Contains("claude.ai account active and logged in"))
                    last = "Signed in at last check";
                if (Regex.IsMatch(line, @"(logged out|signed out|not logged in)", RegexOptions.IgnoreCase))
                    last = "Check sign-in in Claude";
            }
        }

        stamp = t;
        return auth = last;
    }

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h, int n);
    static void Launch()
    {
        Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), @"shell:AppsFolder\Claude_pzs8sxrjxfjjc!Claude");
    }

    Label title, detail, hint;
    Button go;
    Timer timer = new Timer();
    bool busy = false;
    string mode, active;
    static Color C(string hex)
    {
        return ColorTranslator.FromHtml("#" + hex);
    }

    static Color ink = C("FFF5FF"), muted = C("CCB8DD"), green = C("70E8BC"), blue = C("FE9AA8");
    static GraphicsPath Round(Rectangle r, int d)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Box(Graphics g, int x, int y, int w, int h, Color a, Color b, int d)
    {
        var r = new Rectangle(x, y, w, h);
        using (var p = Round(r, d))
        using (var brush = new LinearGradientBrush(r, a, b, 25f))
        using (var edge = new Pen(Color.FromArgb(28, 255, 255, 255)))
        {
            g.FillPath(brush, p);
            g.DrawPath(edge, p);
        }
    }

    static void Txt(Graphics g, string str, int x, int y, int w, int h, float size, Color color, bool bold, bool center)
    {
        using (var f = new Font(bold ? "Segoe UI Variable Text Semibold" : "Segoe UI Variable Text", size, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(color))
        using (var fmt = new StringFormat())
        {
            fmt.LineAlignment = StringAlignment.Center;
            fmt.Alignment = center ? StringAlignment.Center : StringAlignment.Near;
            fmt.Trimming = StringTrimming.EllipsisCharacter;
            g.DrawString(str, f, b, new RectangleF(x, y, w, h), fmt);
        }
    }

    class Chip : Button
    {
        public int kind;
        public bool hover;
        public Chip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Smooth(e.Graphics, ClientSize, DrawSurface);
        }

        void DrawSurface(Graphics g)
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var background = new LinearGradientBrush(new Rectangle(-Left, -Top, Parent.ClientSize.Width, Parent.ClientSize.Height), C("32213C"), C("191626"), 55f))
                g.FillRectangle(background, -1, -1, Width + 2, Height + 2);
            bool hot = hover && Enabled;
            Color fill = Color.FromArgb(hot ? 26 : 0, 255, 255, 255);
            if (kind == 1)
                Box(g, 1, 1, Width - 3, Height - 3, Enabled ? C(hot ? "FFCA88" : "FFA887") : C("715782"), Enabled ? C(hot ? "FF89B4" : "FF809E") : C("604071"), 18);
            else if (hot)
                Box(g, 1, 1, Width - 3, Height - 3, fill, fill, 16);
            if (kind == 1)
                Txt(g, Text, 0, -1, Width, Height, 16, Enabled ? C("28142B") : ink, true, true);
            else
                using (var pen = new Pen(ink, 1.4f))
                {
                    int x = Width / 2, y = Height / 2;
                    if (kind == 2)
                        g.DrawLine(pen, x - 5, y, x + 5, y);
                    else
                    {
                        g.DrawLine(pen, x - 4, y - 4, x + 4, y + 4);
                        g.DrawLine(pen, x - 4, y + 4, x + 4, y - 4);
                    }
                }

            if (Focused && ShowFocusCues)
                g.DrawRectangle(Pens.White, 4, 4, Width - 9, Height - 9);
        }
    }

    Chip Add(int kind, string text, int x, int y, int w, int h)
    {
        var b = new Chip
        {
            kind = kind,
            Text = text,
            Bounds = new Rectangle(x, y, w, h),
            BackColor = C("21162E")
        };
        Controls.Add(b);
        return b;
    }

    string gateway = "";
    bool ready = false, checking = false, demo = false;
    const string NormalHint = "Claudia quits Claude Desktop before opening the other profile. Your local server stays running.";
    protected override void OnPaint(PaintEventArgs e)
    {
        Smooth(e.Graphics, ClientSize, DrawSurface);
    }

    void DrawSurface(Graphics g)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        using (var bg = new LinearGradientBrush(ClientRectangle, C("32213C"), C("191626"), 55f))
            g.FillRectangle(bg, ClientRectangle);
        using (var pen = new Pen(blue, 2.6f))
        {
            g.DrawArc(pen, 23, 20, 20, 20, 12, 150);
            g.DrawArc(pen, 23, 20, 20, 20, 192, 150);
            g.DrawLine(pen, 29, 30, 37, 30);
        }

        Txt(g, "Claudia", 51, 13, 155, 32, 15, ink, true, false);
        bool loc = title.Text == "Local model", on = title.Text == "Online account";
        string context = active == "closed" ? "Next launch" : on || loc ? "Claude Desktop" : "Status";
        Txt(g, context, 24, 63, 385, 21, 13, muted, false, false);
        Txt(g, title.Text, 21, 84, 397, 43, 29, ink, true, false);
        Color dot = active == "closed" || (!loc && !on) ? muted : (loc && !ready) || (on && !detail.Text.Contains("Signed in")) ? blue : green;
        using (var brush = new SolidBrush(dot))
            g.FillEllipse(brush, 27, 142, 8, 8);
        string sub = loc ? (ready ? "Loaded alias  ·  " + model : "Local model unavailable") : detail.Text.Replace("Claude.ai   /   ", "");
        if (active == "closed")
            sub = "Claude Desktop is closed";
        if (busy)
            sub = "Switching profiles…";
        Txt(g, sub, 42, 130, 376, 32, 14, muted, false, false);
        if (busy)
            Txt(g, hint.Text, 22, 174, 395, 84, 14, ink, false, true);
        else
            Txt(g, go.Enabled ? (active == "closed" ? "Opens Claude Desktop" : "Restarts Claude Desktop") : hint.Text, 15, 228, 410, 36, 12, muted, false, true);
    }

    [DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr h, int msg, int w, int l);
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Y < 80 && e.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 161, 2, 0);
        }
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = 2;
        DwmSetWindowAttribute(Handle, 33, ref round, 4);
    }

    static void Smooth(Graphics output, Size size, Action<Graphics> draw)
    {
        using (var image = new Bitmap(size.Width * 3, size.Height * 3))
        {
            using (var canvas = Graphics.FromImage(image))
            {
                canvas.ScaleTransform(3, 3);
                canvas.SmoothingMode = SmoothingMode.HighQuality;
                canvas.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                draw(canvas);
            }

            output.InterpolationMode = InterpolationMode.HighQualityBicubic;
            output.PixelOffsetMode = PixelOffsetMode.HighQuality;
            output.DrawImage(image, new Rectangle(0, 0, size.Width, size.Height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
        }
    }

    public Switcher()
    {
        Text = "Claudia";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(440, 272);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = C("21162E");
        FormBorderStyle = FormBorderStyle.None;
        title = new Label();
        detail = new Label();
        hint = new Label();
        go = Add(1, "Checking profile", 24, 176, 392, 50);
        go.Enabled = false;
        go.Click += async delegate
        {
            await Switch();
        };
        var min = Add(2, "Minimize", 335, 11, 38, 36);
        min.AccessibleName = "Minimize";
        min.Click += delegate
        {
            WindowState = FormWindowState.Minimized;
        };
        var close = Add(3, "Close", 383, 11, 38, 36);
        close.AccessibleName = "Close";
        close.Click += delegate
        {
            Close();
        };
        hint.TextChanged += delegate
        {
            Invalidate(true);
        };
        timer.Interval = 4500;
        timer.Tick += async delegate
        {
            await RefreshState();
        };
        Shown += async delegate
        {
            if (demo)
                return;
            await RefreshState();
            timer.Start();
        };
        FormClosing += (s, e) =>
        {
            if (busy && e.CloseReason == CloseReason.UserClosing)
                e.Cancel = true;
        };
    }

    async Task RefreshState()
    {
        if (busy || checking || IsDisposed)
            return;
        checking = true;
        try
        {
            mode = Mode(File.ReadAllText(file));
            Uri u = Server();
            gateway = u.Authority;
            model = await Task.Run(() => Probe(u));
            if (IsDisposed || busy)
                return;
            using (var p = Desktop())
            {
                active = Active(p);
                string show = active == "closed" ? mode : active;
                bool loc = show == "3p";
                title.Text = show == "?" ? "Checking profile" : loc ? "Local model" : "Online account";
                detail.Text = show == "?" ? "Waiting for Claude Desktop" : loc ? (model == "" ? "Local gateway   /   " + u.Authority : "Model alias   /   " + model) : active == "closed" ? "Claude.ai   /   Account status unavailable" : "Claude.ai   /   " + Account(p.StartTime);
                go.Enabled = (active == "closed" && !File.Exists(Path.Combine(local, "lockfile")) && !File.Exists(Path.Combine(cloud, "lockfile"))) || active == mode;
                AccessibleDescription = title.Text + " " + detail.Text;
                go.Text = go.Enabled ? (loc ? "Switch to online account" : "Switch to local model") : "Waiting for Claude";
                hint.Text = go.Enabled ? (active == "closed" ? "Claude Desktop will open with the selected profile." : NormalHint) : "If this persists, quit Claude Desktop from the system tray.";
            }

            bool up = model != "";
            if (!busy)
            {
                ready = up;
                if (!up && mode == "1p" && go.Enabled)
                {
                    go.Enabled = false;
                    go.Text = "Local model unavailable";
                    hint.Text = "Waiting for a connection to " + gateway + ".";
                }
            }
        }
        catch
        {
            ready = false;
            gateway = "";
            go.Enabled = false;
            title.Text = "Profile unavailable";
            detail.Text = "Check the local gateway in Claude Setup.";
            go.Text = "Switch unavailable";
            hint.Text = "Expected a saved 127.0.0.1 gateway and a recognized Claude Desktop profile.";
        }
        finally
        {
            checking = false;
            if (!IsDisposed)
                Invalidate(true);
        }
    }

    // Activate the existing single-instance app while its current profile is still selected.
    // Refresh MainWindowHandle on each poll because Process caches the initial zero handle.
    static async Task<IntPtr> RestoreWindow(Func<bool> exited, Func<IntPtr> window,
        Action activate, Func<Task> pause)
    {
        if (exited()) return IntPtr.Zero;
        IntPtr handle = window();
        if (handle != IntPtr.Zero || exited()) return handle;
        activate();
        for (int i = 0; i < 40 && !exited(); i++)
        {
            await pause();
            if (exited()) break;
            handle = window();
            if (handle != IntPtr.Zero) return handle;
        }
        return IntPtr.Zero;
    }

    async Task StopDesktop(Process process)
    {
        int pid = process.Id;
        hint.Text = "Closing Claude Desktop…";
        IntPtr handle = await RestoreWindow(
            () => process.HasExited,
            () => { process.Refresh(); return process.MainWindowHandle; },
            () => {
                hint.Text = "Restoring Claude Desktop from the tray to close it…";
                Launch();
            },
            () => Task.Delay(250));
        if (handle != IntPtr.Zero && !process.HasExited)
        {
            hint.Text = "Closing Claude Desktop. Finish any open confirmation in Claude.";
            ShowWindow(handle, 9);
            SetForegroundWindow(handle);
            await Task.Delay(450);
            if (!process.HasExited)
                await Task.Run(() => ExitDesktop(pid));
        }

        for (int i = 0; i < 40; i++)
        {
            using (var remaining = Desktop())
            {
                if (remaining == null && !File.Exists(Path.Combine(local, "lockfile"))
                        && !File.Exists(Path.Combine(cloud, "lockfile")))
                    return;
            }
            if (i == 6 || handle == IntPtr.Zero)
                hint.Text = "Claude is still open. Choose File → Exit or Quit from its tray menu.";
            await Task.Delay(500);
        }
        RequireClosed();
    }


    async Task Switch()
    {
        if (busy || !go.Enabled)
            return;
        busy = true;
        go.Visible = false;
        hint.Text = "Confirm the switch to continue.";
        go.Enabled = false;
        timer.Stop();
        Invalidate(true);
        string before = mode, target = before == "3p" ? "1p" : "3p";
        try
        {
            if (MessageBox.Show(this, "Switch to " + (target == "1p" ? "Claude.ai? New prompts will go to your online account." : "the local gateway at " + Server().Authority + "?") + "\n\nSave any work first. Claude Desktop will reopen and running tasks may be interrupted.", "Switch profile", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
                return;
            if (target == "3p" && await Task.Run(() => Probe(Server())) == "")
                throw new Exception("No loaded Basalt model detected. Claude was left open.");
            if (Mode(File.ReadAllText(file)) != before || Server().Authority != gateway)
                throw new Exception("Claude settings changed. Please retry.");
            using (var p = Desktop())
            {
                if (p != null)
                {
                    if (active == "closed" || Active(p) != before)
                        throw new Exception("Claude is changing profiles. Please retry.");
                    await StopDesktop(p);
                }
            }

            RequireClosed();
            if (Server().Authority != gateway)
                throw new Exception("Gateway changed. Please retry.");
            if (target == "3p" && await Task.Run(() => Probe(Server())) == "")
                throw new Exception("Local model became unavailable. No settings changed.");
            hint.Text = "Opening Claude Desktop and checking the profile...";
            Commit(file, backup, before, target, RequireClosed, Launch);
            for (int i = 0; i < 40; i++)
            {
                await Task.Delay(500);
                using (var p = Desktop())
                {
                    if (Active(p) == target && Mode(File.ReadAllText(file)) == target)
                        return;
                }
            }

            throw new Exception("Saved the new preference but could not confirm startup. Open Claude Desktop and verify the mode before chatting.");
        }
        catch (Exception e)
        {
            MessageBox.Show(this, e.Message, "Claudia");
        }
        finally
        {
            busy = false;
            go.Visible = true;
            BeginInvoke(new Action(async delegate
            {
                await RefreshState();
                timer.Start();
            }));
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
#if TESTBUILD
        Tests(args[0]);
        return;

#else
        using (var mutex = new System.Threading.Mutex(false, "Local\\ClaudiaProfileSwitch"))
        {
            try
            {
                if (!mutex.WaitOne(0))
                    return;
            }
            catch (System.Threading.AbandonedMutexException)
            {
            }

            Application.Run(new Switcher());
        }
#endif
    }
}
