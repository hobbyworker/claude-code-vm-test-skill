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
| [`tests/`](tests) | An example test list, for the [macOS to-do app](https://github.com/hobbyworker/clean-architecture-examples/tree/main/macos-swiftui-mvvm-swiftdata) |
| [`install`](install) | Links `vm-test/` into `~/.claude/skills` |

## Use it

You need a Mac with Xcode's command line tools, Claude Code, and a macOS 15 or later VM you can reach with SSH.

1. Set the VM up once: [`vm-test/vm.md`](vm-test/vm.md). Its SSH name is `vm-mac` here.
2. `vm-test/tools/mac/build`, and allow what the VM asks.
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

## License

[MIT](LICENSE)
