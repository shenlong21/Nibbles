# Server Explorer: running scripts on the server, and making them executable

status: refining
branch: feature/server-scripts

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-18) "do this one before that, see the server is ubuntu or linux based, so a way user can run the script and
  get the output, so in context menu for .sh files a run option can be there, also a way to make them to make the file
  with +x permission to be able to make executable." ("that" is the Server Explorer's next item, saving files that need
  sudo; this comes first.)

## Requirement

Approved by the owner: not yet

How others do it: Passenger has no remote files. VS Code's Remote - SSH runs a script in a terminal on the server, where
its output shows and it can be answered and stopped with Ctrl+C. WinSCP has "Execute" on a file (a command run over its
session, output in a window, no input) and a Properties dialog with the run bits. Nibbles runs a local script (F5, Run
Script) in a terminal; a Connections terminal logs in with the system's `ssh`. SSH.NET cannot run a command on the page's
own SFTP login, so running one is a second login however it is done, until the Server Explorer's item 3 (one login per
server) moves the terminal and the page onto one session.

- [ ] R1 (A1) A shell script on the page (what `Languages` names a shell script: `.sh`, `.bash`) has Run in its
  right-click menu. It runs on the server, in the script's folder, as Q1 settles, and its output shows as it comes.
- [ ] R2 (A1) A script that is executable runs as `./name`, so its first line (`#!`) chooses the interpreter; one that is
  not runs as Q2 settles. What ran is shown before its output, so it is never a guess.
- [ ] R3 (A1) While it runs it can be answered (a prompt) and stopped (Ctrl+C), and when it ends its exit code is shown;
  the output stays until closed.
- [ ] R4 (A1) Make Executable in the right-click menu adds the run bit as `chmod +x` does (Q3), for one row or many; the
  permissions column shows it at once. An executable file offers Remove Executable instead. A refusal says the server's
  words.
- [ ] R5 (A1) An open remote shell script runs with F5 (Run Script) and the editor's Run, as a local one does: it is
  saved to the server first, and an unsaved or refused save does not run the old file. (Q4)
- [ ] R6 (A1) Nothing runs without the user asking: no run on a double-click, which still opens the file. A script is
  never run with `sudo` here (that is the next item's).
- [ ] R7 (A1) Window tests against the fake server, real-server tests in WSL (a script run with its output and exit code,
  Make Executable read back as the mode), a rule test where a fault could come again, and pictures of the menu and a run
  in light and Passenger dark, looked at beside the reference.

## Questions

- Q1 Where it runs and shows its output — recommendation: in a terminal tab logged in to the connection, as a
  Connections terminal is (the system's `ssh`, the saved password given once), running `cd '<folder>' && ./'<name>'`.
  The output is live, it can be answered and stopped, colours show, and it is the same place a local script runs. It is
  a second login to the server, as opening the connection's terminal is today; the Server Explorer's item 3 will put both
  on the page's one login. The other way, a command over a second SSH.NET login with its output in a read-only panel,
  can neither be answered nor show colours, and is a second login too. — answer:
- Q2 A script that is not executable — recommendation: run with `bash ./name` and say so on the line shown first, rather
  than refusing or making it executable unasked. — answer:
- Q3 What Make Executable sets — recommendation: the run bit for each of owner, group and others that may read the file
  (a file `rw-r--r--` becomes `rwxr-xr-x`, `rw-------` becomes `rwx------`), as `chmod +x` does under the usual mask.
  Remove Executable takes all three away. — answer:
- Q4 A remote script open in the editor — recommendation: F5 and the editor's Run run it on the server (saved first). Run
  Selection is not offered for a remote file: it would have to write the selection to a file on the server. — answer:
- Q5 Arguments — recommendation: Run, and Run with Arguments… beside it, which asks one line (the same dialog as a name)
  and passes it to the script as the shell would split it. — answer:

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
