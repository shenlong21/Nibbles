# Server Explorer: running scripts on the server, and making them executable

status: approved
branch: feature/server-scripts

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-18) "do this one before that, see the server is ubuntu or linux based, so a way user can run the script and
  get the output, so in context menu for .sh files a run option can be there, also a way to make them to make the file
  with +x permission to be able to make executable." ("that" is the Server Explorer's next item, saving files that need
  sudo; this comes first.)
- A2 (2026-12-18) On Q1 to Q5. Q1: "In a terminal tab". Q2: "if the file does not have executable permissions then run
  option will not be available, the option will be add +x permission and then run". Q3: "+x where readable". Q4 and Q5:
  "For the F5, nudge the user ones that the script will run on the server not on his local machine. For the arguments,
  asking argument everytime is bad UX, user should be able to add the arguments. There can be one option to add argument
  on the top right of the editor in page breadcrum, and when any arguements are set, then there will be a info for user
  that the script will run with the arguemnts: Arguemtns and a clear button too." (with "F5 on an open remote script" and
  "Run with Arguments…" both chosen).
- A3 (2026-12-18) On R1 to R9: "R1 the run and the make executable and run, those are context menu items. the nudge is
  for the remote scripts everytime, and user can disable those per server. Approve with these changes." R1, R2 and R6
  amended to match.

## Requirement

Approved by the owner: 2026-12-18 ("Approve with these changes", A3)

How others do it: Passenger has no remote files. VS Code's Remote - SSH runs a script in a terminal on the server, where
its output shows and it can be answered and stopped with Ctrl+C. WinSCP has "Execute" on a file (a command run over its
session, output in a window, no input) and a Properties dialog with the run bits. Nibbles runs a local script (F5, Run
Script) in a terminal; a Connections terminal logs in with the system's `ssh`. SSH.NET cannot run a command on the page's
own SFTP login, so running one is a second login however it is done, until the Server Explorer's item 3 (one login per
server) moves the terminal and the page onto one session.

- [ ] R1 (A1, A2) A shell script on the page (what `Languages` names a shell script: `.sh`, `.bash`) that is executable
  has Run as an item of its right-click (context) menu (A3). It runs on the server in a terminal tab logged in to the connection, as a Connections
  terminal is, in the script's folder, as `./name`, so its first line (`#!`) chooses the interpreter. What ran (folder,
  command, arguments) is shown before its output.
- [ ] R2 (A2, A3) A shell script that is not executable has no Run: its right-click (context) menu has Make Executable
  and Run in Run's place, which adds the run bit (as R4) and then runs it as R1. (Q2)
- [ ] R3 (A1) While it runs it can be answered (a prompt) and stopped (Ctrl+C), and when it ends its exit code is shown;
  the output stays until the tab is closed.
- [ ] R4 (A1, A2) Make Executable in the right-click menu adds the run bit for each of owner, group and others that may
  read the file, as `chmod +x` does (Q3), for one row or many; the permissions column shows it at once. An executable file
  offers Remove Executable instead, which takes all three away. A refusal says the server's words.
- [ ] R5 (A1, A2) An open remote shell script runs with F5 (Run Script) and the editor's Run, as a local one does: saved
  to the server first, and an unsaved or refused save does not run the old file. One that is not executable asks to make
  it so first, as R2. Run Selection is not offered for a remote file. (Q4)
- [ ] R6 (A2, A3) Every run of a remote script (the page's Run and Make Executable and Run, F5, the editor's Run) first
  tells the user it runs on the server (named), not on this computer, and asks Run or Cancel, with "Don't ask again for
  this server". That choice is kept with the connection (across restarts) and can be turned back on in the connection's
  settings.
- [ ] R7 (A2) Arguments are set, not asked at each run: a button at the right of a remote script's path bar (above the
  editor) sets them in one line, kept for that file on that server while the window is open. While any are set, a notice
  over the editor says "Runs with arguments: …" with a Clear button. Every run of that file (the page's menu, F5, Make
  Executable and Run) passes them, split as the shell would. The page's menu has Set Arguments… for the same. (Q5)
- [ ] R8 (A1) Nothing runs without the user asking: no run on a double-click, which still opens the file. A script is
  never run with `sudo` here (that is the next item's).
- [ ] R9 (A1) Window tests against the fake server, real-server tests in WSL (a script run with its output and exit code,
  Make Executable read back as the mode), a rule test where a fault could come again, and pictures of the menu and a run
  in light and Passenger dark, looked at beside the reference.

## Questions

- Q1 Where it runs and shows its output — recommendation: in a terminal tab logged in to the connection, as a
  Connections terminal is (the system's `ssh`, the saved password given once), running `cd '<folder>' && ./'<name>'`.
  The output is live, it can be answered and stopped, colours show, and it is the same place a local script runs. It is
  a second login to the server, as opening the connection's terminal is today; the Server Explorer's item 3 will put both
  on the page's one login. The other way, a command over a second SSH.NET login with its output in a read-only panel,
  can neither be answered nor show colours, and is a second login too. — answer: as recommended (owner, 2026-12-18)
- Q2 A script that is not executable — recommendation: run with `bash ./name` and say so on the line shown first, rather
  than refusing or making it executable unasked. — answer: no Run for it; Make Executable and Run instead (A2, R2)
- Q3 What Make Executable sets — recommendation: the run bit for each of owner, group and others that may read the file
  (a file `rw-r--r--` becomes `rwxr-xr-x`, `rw-------` becomes `rwx------`), as `chmod +x` does under the usual mask.
  Remove Executable takes all three away. — answer: as recommended (owner, 2026-12-18)
- Q4 A remote script open in the editor — recommendation: F5 and the editor's Run run it on the server (saved first). Run
  Selection is not offered for a remote file: it would have to write the selection to a file on the server. — answer: yes, with a
  nudge the first time that it runs on the server (A2, R5, R6)
- Q5 Arguments — recommendation: Run, and Run with Arguments… beside it, which asks one line (the same dialog as a name)
  and passes it to the script as the shell would split it. — answer: not asked at each run; set from a button in the
  path bar, shown in a notice with Clear while set (A2, R7)

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
