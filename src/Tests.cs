using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

partial class Switcher
{
    static void Assert(bool ok, string test)
    {
        if (!ok)
            throw new Exception("FAILED " + test);
        Console.WriteLine("PASS " + test);
    }

    static void Tests(string dir)
    {
        int activations = 0, polls = 0;
        Func<System.Threading.Tasks.Task> tick = () => System.Threading.Tasks.Task.FromResult(true);
        var visible = RestoreWindow(() => false, () => new IntPtr(17), () => activations++, tick).Result;
        Assert(visible.ToInt32() == 17 && activations == 0, "visible Desktop exits without activation");
        var tray = RestoreWindow(() => false, () => ++polls < 4 ? IntPtr.Zero : new IntPtr(18),
            () => activations++, tick).Result;
        Assert(tray.ToInt32() == 18 && activations == 1, "tray Desktop reactivated once and window rediscovered");
        var closed = RestoreWindow(() => true, () => IntPtr.Zero, () => activations++, tick).Result;
        Assert(closed == IntPtr.Zero && activations == 1, "already exited Desktop stays closed");
        polls = 0;
        var stuck = RestoreWindow(() => false, () => { polls++; return IntPtr.Zero; },
            () => activations++, tick).Result;
        Assert(stuck == IntPtr.Zero && activations == 2 && polls == 41, "hidden window has bounded retries");

        Directory.CreateDirectory(dir);
        string test = Path.Combine(dir, "test.json"), bak = Path.Combine(dir, "previous.json");
        string sample = "{\"deploymentMode\": \"3p\",\"preferences\":{\"sample\":true}}";
        File.WriteAllText(test, sample);
        bool started = false;
        Commit(test, bak, "3p", "1p", delegate
        {
        }, delegate
        {
            started = Mode(File.ReadAllText(test)) == "1p";
        });
        Assert(started && File.ReadAllText(bak) == sample, "local to online with backup before launch");
        UpdateFile(test, bak, "1p", "3p");
        Assert(File.ReadAllText(test) == sample, "online to local preserves preferences");
        try
        {
            Commit(test, bak, "3p", "1p", delegate
            {
                throw new IOException();
            }, delegate
            {
                started = false;
            });
        }
        catch (IOException)
        {
        }

        Assert(started && File.ReadAllText(test) == sample, "running instance blocks write and launch");
        try
        {
            Commit(test, bak, "3p", "1p", delegate
            {
            }, delegate
            {
                throw new IOException();
            });
        }
        catch (Exception)
        {
        }

        Assert(File.ReadAllText(test) == sample, "launch failure rollback");
        int rejected = 0;
        foreach (var bad in new[]
        {
            sample.Replace("3p", "1p"),
            "{}",
            "{bad",
            sample.Replace("3p", "4p"),
            sample.Replace("preferences", "deploymentMode")
        }

        )
        {
            File.WriteAllText(test, bad);
            try
            {
                UpdateFile(test, bak, "3p", "1p");
            }
            catch
            {
                rejected++;
            }

            if (File.ReadAllText(test) != bad)
                throw new Exception();
        }

        Assert(rejected == 5, "five stale or invalid settings blocked");
        string payload = "{\"data\":[{\"id\":\"claude-sonnet-4-6\",\"status\":{\"value\":\"loaded\"}}]}";
        Assert(Loaded(payload) == "claude-sonnet-4-6", "Basalt model detection");
        Assert(Loaded(payload.Replace("loaded", "offline")) == "" && Loaded("{}") == "", "offline and empty model lists");
        // Render deterministic examples without accessing private profiles.
        using (var ui = new Switcher())
        {
            ui.StartPosition = FormStartPosition.Manual;
            ui.Location = new Point(-20000, -20000);
            ui.ShowInTaskbar = false;
            ui.demo = true;
            ui.Show();
            foreach (var m in new[]
            {
                "3p",
                "1p"
            }

            )
            {
                bool loc = m == "3p";
                ui.mode = ui.active = m;
                ui.gateway = "127.0.0.1:8080";
                ui.model = "claude-sonnet-4-6";
                ui.ready = true;
                ui.title.Text = loc ? "Local model" : "Online account";
                ui.detail.Text = loc ? "Model alias   /   " + ui.model : "Claude.ai   /   Signed in at last check";
                ui.go.Enabled = true;
                ui.go.Text = loc ? "Switch to online account" : "Switch to local model";
                ui.hint.Text = NormalHint;
                using (var bmp = new Bitmap(ui.Width, ui.Height))
                {
                    ui.DrawToBitmap(bmp, new Rectangle(0, 0, ui.Width, ui.Height));
                    bmp.Save(Path.Combine(dir, loc ? "local.png" : "online.png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
        }

        Assert(File.Exists(Path.Combine(dir, "online.png")), "render both profile screens");
    }
}
