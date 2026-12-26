import AppKit
import ApplicationServices
import Carbon

// ui — reads what an app shows and presses it, for tests that run over SSH.
let usage = """
  ui ask                                    ask macOS for the Accessibility permission
  ui front                                  the app in front and its window
  ui windows                                the windows on the screen, front to back
  ui tree  <app> [depth]                    what the app shows, as a tree (without its menu bar)
  ui texts <app>                            only the words in its windows
  ui find  <app> <text> [role]              the elements with this text, numbered
  ui press <app> <text[@n]> [role]          press the first one, or the nth
  ui click <app> <text[@n]> [role]          click the middle of it with the mouse
  ui menu  <app> <text[@n]> [role]          open its context menu (right click)
  ui set   <app> <text[@n]> <value> [role]  write a value into it
  ui key   <app> <key> [cmd] [shift] [opt] [ctrl]
  ui input [source]                         the keyboard input sources, or switch to one
"""

func fail(_ message: String) -> Never {
    FileHandle.standardError.write(Data((message + "\n").utf8))
    exit(1)
}

// MARK: - Reading

func attribute(_ element: AXUIElement, _ name: String) -> AnyObject? {
    var value: AnyObject?
    return AXUIElementCopyAttributeValue(element, name as CFString, &value) == .success ? value : nil
}

func text(_ element: AXUIElement, _ name: String) -> String {
    switch attribute(element, name) {
    case let string as String: string
    case let number as NSNumber: number.stringValue
    default: ""
    }
}

func role(_ element: AXUIElement) -> String { text(element, kAXRoleAttribute) }

func frame(_ element: AXUIElement) -> CGRect? {
    guard let position = attribute(element, kAXPositionAttribute), let size = attribute(element, kAXSizeAttribute) else { return nil }
    var rect = CGRect.zero
    AXValueGetValue(position as! AXValue, .cgPoint, &rect.origin)
    AXValueGetValue(size as! AXValue, .cgSize, &rect.size)
    return rect
}

/// The words an element can be found by, with the name each is printed under.
func words(_ element: AXUIElement) -> [(name: String, text: String)] {
    [("title", kAXTitleAttribute), ("label", kAXDescriptionAttribute), ("value", kAXValueAttribute),
     ("placeholder", kAXPlaceholderValueAttribute), ("id", kAXIdentifierAttribute)]
        .map { ($0.0, text(element, $0.1)) }
        .filter { !$0.1.isEmpty }
}

func describe(_ element: AXUIElement) -> String {
    var parts = [role(element)] + words(element).map { "\($0.name) \"\($0.text)\"" }
    if let f = frame(element) { parts.append("at \(Int(f.minX)),\(Int(f.minY)) \(Int(f.width))x\(Int(f.height))") }
    if attribute(element, kAXEnabledAttribute) as? Bool == false { parts.append("off") }
    if attribute(element, kAXSelectedAttribute) as? Bool == true { parts.append("selected") }
    return parts.joined(separator: "  ")
}

func children(_ element: AXUIElement) -> [AXUIElement] { attribute(element, kAXChildrenAttribute) as? [AXUIElement] ?? [] }

/// Every element below this one, top to bottom, without the menu bar.
func walk(_ element: AXUIElement, depth: Int = 0, limit: Int = 40, _ visit: (AXUIElement, Int) -> Void) {
    visit(element, depth)
    guard depth < limit else { return }
    for child in children(element) where role(child) != kAXMenuBarRole { walk(child, depth: depth + 1, limit: limit, visit) }
}

// MARK: - Finding

/// The running app with this name: the name in the menu bar, or the name of the program.
func app(_ name: String) -> NSRunningApplication {
    let running = NSWorkspace.shared.runningApplications.filter {
        $0.localizedName == name || $0.executableURL?.lastPathComponent == name
    }
    guard let app = running.first else { fail("not running: \(name)") }
    return app
}

func root(_ app: NSRunningApplication) -> AXUIElement { AXUIElementCreateApplication(app.processIdentifier) }

/// The elements whose words are exactly this text. When there are none, the ones that contain it.
/// The windows come first and the menu bar last: a menu item often has the same words as a button.
func find(_ app: NSRunningApplication, _ wanted: String, role wantedRole: String?) -> [AXUIElement] {
    var exact: [AXUIElement] = [], partial: [AXUIElement] = []
    func look(_ element: AXUIElement, _: Int) {
        guard wantedRole == nil || role(element) == wantedRole else { return }
        let words = words(element).map(\.text)
        if words.contains(wanted) { exact.append(element) } else if words.contains(where: { $0.contains(wanted) }) { partial.append(element) }
    }
    walk(root(app), look)
    for menuBar in children(root(app)) where role(menuBar) == kAXMenuBarRole { walk(menuBar, look) }
    return exact.isEmpty ? partial : exact
}

/// The element that "text" or "text@2" means.
func pick(_ app: NSRunningApplication, _ wanted: String, role: String?) -> AXUIElement {
    var wanted = wanted, number = 1
    if let at = wanted.lastIndex(of: "@"), let n = Int(wanted[wanted.index(after: at)...]) {
        (wanted, number) = (String(wanted[..<at]), n)
    }
    let found = find(app, wanted, role: role)
    guard found.indices.contains(number - 1) else { fail("not found: \(wanted) (\(found.count) with this text)") }
    return found[number - 1]
}

// MARK: - Pressing

/// The mouse and the keyboard reach whatever is in front, so nothing is sent unless that is the app under test.
func requireFront(_ app: NSRunningApplication) {
    let front = NSWorkspace.shared.frontmostApplication
    guard front?.processIdentifier == app.processIdentifier else { fail("not in front: \(front?.localizedName ?? "nothing") is. Bring the app forward with open.") }
}

func click(_ element: AXUIElement, _ button: CGMouseButton) {
    guard let frame = frame(element), !frame.isEmpty else { fail("not on the screen: \(describe(element))") }
    let point = CGPoint(x: frame.midX, y: frame.midY)
    func send(_ type: CGEventType) {
        CGEvent(mouseEventSource: nil, mouseType: type, mouseCursorPosition: point, mouseButton: button)?.post(tap: .cghidEventTap)
    }
    send(.mouseMoved)
    usleep(20_000)
    send(button == .left ? .leftMouseDown : .rightMouseDown)
    usleep(150_000)  // a busy app misses the release of a shorter click
    send(button == .left ? .leftMouseUp : .rightMouseUp)
}

let modifiers: [String: (key: CGKeyCode, flag: CGEventFlags)] = [
    "cmd": (55, .maskCommand), "shift": (56, .maskShift), "opt": (58, .maskAlternate), "ctrl": (59, .maskControl),
]
let keys: [String: CGKeyCode] = [
    "return": 36, "tab": 48, "space": 49, "delete": 51, "esc": 53, "left": 123, "right": 124, "down": 125, "up": 126,
    "a": 0, "s": 1, "d": 2, "f": 3, "h": 4, "g": 5, "z": 6, "x": 7, "c": 8, "v": 9, "b": 11, "q": 12, "w": 13, "e": 14,
    "r": 15, "y": 16, "t": 17, "o": 31, "u": 32, "i": 34, "p": 35, "l": 37, "j": 38, "k": 40, "n": 45, "m": 46,
]

/// Modifiers go down and up as keys of their own, as on a keyboard. Otherwise the next click can turn into a ⌘-click.
func press(key: CGKeyCode, with names: [String]) {
    var flags: CGEventFlags = []
    func send(_ key: CGKeyCode, down: Bool) {
        let event = CGEvent(keyboardEventSource: nil, virtualKey: key, keyDown: down)
        event?.flags = flags
        event?.post(tap: .cghidEventTap)
        usleep(12_000)
    }
    for name in names { flags.insert(modifiers[name]!.flag); send(modifiers[name]!.key, down: true) }
    send(key, down: true)
    send(key, down: false)
    for name in names.reversed() { flags.remove(modifiers[name]!.flag); send(modifiers[name]!.key, down: false) }
}

// MARK: - Typing through an input method

/// The input sources turned on in System Settings, such as com.apple.keylayout.ABC.
func inputSources() -> [(id: String, source: TISInputSource)] {
    let keyboards = [kTISPropertyInputSourceCategory as String: kTISCategoryKeyboardInputSource as String,
                     kTISPropertyInputSourceIsSelectCapable as String: true] as CFDictionary
    let sources = TISCreateInputSourceList(keyboards, false)?.takeRetainedValue() as? [TISInputSource] ?? []
    return sources.map { (id($0), $0) }
}

func id(_ source: TISInputSource) -> String {
    guard let id = TISGetInputSourceProperty(source, kTISPropertyInputSourceID) else { return "" }
    return Unmanaged<CFString>.fromOpaque(id).takeUnretainedValue() as String
}

// MARK: - Commands

let arguments = Array(CommandLine.arguments.dropFirst())
func argument(_ index: Int) -> String {
    guard arguments.indices.contains(index) else { fail(usage) }
    return arguments[index]
}
func optional(_ index: Int) -> String? { arguments.indices.contains(index) ? arguments[index] : nil }

let command = argument(0)
if command == "ask" {
    let prompt = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: true] as CFDictionary
    print(AXIsProcessTrustedWithOptions(prompt) ? "allowed" : "not allowed yet: turn it on in System Settings, on the VM's own screen")
    exit(0)
}
guard AXIsProcessTrusted() else { fail("no Accessibility permission: run ui ask") }

switch command {
case "front":
    guard let front = NSWorkspace.shared.frontmostApplication else { fail("no app is in front") }
    let window = attribute(root(front), kAXFocusedWindowAttribute).map { describe($0 as! AXUIElement) }
    print(front.localizedName ?? "?", window ?? "no window", separator: "  ")
case "windows":
    let windows = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] ?? []
    for window in windows where window[kCGWindowLayer as String] as? Int == 0 {
        let bounds = CGRect(dictionaryRepresentation: window[kCGWindowBounds as String] as! CFDictionary) ?? .zero
        print(window[kCGWindowOwnerName as String] ?? "?", "at \(Int(bounds.minX)),\(Int(bounds.minY)) \(Int(bounds.width))x\(Int(bounds.height))", separator: "  ")
    }
case "tree":
    walk(root(app(argument(1))), limit: optional(2).flatMap { Int($0) } ?? 40) { element, depth in
        print(String(repeating: "  ", count: depth) + describe(element))
    }
case "texts":
    for window in attribute(root(app(argument(1))), kAXWindowsAttribute) as? [AXUIElement] ?? [] {
        walk(window) { element, _ in
            guard [kAXStaticTextRole, kAXTextFieldRole, kAXTextAreaRole].contains(role(element)) else { return }
            let value = text(element, kAXValueAttribute)
            if !value.isEmpty { print(value) }
        }
    }
case "find":
    let found = find(app(argument(1)), argument(2), role: optional(3))
    if found.isEmpty { fail("not found: \(argument(2))") }
    for (index, element) in found.enumerated() { print("@\(index + 1)", describe(element)) }
case "press":
    let element = pick(app(argument(1)), argument(2), role: optional(3)), description = describe(element)
    // Other errors are no failure: a button that closes its own dialog is gone before it can answer.
    if AXUIElementPerformAction(element, kAXPressAction as CFString) == .actionUnsupported { fail("cannot be pressed, try click: \(description)") }
    print("pressed", description)
case "click", "menu":
    let target = app(argument(1)), element = pick(target, argument(2), role: optional(3)), description = describe(element)
    requireFront(target)
    click(element, command == "click" ? .left : .right)
    print(command == "click" ? "clicked" : "right-clicked", description)
case "set":
    let element = pick(app(argument(1)), argument(2), role: optional(4))
    AXUIElementSetAttributeValue(element, kAXFocusedAttribute as CFString, kCFBooleanTrue)
    guard AXUIElementSetAttributeValue(element, kAXValueAttribute as CFString, argument(3) as CFString) == .success else { fail("cannot write: \(describe(element))") }
    print("set", describe(element))
case "key":
    let target = app(argument(1)), names = Array(arguments.dropFirst(3))
    guard let key = keys[argument(2)], names.allSatisfy({ modifiers[$0] != nil }) else { fail("unknown key: \(arguments.dropFirst(2).joined(separator: " "))") }
    requireFront(target)
    press(key: key, with: names)
    print("sent", arguments.dropFirst(2).joined(separator: " "))
case "input":
    let sources = inputSources()
    if let wanted = optional(1) {
        guard let source = sources.first(where: { $0.id == wanted || $0.id.hasSuffix("." + wanted) }) else { fail("not turned on: \(wanted)") }
        // An app picks the source up when it comes forward, so this goes before open.
        guard TISSelectInputSource(source.source) == noErr else { fail("cannot switch to \(source.id)") }
    }
    let current = id(TISCopyCurrentKeyboardInputSource().takeRetainedValue())
    for source in sources { print(source.id, source.id == current ? "  current" : "") }
default:
    fail(usage)
}
