// Compile as a console executable. Run beside a disposable copy of Phone Control.exe.
// Copies named adb.exe and scrcpy.exe in the test tools directory act as stand-ins.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

class SessionChecks
{
    static Form form;
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    static T Field<T>(string name) { return (T)form.GetType().GetField(name, Private).GetValue(form); }
    static void Call(string name, params object[] args) { form.GetType().GetMethod(name, Private).Invoke(form, args); }
    static void Wait(Func<bool> condition)
    {
        var timer = Stopwatch.StartNew();
        while (!condition())
        {
            Application.DoEvents();
            Thread.Sleep(10);
            if (timer.ElapsedMilliseconds > 10000) throw new TimeoutException("Timed out awaiting controller state");
        }
    }
    static void Check(bool passes, string name)
    {
        if (!passes) throw new Exception(name + " — " + Field<Label>("status").Text);
        Console.WriteLine("PASS " + name);
    }
    static void Pair(string endpoint, string code)
    {
        Field<TextBox>("pairing").Text = endpoint;
        Field<TextBox>("code").Text = code;
        Call("PairClick", null, EventArgs.Empty);
        Wait(() => !Field<bool>("busy"));
    }
    static void Open(int port)
    {
        Field<TextBox>("address").Text = "192.168.1.20:" + port;
        Call("OpenClick", null, EventArgs.Empty);
    }
    static int FakeTool(string tool, string[] args)
    {
        File.AppendAllText("calls.txt", tool + " " + string.Join(" ", args) + "\n");
        if (tool == "scrcpy")
        {
            if (args[0].EndsWith(":4444")) { Console.Error.WriteLine("ERROR: simulated mirror failure"); return 1; }
            Thread.Sleep(args[0].EndsWith(":3333") ? 30000 : 30);
            return 0;
        }
        if (args[0] == "pair") Console.WriteLine(Console.ReadLine() == "123456" ? "Successfully paired to " + args[1] : "Failed to pair");
        else if (args[0] == "connect") Console.WriteLine(args[1].EndsWith(":5555") ? "failed to connect" : "connected to " + args[1]);
        else if (args[0] == "disconnect") Console.WriteLine("disconnected " + args[1]);
        else return 2;
        return 0;
    }
    [STAThread]
    static int Main(string[] args)
    {
        var tool = Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location);
        if (tool == "adb" || tool == "scrcpy") return FakeTool(tool, args);
        Application.EnableVisualStyles();
        var app = Assembly.LoadFrom("Phone Control.exe");
        form = (Form)Activator.CreateInstance(app.GetType("LocalPhoneControl.Controller"), true);
        var handle = form.Handle;
        using (var bitmap = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
            bitmap.Save("pairing.png");
        }
        Pair("192.168.1.20:65536", "123456");
        Check(Field<Label>("status").Text.Contains("IP address"), "port validation");
        Pair("192.168.1.20:1234", "12345");
        Check(Field<Label>("status").Text.Contains("six digits"), "code validation");
        Pair("192.168.1.20:1234", "654321");
        Check(Field<Label>("status").Text.Contains("Pairing failed") && Field<TextBox>("code").Text == "", "rejected pairing clears code");
        Pair("192.168.1.20:1234", "123456");
        Check(Field<TabControl>("tabs").SelectedIndex == 1 && Field<TextBox>("code").Text == "", "successful pairing");
        Open(5555); Wait(() => !Field<bool>("busy"));
        Check(Field<Label>("status").Text.Contains("Connection failed"), "ADB rejection with zero exit code");
        Open(4444); Wait(() => !Field<bool>("busy"));
        Check(Field<Label>("status").Text.Contains("simulated mirror failure"), "mirror startup error");
        Open(2222); Wait(() => !Field<bool>("busy"));
        Check(Field<Label>("status").Text == "Session ended.", "normal mirror exit");
        Open(3333); Wait(() => Field<Process>("mirror") != null); Call("StopMirror"); Wait(() => !Field<bool>("busy"));
        Check(Field<Label>("status").Text == "Session ended.", "explicit stop");
        var log = File.ReadAllText(@"tools\scrcpy-win64-v5.0.1\calls.txt");
        Check(!log.Contains("123456") && !log.Contains("654321"), "pairing codes omitted from arguments");
        Check(log.Contains("disconnect 192.168.1.20:3333") && log.Contains("disconnect 192.168.1.20:4444")
            && log.Contains("--serial=192.168.1.20:2222"), "mirror selection and cleanup");
        Open(3333); Wait(() => Field<Process>("mirror") != null); form.Close(); Wait(() => form.IsDisposed);
        Console.WriteLine("PASS closing the controller ends the session");
        return 0;
    }
}
