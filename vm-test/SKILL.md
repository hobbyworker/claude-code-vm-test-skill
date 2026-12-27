---
name: vm-test
description: >-
  Runs the app in a test VM, presses it like a user and reads what it shows, to check a bug that was just
  fixed, a feature, or the tests in docs/release-tests.md. Use when the user says "check it in the VM",
  "run the app and see" or "/vm-test", and when a change to what the app does is finished. Always do this
  before asking the user to try the app.
argument-hint: "[what to check]"
allowed-tools:
  - Bash(ssh vm-mac *)
  - Bash(rsync -a --delete * vm-mac:vm-test/apps/)
  - Bash(ssh vm-win *)
  - Bash("${CLAUDE_SKILL_DIR}/tools/windows/send" *)
  - Bash(ssh vm-linux *)
  - Bash(rsync -a --delete * vm-linux:vm-test/apps/)
---

# Test the app in a VM

What to check: $ARGUMENTS

If that is empty, check what was changed last: read the diff and test what a user would notice.

1. **Read [vm.md](vm.md)**, the part about the app's OS: how to press things and what goes wrong. Then see whether the VM
   is ready. If it is, set nothing up again.
   - macOS: `ssh vm-mac '~/vm-test/ui ask'` answers `allowed`.
   - Windows: `ssh vm-win 'vm-test\ui front'` answers with the window in front.
   - Linux: `ssh vm-linux 'vm-test/ui input'` answers with the input sources.
2. **Decide first, then touch the app.** For each test write down the steps and the value that must appear. A test that
   is already in the app's `docs/release-tests.md` is done the way it says there.
3. **Put the app in the VM.** Quit the old one there first.
   - macOS: build it on this Mac, copy it and open it: `rsync -a --delete <path>/<App>.app vm-mac:vm-test/apps/`, then
     `ssh vm-mac 'open ~/vm-test/apps/<App>.app'`.
   - Windows: `"${CLAUDE_SKILL_DIR}/tools/windows/send" <app folder>` copies the source. Build it there and start it with
     `ui run`: vm.md has the commands.
   - Linux: copy the source and start it with `ui run`: vm.md has the commands.
4. **Test.** Read, press, read again. `ui` without arguments lists its commands.
5. **Report** one line per test: passed, failed or not possible, and the value you read that shows it.
6. **Write it down.** Put the date and the result in `docs/release-tests.md`, and add the tests you made up.

## Rules

- **Judge by what the app shows after the press**, never by the press itself. `pressed` only means that the message was
  sent. If the value is not there yet, wait a second and read once more.
- **A test that fails is a result.** Report it with what you expected and what you read. Do not change the steps until it
  passes, and do not fix the app unless you were asked to.
- **Test in the VM only.** Never open, press or type on this Mac: the user is working on it.
- **The user does two things only**: passwords and permission switches on the VM's screen, and devices or accounts you
  cannot reach. Ask for one at a time and say where to click. Everything else is yours.
- **Leave the VM as you found it**: remove what the tests added and put the keyboard input back. The tools and the app stay.
