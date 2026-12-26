# The terminal's key does not open it again

status: done
branch: fix/terminal-key-reopens

## Asks

- A1 (2026-12-26) "there is a bug, when i press ctrl + ` it opens the terminal and when i press again it toggles the terminal
  and then again if i press the shortcut again, it don't open. Check that."

- A2 (2026-12-26) "terminal key is done"

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix"). R2 and R3 are the same fault, found beside it.

- [x] R1 Ctrl+` shows and hides the terminal every time, with the keys going to it and back to the editor (A1) — evidence: TerminalPanelTests.Its_key_shows_and_hides_it_every_time (failed before), Its_key_goes_to_it_where_it_shows_without_the_keys
- [x] R2 The last shell ending while the panel is away does not bring the panel back (A1) — evidence: TerminalPanelTests.A_last_shell_that_ends_while_it_is_away_leaves_it_away (failed before)
- [x] R3 With the panel away, a terminal's tab returns to it only when dropped at the editor's foot, not where the panel was (A1) — evidence: TerminalPanelTests.A_terminal_dragged_from_the_tab_bar_returns_only_at_the_editors_foot_while_the_panel_is_away (failed before)

## Design

The panel under the editor is put away by hiding its area, which leaves the terminal panel's own `IsVisible` true. The key took
that for "it shows, without the keys" and gave the keys to a terminal nobody could see. Whether it shows is now asked of the
`ToolHost` (`ITerminalsHost.PanelShown`), in all three places.

## Review

(reviewer)

## Audit

- Checked 2026-12-26: the whole suite on Windows (Release): `Nibbles.UnitTests` 779 passed, 10 skipped; `Nibbles.Tests` 890 passed,
  49 skipped; none failed.
- Not checked here: the running app by hand, Linux. The `reviewer` did not look at it.
- Closed 2026-12-26 by the owner (A2). On `main`, not in 0.1.6.
