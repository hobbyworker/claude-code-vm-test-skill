// ui — reads what a Windows app shows and presses it, for tests that run over SSH.
//
// One program with two jobs. A program started over SSH has no desktop, so there `ui` only passes the command on.
// `ui agent` runs on the desktop of the signed-in user: it does the work and sends the answer back. The first command
// starts it, and it stays.
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;

const string Name = "vm-test-ui";
const string Usage = """
      ui run   <program>                        start a program on the desktop
      ui front [app]                            the window in front, or bring this app there
      ui windows                                the windows on the screen, front to back
      ui tree  <app> [depth]                    what the app shows, as a tree
      ui texts <app>                            only the words in its windows
      ui find  <app> <text> [type]              the elements with this text, numbered
      ui press <app> <text[@n]> [type]          press the first one, or the nth
      ui click <app> <text[@n]> [type]          click the middle of it with the mouse
      ui menu  <app> <text[@n]> [type]          open its context menu (right click)
      ui set   <app> <text[@n]> [value] [type]  write a value into it, or empty it
      ui key   <app> <key> [ctrl] [shift] [alt] [win]
      ui input [on|off]                         the input method of the window in front, such as Korean
      ui shot  <app> <file>                     a picture of its window
      ui quit                                   stop the agent
    """;

if (args is ["agent"]) return Serve();
if (args is [] or ["help"]) return Print(1, Usage);

using var pipe = new NamedPipeClientStream(Name);
if (!TryConnect(pipe, milliseconds: 300))
{
    if (args is ["quit"]) return Print(0, "not running");
    if (!StartAgent(pipe)) return Print(1, "nobody is signed in: sign in on the VM's own screen, then try again");
}
var (failed, answer) = Ask(pipe, args);
return Print(failed, answer);

// ---- Over SSH

static int Print(int failed, string text)
{
    // The bytes go out as UTF-8 whatever code page the VM has.
    using var output = failed == 0 ? Console.OpenStandardOutput() : Console.OpenStandardError();
    output.Write(Encoding.UTF8.GetBytes(text.TrimEnd() + "\n"));
    return failed;
}

static bool TryConnect(NamedPipeClientStream pipe, int milliseconds)
{
    try { pipe.Connect(milliseconds); return true; }
    catch (TimeoutException) { return false; }
}

static (int Failed, string Answer) Ask(Stream pipe, string[] command)
{
    using var writer = new BinaryWriter(pipe, Encoding.UTF8, leaveOpen: true);
    using var reader = new BinaryReader(pipe, Encoding.UTF8, leaveOpen: true);
    writer.Write(command.Length);
    foreach (var word in command) writer.Write(word);
    return (reader.ReadInt32(), reader.ReadString());
}

/// The way over the wall: a scheduled task with /IT runs in the session of the user who is signed in.
static bool StartAgent(NamedPipeClientStream pipe)
{
    Schedule("/Create", "/F", "/TN", Name, "/TR", $"\"{Environment.ProcessPath}\" agent", "/SC", "ONCE", "/ST", "00:00", "/IT");
    Schedule("/Run", "/TN", Name);
    var started = TryConnect(pipe, milliseconds: 10_000);
    Schedule("/Delete", "/F", "/TN", Name);
    return started;

    static void Schedule(params string[] arguments)
    {
        var start = new ProcessStartInfo("schtasks.exe", arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
        Process.Start(start)!.WaitForExit();
    }
}

// ---- On the desktop

static int Serve()
{
    Environment.CurrentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);  // where SSH starts too
    while (true)
    {
        using var pipe = new NamedPipeServerStream(Name);
        pipe.WaitForConnection();
        using var reader = new BinaryReader(pipe, Encoding.UTF8, leaveOpen: true);
        using var writer = new BinaryWriter(pipe, Encoding.UTF8, leaveOpen: true);
        try
        {
            var command = new string[reader.ReadInt32()];
            for (var i = 0; i < command.Length; i++) command[i] = reader.ReadString();
            var (failed, answer) = command is ["quit"] ? (0, "stopped") : Do(command);
            writer.Write(failed);
            writer.Write(answer);
            pipe.WaitForPipeDrain();
            if (command is ["quit"]) return 0;
        }
        catch (IOException) { }  // whoever asked is gone
    }
}

static (int Failed, string Answer) Do(string[] command)
{
    try { return (0, Desktop.Run(command)); }
    catch (Refused refused) { return (1, refused.Message); }
    catch (Exception e) { return (1, $"{e.GetType().Name}: {e.Message}"); }
}
