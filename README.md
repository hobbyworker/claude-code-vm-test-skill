# claude-code-vm-test-skill

A Claude Code skill, `/vm-test`, that runs your app in a test VM, presses it like a user, and reads what it shows. The
example of a series on [hobbyworker.me](https://hobbyworker.me/en/).

Claude can build an app and run its tests by itself, but "please open it and check" usually comes back to you. With this
skill it does that part too, in a VM, so the mouse and the keyboard of your own Mac stay yours.

| Path | What |
|---|---|
| [`vm-test/SKILL.md`](vm-test/SKILL.md) | The skill: the steps, and the rules for judging a test |
| [`vm-test/vm.md`](vm-test/vm.md) | The VMs: what to set up once, and what goes wrong when pressing |
| [`vm-test/tools/mac/`](vm-test/tools/mac) | `ui`, one Swift file that reads and presses any Mac app through the Accessibility API |
| [`vm-test/tools/windows/`](vm-test/tools/windows) | The same `ui` for Windows, in C# through UI Automation: SSH passes the command on, an agent on the desktop does it |
| [`tests/`](tests) | Example test lists, for the to-do apps for [macOS](https://github.com/hobbyworker/clean-architecture-examples/tree/main/macos-swiftui-mvvm-swiftdata) and [Windows](https://github.com/hobbyworker/clean-architecture-examples/tree/main/windows-winui-mvvm-sqlite) |
| [`install`](install) | Links `vm-test/` into `~/.claude/skills` |

## Use it

You need a Mac with Claude Code and a VM you can reach with SSH, one for each system you test on:

- macOS 15 or later. The Mac needs Xcode's command line tools.
- Windows 11 24H2 or later, with the .NET 10 SDK in the VM. The Mac needs nothing.

1. Set the VM up once: [`vm-test/vm.md`](vm-test/vm.md). The SSH names are `vm-mac` and `vm-win` here.
2. `vm-test/tools/mac/build`, and allow what the VM asks, or `vm-test/tools/windows/build`.
3. `./install`
4. In your app's folder, in Claude Code: `/vm-test the bug I just fixed`

Put a test list in your app at `docs/release-tests.md`, in the form of the example, and `/vm-test all of the test list`
goes through it. Claude also starts the skill on its own when it has changed what the app does.

## The tool alone

```sh
$ ssh vm-mac '~/vm-test/ui find TodoApp "New to-do"'
@1 AXTextField  placeholder "New to-do"  at 926,390 331x16
$ ssh vm-mac '~/vm-test/ui set TodoApp "New to-do" "Buy milk"'
set AXTextField  value "Buy milk"  placeholder "New to-do"  at 926,390 331x16
$ ssh vm-mac '~/vm-test/ui press TodoApp Add'
pressed AXButton  label "Add"  at 1265,386 48x24
$ ssh vm-mac '~/vm-test/ui texts TodoApp'
Buy milk
Not synced: the server cannot be reached. Changes stay on this device until it can.
To-dos
```

On Windows it is `ssh vm-win 'vm-test\ui find TodoWinUISQLite "New to-do"'`, with the same commands. Programs are started
with `ui run` there: what SSH starts by itself has no desktop.

## License

[MIT](LICENSE)
