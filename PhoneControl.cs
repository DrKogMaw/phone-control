using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Phone Control")]
[assembly: AssemblyProduct("Phone Control")]
[assembly: AssemblyDescription("Control your paired Android phone over the local network.")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace LocalPhoneControl
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Controller());
        }
    }

    internal static class AndroidTools
    {
        internal static readonly string Folder = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "tools", "scrcpy-win64-v5.0.1");

        internal static string Endpoint(string value)
        {
            // Android shows a numeric address and a port. Accept bracketed IPv6 too.
            var match = Regex.Match(value.Trim(), @"^(?:\[([a-fA-F0-9:%]+)\]|([0-9]+(?:\.[0-9]+){3})):([0-9]{1,5})$");
            IPAddress address;
            int port;
            if (!match.Success || !IPAddress.TryParse(match.Groups[1].Value + match.Groups[2].Value, out address)
                || !int.TryParse(match.Groups[3].Value, out port) || port == 0 || port > 65535)
                throw new ArgumentException("Enter the IP address and port shown on your phone, such as 192.168.1.24:37123.");
            return (address.AddressFamily == AddressFamily.InterNetworkV6 ? "[" + address + "]" : address.ToString()) + ":" + port;
        }

        internal static ProcessStartInfo Command(string name, string arguments)
        {
            var path = Path.Combine(Folder, name + ".exe");
            if (!File.Exists(path))
                throw new FileNotFoundException("The Android tools are missing. Keep the tools folder next to Phone Control.exe.");
            var info = new ProcessStartInfo(path, arguments) {
                WorkingDirectory = Folder, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardError = true, RedirectStandardOutput = true
            };
            info.EnvironmentVariables["ADB"] = Path.Combine(Folder, "adb.exe");
            return info;
        }

        internal static async Task<string> Adb(string arguments, string input = null)
        {
            var info = Command("adb", arguments);
            info.RedirectStandardInput = input != null;
            using (var p = Process.Start(info))
            {
                var output = p.StandardOutput.ReadToEndAsync();
                var errors = p.StandardError.ReadToEndAsync();
                if (input != null)
                {
                    p.StandardInput.WriteLine(input);
                    p.StandardInput.Close();
                }
                if (!await Task.Run(() => p.WaitForExit(18000)))
                {
                    try { p.Kill(); } catch (InvalidOperationException) { }
                    throw new TimeoutException("Phone did not respond. Check the network and read the current address from Wireless debugging.");
                }
                string result = (await output + "\n" + await errors).Trim();
                if (p.ExitCode != 0)
                    throw new InvalidOperationException(input != null ? "Pairing failed. Open a fresh pairing code on your phone and try again." : Detail(result));
                return result;
            }
        }

        internal static string Detail(string output)
        {
            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = lines.Length - 1; i >= 0; i--)
                if (lines[i].IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0) return lines[i];
            return lines.Length == 0 ? "Check Wireless debugging and try again." : lines[lines.Length - 1];
        }
    }

    internal sealed class Controller : Form
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr window, int command);

        private readonly Color ink = Color.FromArgb(25, 44, 48), accent = Color.FromArgb(0, 100, 95);
        private readonly TextBox pairing = new TextBox(), code = new TextBox(), address = new TextBox();
        private readonly Button pair = new Button(), open = new Button(), stop = new Button();
        private readonly Label status = new Label();
        private readonly CheckBox lowDelay = new CheckBox { Text = "Low-delay video (reduced resolution)", AutoSize = true, Checked = true };
        private readonly TabControl tabs = new TabControl();
        private Process mirror;
        private bool busy, closing, stopping;

        internal Controller()
        {
            Text = "Phone Control";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 10);
            ForeColor = ink;
            BackColor = Color.FromArgb(244, 247, 246);
            ClientSize = new Size(580, 565);
            MinimumSize = new Size(525, 555);
            StartPosition = FormStartPosition.CenterScreen;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24),
                ColumnCount = 1, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            Controls.Add(layout);
            var title = new Label { Text = "Phone Control", AutoSize = true, Font = new Font(Font.FontFamily, 24, FontStyle.Bold) };
            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(new Label { Text = "Control your Android phone over the local network.", AutoSize = true,
                Margin = new Padding(4, 2, 0, 18) }, 0, 1);
            tabs.Dock = DockStyle.Fill;
            tabs.Padding = new Point(16, 6);
            layout.Controls.Add(tabs, 0, 2);
            var first = Page("Pair phone");
            Note(first, "On your phone, open Developer options → Wireless debugging. Turn it on and tap “Pair device with pairing code”.");
            Field(first, "Pairing IP address and port", pairing);
            Field(first, "Six-digit pairing code", code);
            code.UseSystemPasswordChar = true;
            code.MaxLength = 6;
            Action(first, pair, "Pair phone", PairClick);
            var next = Page("Control phone");
            Note(next, "On the main Wireless debugging screen, find “IP address & port”. Enter it below to open the phone screen.");
            Field(next, "Connection IP address and port", address);
            next.Controls.Add(lowDelay);
            Action(next, open, "Open phone screen", OpenClick);
            Action(next, stop, "End session", delegate { StopMirror(); });
            stop.Visible = false;
            Note(next, "Click to tap, drag to swipe, or type with your keyboard. Right-click for Back and middle-click for Home.");
            Note(next, "Clipboard: copy text on the phone, then press Ctrl+V in a Windows app.");
            status.Dock = DockStyle.Fill;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.AccessibleName = "Connection status";
            status.Text = "Ready to pair. Already paired? Choose Control phone.";
            layout.Controls.Add(status, 0, 3);
            tabs.SelectedIndexChanged += delegate { AcceptButton = tabs.SelectedIndex == 0 ? pair : open; };
            AcceptButton = pair;
            Shown += FindConnectedPhone;
            FormClosing += delegate(object sender, FormClosingEventArgs e) {
                if (!busy) return;
                e.Cancel = true;
                closing = true;
                SetStatus("Ending the session…");
                StopMirror();
            };
        }

        private async void FindConnectedPhone(object sender, EventArgs e)
        {
            try
            {
                string devices = await AndroidTools.Adb("devices");
                if (IsDisposed || busy || pairing.TextLength != 0 || code.TextLength != 0 || address.TextLength != 0) return;
                string found = null;
                foreach (Match row in Regex.Matches(devices, @"(?m)^(\S+)[ \t]+device[ \t]*\r?$"))
                {
                    string endpoint;
                    try { endpoint = AndroidTools.Endpoint(row.Groups[1].Value); }
                    catch (ArgumentException) { continue; }
                    if (found != null && endpoint != found) return;
                    found = endpoint;
                }
                if (found == null) return;
                address.Text = found;
                tabs.SelectedIndex = 1;
                SetStatus("Found your connected phone. Choose Open phone screen.");
                open.Focus();
            }
            catch (Exception) { /* Manual entry remains available when ADB discovery is unavailable. */ }
        }

        private static bool ShowExistingMirror(string target)
        {
            bool found = false;
            foreach (var process in Process.GetProcessesByName("scrcpy"))
            {
                using (process)
                {
                    if (found || process.MainWindowTitle != "Phone Control - " + target) continue;
                    var window = process.MainWindowHandle;
                    if (window == IntPtr.Zero) continue;
                    if (IsIconic(window)) ShowWindowAsync(window, 9);
                    SetForegroundWindow(window);
                    found = true;
                }
            }
            return found;
        }

        private FlowLayoutPanel Page(string name)
        {
            var tab = new TabPage(name) { BackColor = Color.White };
            tabs.TabPages.Add(tab);
            var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false,
                AutoScroll = true, Dock = DockStyle.Fill, Padding = new Padding(16, 10, 16, 8) };
            tab.Controls.Add(panel);
            return panel;
        }

        private void Note(FlowLayoutPanel panel, string text)
        {
            var note = new Label { Text = text, AutoSize = true, MaximumSize = new Size(425, 0),
                Margin = new Padding(3, 6, 3, 10) };
            panel.Controls.Add(note);
        }

        private void Field(FlowLayoutPanel panel, string caption, TextBox field)
        {
            panel.Controls.Add(new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 4, 3, 3) });
            field.Width = 280;
            field.AccessibleName = caption;
            field.Margin = new Padding(3, 0, 3, 6);
            panel.Controls.Add(field);
        }

        private void Action(FlowLayoutPanel panel, Button button, string caption, EventHandler click)
        {
            button.Text = caption;
            button.AutoSize = true;
            button.Padding = new Padding(10, 4, 10, 4);
            button.ForeColor = Color.White;
            button.BackColor = accent;
            button.FlatStyle = FlatStyle.Flat;
            button.Margin = new Padding(3, 6, 3, 5);
            button.Click += click;
            panel.Controls.Add(button);
        }

        private void SetStatus(string message, bool error = false)
        {
            status.ForeColor = error ? Color.Maroon : ink;
            status.Text = message;
        }

        private void SetBusy(bool value)
        {
            busy = value;
            lowDelay.Enabled = pairing.Enabled = code.Enabled = address.Enabled = pair.Enabled = open.Enabled = !value;
            if (!value && closing) BeginInvoke(new Action(Close));
        }

        private async void PairClick(object sender, EventArgs e)
        {
            if (busy) return;
            SetBusy(true);
            try
            {
                var target = AndroidTools.Endpoint(pairing.Text);
                if (!Regex.IsMatch(code.Text, @"\A[0-9]{6}\z"))
                    throw new ArgumentException("Enter the six digits from the phone’s pairing dialog.");
                SetStatus("Pairing with your phone…");
                string result = await AndroidTools.Adb("pair " + target, code.Text);
                if (result.IndexOf("Successfully paired", StringComparison.OrdinalIgnoreCase) < 0)
                    throw new InvalidOperationException("Pairing failed. Reopen the pairing dialog and enter its new address and code.");
                tabs.SelectedIndex = 1;
                SetStatus("Paired. Enter the connection address from the main Wireless debugging screen.");
            }
            catch (Exception ex) { SetStatus(ex.Message, true); }
            finally { code.Clear(); SetBusy(false); if (!closing && tabs.SelectedIndex == 1) address.Focus(); }
        }

        private void StopMirror()
        {
            if (mirror == null || stopping) return;
            stopping = true;
            stop.Enabled = false;
            try { if (!mirror.HasExited) mirror.Kill(); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception ex) { stopping = false; stop.Enabled = true; SetStatus(ex.Message, true); }
        }

        private async void OpenClick(object sender, EventArgs e)
        {
            if (busy) return;
            string connected = null;
            SetBusy(true);
            try
            {
                var target = AndroidTools.Endpoint(address.Text);
                if (ShowExistingMirror(target))
                {
                    SetStatus("Your phone screen is already open. Select its window to continue.");
                    SetBusy(false);
                    return;
                }
                SetStatus("Connecting to " + target + "…");
                var reply = await AndroidTools.Adb("connect " + target);
                if (!Regex.IsMatch(reply, @"(?im)^(already )?connected to "))
                    throw new InvalidOperationException("Connection failed. Check pairing and the connection port. " + AndroidTools.Detail(reply));
                if (!Regex.IsMatch(reply, @"(?im)^already connected to ")) connected = target;
                if (!closing) await RunMirror(target);
                SetStatus("Session ended.");
            }
            catch (Exception ex) { SetStatus(ex.Message, true); }
            try
            {
                if (connected != null) await AndroidTools.Adb("disconnect " + connected);
            }
            catch (Exception ex) { SetStatus("Disconnect could not be confirmed. " + ex.Message, true); }
            finally
            {
                stopping = false;
                stop.Visible = false;
                open.Visible = tabs.TabPages[0].Enabled = true;
                SetBusy(false);
            }
        }

        private async Task RunMirror(string target)
        {
            string options = lowDelay.Checked ? " --max-size=960 --video-bit-rate=1500K --max-fps=60 --video-codec-options=latency=1" : "";
            var info = AndroidTools.Command("scrcpy", "--serial=" + target + " --window-title=\"Phone Control - " + target + "\"" + options);
            using (var running = Process.Start(info))
            {
                mirror = running;
                try
                {
                    var output = running.StandardOutput.ReadToEndAsync();
                    var errors = running.StandardError.ReadToEndAsync();
                    stop.Visible = stop.Enabled = true;
                    open.Visible = false;
                    tabs.TabPages[0].Enabled = false;
                    SetStatus("Connected to " + target + ". Close the phone window or choose End session when finished.");
                    await Task.Run(() => running.WaitForExit());
                    string diagnostics = await output + "\n" + await errors;
                    if (!stopping && running.ExitCode != 0)
                        throw new InvalidOperationException("Phone screen closed. " + AndroidTools.Detail(diagnostics));
                }
                finally { mirror = null; }
            }
        }
    }
}
