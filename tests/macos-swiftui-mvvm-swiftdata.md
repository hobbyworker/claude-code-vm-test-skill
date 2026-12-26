# Release tests

Done in the macOS VM with `/vm-test`. Each test says how, and what must be read afterwards. `ui` is `~/vm-test/ui` in the
VM, and the app is `TodoApp`. No server is running.

| # | Test | How | Must be read | Last result |
|---|---|---|---|---|
| 1 | Opens without a server | `open` the app | The window `To-dos`, and `Not synced: the server cannot be reached.` | 2026-12-26 passed |
| 2 | Add with the button | `set` a title in `New to-do`, `press` `Add` | The title in the list, the field empty | 2026-12-26 passed |
| 3 | Type in Korean and press Return | Finder in front, `input 2SetKorean`, `open` the app, `click` the field, keys `g k s r m f`, then `return` once | `한글` once in the list, the field empty | 2026-12-26 passed |
| 4 | An empty title is refused | One space in `New to-do`, `press` `Add` | `Write a title of 1 to 200 characters.`, and the list as before | 2026-12-26 passed |
| 5 | Mark as done | `press` `Mark as done` of a row | That row has `Mark as not done` | 2026-12-26 passed |
| 6 | Rename | `menu` on the title, `press` `Rename`, `set` the field of the dialog, `press` `Save` | The new title, not the old one | 2026-12-26 passed |
| 7 | Delete | `menu` on the title, `press` `Delete` | The title is gone, the others are there | 2026-12-26 passed |
| 8 | Still there after a restart | Quit with ⌘Q, `open` again | The same titles, and the same ones done | 2026-12-26 passed |
