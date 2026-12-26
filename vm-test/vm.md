# The VMs

What the skill needs to know about each VM. Change the names here and in `SKILL.md` if yours are different.

| VM | SSH name | Folder in the VM |
|---|---|---|
| macOS | `vm-mac` | `~/vm-test`: `ui` and `apps/` |

## macOS

### Once, on the VM's own screen

The user does this part. macOS does not let a program give itself permissions.

1. System Settings → General → Sharing → **Remote Login** on. Then, on this Mac, add the VM to `~/.ssh/config` as
   `vm-mac` and copy a key over with `ssh-copy-id vm-mac`.
2. System Settings → Lock Screen: never turn the display off, never ask for a password. A locked screen cannot be pressed.
3. On this Mac run `tools/mac/build`. It builds `ui`, copies it and asks macOS for permission. The program to allow is
   **sshd-keygen-wrapper**: whatever starts over SSH counts as that one, so the permission stays when `ui` is built again.
   - macOS 27.3 or later: System Settings → Privacy & Security → System & App Protection Override → **+** → Recently
     Requested → sshd-keygen-wrapper. Press **Override System Protections** on the left, not the blue **Choose Apps**,
     which allows only the apps you pick. Press **OK** on each item it lists, then **Allow System & App Protection
     Override**, and type the password of the VM's account.
   - Before that: turn on the switch of sshd-keygen-wrapper in Privacy & Security → Accessibility (macOS 27.0 to 27.2:
     Device Control and Data Access).

   Then `ssh vm-mac '~/vm-test/ui ask'` answers `allowed`.
4. For tests that type through an input method, such as Korean: System Settings → Keyboard → Input Sources, add it.

### Reading and pressing

- **Start with `texts`, then `find`.** `tree` shows everything and is long.
- **The same words are often there twice**: a field and the field of a dialog above it, a button and a menu item, one
  button per row. `find` numbers them, and `"Delete@2"` means the second. Look before you press.
- **`press` before `click`.** `press` asks the element itself and works in the background. `click`, `menu` and `key` go
  to the screen, so they refuse to run unless the app is in front. Bring it there with `open <path>.app`.
- **Context menus** open with `menu`. After that their items are found and pressed like buttons.
- **`set` writes a value; it does not type.** It is right for filling in a field in any language. It proves nothing
  about typing.
- **To test typing, send keys with `key`.** With an input method: put another app in front (`open -a Finder`), switch
  with `ui input 2SetKorean`, open the app, click the field, then send one key at a time. An app that already has the
  field in focus keeps the old source. Afterwards switch back with `ui input ABC`.

### Starting and stopping

- Quit with `ui key <app> q cmd` when the app must save, or `pkill -x <program>`. `open` on an app that is running only
  brings it forward: quit the old one first or you test the old build.
- An environment variable goes in with `open --env NAME=value <path>.app`.
