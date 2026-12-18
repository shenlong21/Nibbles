# Lessons

What was learned the hard way, and how the app has been looked at. Read the part you need when you need it.

## Looking at the app
- Passenger's MCP drives the built app: `run` with a file argument, then `app_screenshot`, `app_click`, `app_key` by control
  or by coordinates. Coordinates are in the window's units, not the screenshot's pixels when the window is scaled (the
  screenshot's note gives the ratio). Typing into a popup: send letters with `app_key`; `app_type` closes the palette.
- Run with `NIBBLES_HOME` set to a scratch folder, and a scratch folder as the argument. If the real settings are used, back
  up `%APPDATA%\Nibbles\settings.json` and `session.json` first and restore them after.
- A dialog opened by the app is a separate window: list windows, then act on it by its id. A combo box's popup is not in the
  tree; move through it with the arrow keys and Enter.
- The tool cannot move a real pointer, so hover by pointer cannot be tested (Ctrl+Q shows the same card at the caret).
- Test material: a scratch folder with a `.ps1`, a `.sh` and a small Git repository with one modified file.
- A running copy of Nibbles locks the Debug build (`MSB3027` on `nibbles.exe`): test with `-c Release` meanwhile; never
  kill it.

## Learned the hard way
- PowerShell Editor Services does not answer over its standard streams when started as here; it works over a named pipe
  (`-LanguageServicePipeName`). Bash, YAML and JSON use stdio. Servers may declare capabilities late or not at all: ask only
  for what `Has(...)` says.
- A `JsonNode` taken from a response has a parent: copy it before putting it in another array. A server's failure is told
  in the status bar, never allowed to end the window (`IsServerFault`).
- Avalonia: style selectors match the exact type (a subclass needs `StyleKeyOverride`); a popup is outside the styled tree;
  a custom `ThemeVariant` cannot key a `FluentTheme` palette; theme dictionaries are replaced in code to switch themes live.
- A headless window test that builds its own window closes it in a `finally`: a window left open when a check fails is
  drawn again as the run ends, and its editor's text shaping (HarfBuzz) ends the test host with an access violation and a
  Windows error dialog on the owner's screen (seen 2026-12-16, `RemoteTabTests`). Work a test leaves queued (a recolour
  after a tab changed language) does the same in Avalonia's reset between tests, so `Headless.Run` runs the queue before
  a test ends (seen 2026-12-17). A test that crashes the host is not run again in a loop: each run is a dialog for the owner.
- `LargeText` exists because AvaloniaEdit laid out whole lines (about 1 s and 80 MB per million characters of one line).
- The editor's background work needs `BackgroundWork.Install` with a UI-thread post, or a paste ends the process.
- Text with backslashes or newlines written by a script is mangled (`\n` becomes a real line break, CRLF files do not
  match): edit with the Edit and Write tools.
- Installed language servers live in `%LOCALAPPDATA%\Nibbles\servers` and are the user's.
- A terminal hands its environment on to its shell, and PowerShell honours `NO_COLOR`: a runner that set it (an agent's
  PowerShell does, the agent's Bash does not) made every script in a test or a picture print in the default colour, which
  looked like a race. `Headless` takes `NO_COLOR` away for the window tests. To see what a shell really wrote, write the
  pseudo-console's bytes to a file before reading the screen (seen 2026-12-17, the README pictures).
