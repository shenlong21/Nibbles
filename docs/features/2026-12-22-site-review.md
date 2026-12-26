# The site's review

status: done
branch: fix/site-review

## Asks

- A1 (2026-12-22) "i have made a static site for the repo [...] check that for any enhancements and how does it overall looks
  like."
- A2 (2026-12-22) Of what the review listed: "fix the previous listed and the other two in separate branch". (The app's fault
  among them is `2026-12-22-source-control-tabs.md`.)

## Requirement

Fixes: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 No picture shows a person's name, home folder or real address. (A2) — evidence: the hero, Server Explorer and social
  pictures taken again, headless, past `Private.Check`, and looked at
- [x] R2 No note to ourselves ("TODO") shows, and no claim goes past the app (one connection, dragging out, sudo). (A2) — evidence: the
  page's text searched; the claims read against `docs/STATUS.md`
- [x] R3 The Linux command unpacks into a folder of its own, and the download buttons give the files. (A2) — evidence: the
  published archive's listing (no top folder); each file's address answers 200
- [x] R4 The hero shows the app, and VS Code's memory beside Nibbles'. (A2) — evidence: looked at, 1440 and 375 wide
- [x] R5 A menu on a phone; the install box keeps its Copy button; the system's light or dark from the first frame. (A2) — evidence:
  looked at, 375 wide and light
- [x] R6 Nothing is asked of another host. (A2) — evidence: the browser's list of requests holds only the site's own
- [x] R7 The small things, listed here. (A2) — evidence: looked at. They are the tour under the header, the transfer starting
  at 0%, each server its own files, the code's indentation, the links' contrast, the labels' size, WebP pictures.

## Audit

- Merged to `main` 2026-12-22 (1e4f194). Closed 2026-12-25; the `reviewer` did not look at it.
- Checked in Chromium alone, on Windows, served locally. Not in Firefox or Safari. The Linux command was not run.
- Nothing of the app changed, so its suite was not run on this branch.
- The old pictures stay in Git's history until it is rewritten, which is the owner's to decide.
- `git.webp` still shows the tabs' fault fixed on `fix/source-control-tabs`.
