# Release tests

Done in the Linux VM with `/vm-test`. Each test says how, and what must be read afterwards. `ui` is `vm-test/ui` in the VM,
and the app is `todo-gtk-sqlite`, the program `.venv/bin/todo-gtk-sqlite` in its folder. No server is running.

| # | Test | How | Must be read | Last result |
|---|---|---|---|---|
| 1 | Opens without a server | `run` the app | The window `To-dos`, and `Not synced: the server cannot be reached.` | 2026-12-27 passed |
| 2 | Add with the button | `set` a title in `New to-do`, `press` `Add` | The title in the list, the field empty | 2026-12-27 passed |
| 3 | Type in Korean and press Enter | `front`, the field in focus, `input hangul`, keys `hangul`, `g k s r m f`, then `enter` once | `한글` once in the list, the field empty | 2026-12-27 passed |
| 4 | An empty title is refused | One space in `New to-do`, `press` `Add` | `Write a title of 1 to 200 characters.`, and the list as before | 2026-12-27 passed |
| 5 | Mark as done | `press` `Mark as done` of a row | That row has `Mark as not done` | 2026-12-27 passed |
| 6 | Rename | `press` `Rename` of a row, `set` the field of the dialog, `press` `Save` | The new title, not the old one | 2026-12-27 passed |
| 7 | Delete | `press` `Delete` of a row | The title is gone, the others are there | 2026-12-27 passed |
| 8 | Still there after a restart | Quit with Alt+F4, `run` again | The same titles, and the same ones done | 2026-12-27 passed |
