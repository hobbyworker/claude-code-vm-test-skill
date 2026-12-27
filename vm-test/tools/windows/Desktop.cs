using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

/// What cannot be done, said to whoever asked.
class Refused(string message) : Exception(message);

/// The commands. They run in the agent, on the desktop.
static partial class Desktop
{
    static readonly UIA3Automation Automation = new();

    public static string Run(string[] command)
    {
        string Word(int index) => index < command.Length ? command[index] : throw new Refused("too few words, see ui help");
        string? Optional(int index) => index < command.Length ? command[index] : null;

        switch (command[0])
        {
            case "run": return Start(Word(1));
            case "front":
                if (Optional(1) is { } wanted) BringForward(wanted);
                return Front();
            case "windows": return Lines(Automation.GetDesktop().FindAllChildren().Select(w => $"{ProcessName(w)}  {Describe(w)}"));
            case "tree":
                var limit = int.Parse(Optional(2) ?? "40");
                return Lines(Windows(Word(1)).SelectMany(w => Walk(w, 0, limit)).Select(x => new string(' ', x.Depth * 2) + Describe(x.Element)));
            case "texts": return Lines(Texts(Word(1)));
            case "find":
                var found = Find(Word(1), Word(2), Optional(3));
                return found.Count > 0 ? Lines(found.Select((e, i) => $"@{i + 1} {Describe(e)}")) : throw new Refused($"not found: {Word(2)}");
            case "press": return Press(Pick(Word(1), Word(2), Optional(3)));
            case "click": return Click(Word(1), Pick(Word(1), Word(2), Optional(3)), MouseButton.Left);
            case "menu": return Click(Word(1), Pick(Word(1), Word(2), Optional(3)), MouseButton.Right);
            case "set": return Set(Pick(Word(1), Word(2), Optional(4)), Optional(3) ?? "");
            case "key": return Key(Word(1), Word(2), command[3..]);
            case "input": return Input(Optional(1));
            case "shot":
                Capture.Element(Windows(Word(1))[0]).ToFile(Path.GetFullPath(Word(2)));
                return $"saved {Word(2)}";
            default: throw new Refused($"no such command: {command[0]}, see ui help");
        }
    }

    static string Lines(IEnumerable<string> lines) => string.Join('\n', lines);

    // ---- Reading

    static string ProcessName(AutomationElement element)
    {
        try { return Process.GetProcessById(element.Properties.ProcessId.ValueOrDefault).ProcessName; }
        catch (ArgumentException) { return "?"; }
    }

    /// The windows of a program, front to back. Its menus and tooltips are windows of their own.
    static AutomationElement[] Windows(string app)
    {
        var processes = Process.GetProcessesByName(app).Select(p => p.Id).ToHashSet();
        if (processes.Count == 0) throw new Refused($"not running: {app}");
        var windows = Automation.GetDesktop().FindAllChildren().Where(w => processes.Contains(w.Properties.ProcessId.ValueOrDefault)).ToArray();
        return windows.Length > 0 ? windows : throw new Refused($"no window on the desktop: {app}. Programs have to be started with ui run.");
    }

    static IEnumerable<(AutomationElement Element, int Depth)> Walk(AutomationElement element, int depth = 0, int limit = 40)
    {
        yield return (element, depth);
        if (depth == limit) yield break;
        foreach (var child in element.FindAllChildren())
            foreach (var below in Walk(child, depth + 1, limit)) yield return below;
    }

    static string Value(AutomationElement element) =>
        element.Patterns.Value.IsSupported ? element.Patterns.Value.Pattern.Value.ValueOrDefault ?? "" : "";

    /// The words an element can be found by, with the name each is printed under.
    static IEnumerable<(string Name, string Text)> Words(AutomationElement element) =>
        new[]
        {
            ("name", element.Properties.Name.ValueOrDefault ?? ""),
            ("value", Value(element)),
            ("id", element.Properties.AutomationId.ValueOrDefault ?? ""),
        }.Where(word => word.Item2 != "");

    static string Describe(AutomationElement element)
    {
        var parts = new List<string> { element.Properties.ControlType.ValueOrDefault.ToString() };
        parts.AddRange(Words(element).Select(word => $"{word.Name} \"{word.Text}\""));
        var box = element.Properties.BoundingRectangle.ValueOrDefault;
        parts.Add($"at {box.X},{box.Y} {box.Width}x{box.Height}");
        var can = element.Patterns;
        if (can.Toggle.IsSupported) parts.Add(can.Toggle.Pattern.ToggleState.ValueOrDefault.ToString().ToLowerInvariant());
        if (can.SelectionItem.IsSupported && can.SelectionItem.Pattern.IsSelected.ValueOrDefault) parts.Add("selected");
        if (!element.Properties.IsEnabled.ValueOrDefault) parts.Add("disabled");
        if (element.Properties.IsOffscreen.ValueOrDefault) parts.Add("offscreen");
        return string.Join("  ", parts);
    }

    static IEnumerable<string> Texts(string app) =>
        Windows(app).SelectMany(window => Walk(window)).Select(x => x.Element.Properties.ControlType.ValueOrDefault switch
        {
            ControlType.Text => x.Element.Properties.Name.ValueOrDefault ?? "",
            ControlType.Edit or ControlType.Document => Value(x.Element),
            _ => "",
        }).Where(text => text != "");

    // ---- Finding

    /// The elements whose words are exactly this text. When there are none, the ones that contain it.
    static List<AutomationElement> Find(string app, string wanted, string? type)
    {
        List<AutomationElement> exact = [], partial = [];
        foreach (var (element, _) in Windows(app).SelectMany(window => Walk(window)))
        {
            if (type != null && element.Properties.ControlType.ValueOrDefault.ToString() != type) continue;
            var words = Words(element).Select(word => word.Text).ToList();
            if (words.Contains(wanted)) exact.Add(element);
            else if (words.Any(word => word.Contains(wanted))) partial.Add(element);
        }
        return exact.Count > 0 ? exact : partial;
    }

    /// The element that "text" or "text@2" means.
    static AutomationElement Pick(string app, string wanted, string? type)
    {
        var number = 1;
        var at = wanted.LastIndexOf('@');
        if (at > 0 && int.TryParse(wanted[(at + 1)..], out var n)) (wanted, number) = (wanted[..at], n);
        var found = Find(app, wanted, type);
        return number >= 1 && number <= found.Count ? found[number - 1] : throw new Refused($"not found: {wanted} ({found.Count} with this text)");
    }

    // ---- Pressing

    static string Press(AutomationElement element)
    {
        var description = Describe(element);
        var can = element.Patterns;
        if (can.Invoke.IsSupported) can.Invoke.Pattern.Invoke();
        else if (can.Toggle.IsSupported) can.Toggle.Pattern.Toggle();
        else if (can.SelectionItem.IsSupported) can.SelectionItem.Pattern.Select();
        else if (can.ExpandCollapse.IsSupported) can.ExpandCollapse.Pattern.Expand();
        else throw new Refused($"cannot be pressed, try click: {description}");
        return $"pressed {description}";
    }

    static string Set(AutomationElement element, string value)
    {
        if (!element.Patterns.Value.IsSupported) throw new Refused($"cannot write: {Describe(element)}");
        element.Focus();
        element.Patterns.Value.Pattern.SetValue(value);
        return $"set {Describe(element)}";
    }

    static string Click(string app, AutomationElement element, MouseButton button)
    {
        var description = Describe(element);
        var box = element.Properties.BoundingRectangle.ValueOrDefault;
        if (box.IsEmpty || element.Properties.IsOffscreen.ValueOrDefault) throw new Refused($"not on the screen: {description}");
        RequireFront(app);
        Mouse.Position = new Point(box.X + box.Width / 2, box.Y + box.Height / 2);
        Thread.Sleep(20);
        Mouse.Down(button);
        Thread.Sleep(150);
        Mouse.Up(button);
        return $"{(button == MouseButton.Left ? "clicked" : "right-clicked")} {description}";
    }

    static string Key(string app, string key, string[] modifiers)
    {
        var keys = modifiers.Append(key).Select(KeyCode).ToArray();
        RequireFront(app);
        foreach (var code in keys) { Keyboard.Press(code); Thread.Sleep(12); }
        foreach (var code in keys.Reverse()) { Keyboard.Release(code); Thread.Sleep(12); }
        return $"sent {string.Join(' ', modifiers.Prepend(key))}";
    }

    /// Windows' own names of the keys: enter, tab, esc, delete, left, f4, hangul, a, 7.
    static VirtualKeyShort KeyCode(string name) => name switch
    {
        "ctrl" => VirtualKeyShort.CONTROL,
        "win" => VirtualKeyShort.LWIN,
        "backspace" => VirtualKeyShort.BACK,
        _ when Enum.TryParse<VirtualKeyShort>("KEY_" + name, ignoreCase: true, out var letter) => letter,
        _ when !char.IsDigit(name[0]) && Enum.TryParse<VirtualKeyShort>(name, ignoreCase: true, out var other) => other,
        _ => throw new Refused($"unknown key: {name}"),
    };

    /// The input method: on, the keys g k s write 한; off, they write gks. Every window starts with off.
    static string Input(string? wanted)
    {
        var method = ImmGetDefaultIMEWnd(GetForegroundWindow());
        if (method == 0) throw new Refused("the window in front has no input method");
        nint Ask(nint what, nint value = 0) => SendMessage(method, ImeControl, what, value);

        if (wanted != null) Ask(SetOpen, wanted == "on" ? 1 : 0);
        if (wanted == "on") Ask(SetMode, Ask(GetMode) | NativeLetters);  // open is not enough: it may still write Latin letters
        var on = Ask(GetOpen) != 0 && (Ask(GetMode) & NativeLetters) != 0;
        return $"{(on ? "on" : "off")} in {Front()}";
    }

    // ---- Programs and the window in front

    static string Start(string program)
    {
        var path = Path.GetFullPath(program);
        if (!File.Exists(path)) throw new Refused($"no such file: {path}");
        var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(path) })!;
        for (var i = 0; i < 100 && !process.HasExited && process.MainWindowHandle == 0; i++) { Thread.Sleep(100); process.Refresh(); }
        if (process.HasExited) throw new Refused($"it stopped at once, exit code {process.ExitCode}: {path}");
        return $"started {process.ProcessName}, {(process.MainWindowHandle == 0 ? "no window yet" : "its window is open")}";
    }

    static string Front()
    {
        var window = GetForegroundWindow();
        if (window == 0) throw new Refused("nothing is in front: the screen may be locked");
        var element = Automation.FromHandle(window);
        return $"{ProcessName(element)}  {Describe(element)}";
    }

    static void BringForward(string app)
    {
        var window = Windows(app)[0].Properties.NativeWindowHandle.ValueOrDefault;
        if (IsIconic(window)) ShowWindow(window, Restore);
        // Windows lets a program do this when the last input came from it, so send a key that does nothing first.
        Keyboard.Press(NoKey);
        Keyboard.Release(NoKey);
        SetForegroundWindow(window);
        Thread.Sleep(300);
        RequireFront(app);
    }

    /// The mouse and the keyboard reach whatever is in front, so nothing is sent unless that is the app under test.
    static void RequireFront(string app)
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var id);
        if (Process.GetProcessesByName(app).All(p => p.Id != id)) throw new Refused($"not in front: {Front()} is. Bring the app forward with ui front {app}.");
    }

    const int Restore = 9, ImeControl = 0x283, GetMode = 1, SetMode = 2, GetOpen = 5, SetOpen = 6, NativeLetters = 1;
    const VirtualKeyShort NoKey = (VirtualKeyShort)0xE8;  // a code no key has

    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] static extern bool IsIconic(nint window);
    [DllImport("user32.dll")] static extern bool ShowWindow(nint window, int how);
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] static extern nint SendMessage(nint window, uint message, nint what, nint value);
    [DllImport("imm32.dll")] static extern nint ImmGetDefaultIMEWnd(nint window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, out int process);
}
