# The VMs

What the skill needs to know about each VM. Change the names here and in `SKILL.md` if yours are different.

| VM | SSH name | Folder in the VM |
|---|---|---|
| macOS | `vm-mac` | `~/vm-test`: `ui` and `apps/` |
| Windows | `vm-win` | `vm-test` in the user's folder, where SSH starts: `ui.exe` and `apps\` |
| Linux | `vm-linux` | `vm-test` in the user's folder, where SSH starts: `ui` and `apps/` |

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

## Windows

### Once, on the VM's own screen

The user does this part, up to the key. The VM needs Windows 11 24H2 or later.

1. In a PowerShell that runs as administrator, install the SSH server and let this Mac in. The rule that comes with the
   server answers on private networks only, and Windows takes the network of a VM for a public one.

   ```powershell
   Add-WindowsCapability -Online -Name OpenSSH.Server~~~~0.0.1.0
   Set-Service sshd -StartupType Automatic
   Start-Service sshd
   Set-NetFirewallRule -Name OpenSSH-Server-In-TCP -Profile Any -RemoteAddress LocalSubnet
   ```
2. Add the VM to `~/.ssh/config` on this Mac as `vm-win`. The public key of an administrator, which the first account is,
   goes into `C:\ProgramData\ssh\administrators_authorized_keys`, not into the user's folder. From this Mac, with the
   password of the account this once: `scp ~/.ssh/<key>.pub vm-win:C:/ProgramData/ssh/administrators_authorized_keys`.
   SSH ignores that file while anyone but the administrators and the system can open it, so close it in the VM. The two
   numbers mean them, whatever the language of Windows:

   ```powershell
   icacls C:\ProgramData\ssh\administrators_authorized_keys /inheritance:r /grant '*S-1-5-32-544:F' '*S-1-5-18:F'
   ```
3. Settings → System → Power: never turn the screen off, never sleep. After every restart somebody has to sign in.
   Without a signed-in user there is no desktop to press.
4. The .NET 10 SDK: `winget install Microsoft.DotNet.SDK.10`, then `Restart-Service sshd` so that SSH finds it.
5. On this Mac run `tools/windows/build`. It builds `ui.exe` in the VM and answers with the window in front.

### Building and starting

- After `send`, the app's folder is `vm-test\apps\<folder name>`. Build it over SSH, with `x64` instead of `ARM64` on an
  Intel or AMD VM: `ssh vm-win 'dotnet build vm-test\apps\<folder>\<project> -p:Platform=ARM64 -v quiet'`.
- **Start it with `ui run <path>.exe`, never with SSH alone.** What SSH starts has no desktop: a WinUI app stops at once,
  others stay alive without a window.
- Quit it with `ui key <app> f4 alt`, before a build too: Windows does not replace the file of a running program.

### Reading and pressing

- `ui` is the same as on macOS, and `<app>` is the name of the program without `.exe`. It passes the command to an agent
  on the desktop and starts that agent itself. `nobody is signed in` means that the user has to sign in on the VM's screen.
- Quote the whole command with `'` and words with a space inside it with `"`. One connection can carry several commands:
  `ssh vm-win 'vm-test\ui press App Add; vm-test\ui texts App'`.
- When PowerShell itself reads what `ui` says, into a variable or through a pipe, start the command with
  `[Console]::OutputEncoding = [Text.Encoding]::UTF8;`. Otherwise every letter that is not English arrives broken.
- **The same words are often there twice**: a row of a list and the text in it, one button per row. `find` numbers them, and
  the type at the end chooses: `ui find App "Buy milk" Text`.
- **A long list has only the rows near the visible ones.** For the others `not found` proves nothing: `click` a row, send
  `ui key <app> end` (or `next`, a page down), and read again.
- **When a dialog is open, its elements come first.** The field of the dialog is `@1`, the one behind it `@2`.
- **`press` and `set` work in the background.** `click`, `menu` and `key` go to the window in front. Bring the app there with
  `ui front <app>`.
- **To test typing, send keys with `key`**, one at a time. For Korean and other input methods: `click` the field, then
  `ui input on`. A new window starts with it off. Afterwards `click` the field again and `ui input off`: every field
  remembers its own.

## Linux

For GNOME. It was tried on Fedora Workstation 45, which comes with everything `ui` needs.

### Once, on the VM's own screen

The user does this part. The names are those of GNOME's Settings.

1. System → **Secure Shell** on. Then, on this Mac, add the VM to `~/.ssh/config` as `vm-linux` and copy a key over with
   `ssh-copy-id vm-linux`.
2. Privacy & Security → Screen Lock: Blank Screen Delay to never, Automatic Screen Lock off. Power: Automatic Suspend off.
3. System → Users → Automatic Login on. Without a signed-in user there is no desktop to press.
4. For tests that type through an input method, such as Korean: Keyboard → Input Sources, add it.
5. On this Mac run `tools/linux/copy`. It copies `ui` and answers with the input sources. There is no permission to give.

### Copying and starting

- Copy the source without what was made from it on this Mac, and make that in the VM. For an app in Python:

  ```sh
  rsync -a --delete --exclude .venv --exclude __pycache__ <app folder> vm-linux:vm-test/apps/
  ssh vm-linux 'cd vm-test/apps/<folder> && python3 -m venv --system-site-packages .venv && .venv/bin/pip install -q -e .'
  ```
- **Start it with `ui run <program>`.** With SSH alone an app for X11 finds no display, and a Qt app cannot be read. `ui run`
  also waits for the window and says what the program printed when there is none. `<app>` is the name of the file that
  was run.
- An environment variable goes in with `ui run NAME=value <program>`.
- Quit it with `ui key <app> f4 alt` when the app must save, or `ui stop <app>`.

### Reading and pressing

- `ui` is the same as on macOS, without `click` and `menu`: on Wayland no program knows where on the screen a window is.
- **The same words are often there twice**: a row of a list and the label in it, one button per row. `find` numbers them, and
  the role at the end chooses: `ui find <app> "Buy milk" label`.
- **When a dialog is open, its elements come last.** The field behind it is `@1`, the one of the dialog `@2`. The elements
  behind it can still be pressed, though a user could not: close the dialog first.
- **Being read is not being seen.** Rows that are scrolled out of view are read like the others. To see what a user sees,
  `ui shot vm-test/shot.png`, copy it here with `scp` and look at it. Delete it afterwards.
- `press` and `set` work in the background. `key` goes to the window in front. Bring the app there with `ui front <app>`.
- **To move to a field, send `tab`**, or `tab shift` to go back, until `ui find` shows the field as `focused`.
- **To test typing, send keys with `key`**, one at a time. For Korean: `ui input hangul`, then `ui key <app> hangul` once,
  since the source always starts with English letters. Afterwards switch back with `ui input us`.
