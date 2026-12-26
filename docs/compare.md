# Beside other editors

## What each does out of the box

As of December 2026. "Extension" and "plugin" mean it can, once you add one.

| | Nibbles | VS Code | Notepad++ |
|---|---|---|---|
| Built as | native (.NET, Avalonia) | Electron (a browser engine) | native (Win32) |
| Windows / Linux / macOS | yes / yes / not yet | yes / yes / yes | yes / no / no |
| PowerShell and Bash problems, completion, Go to Definition | built in, server installed on asking | extension | plugin (NppLspClient) |
| Terminal | built in | built in | plugin (NppExec, a console) |
| Git: commit, push, diffs, history | built in | built in | plugin |
| Edit a server's files over SSH | built in (SFTP) | extension (Remote - SSH) | plugin (NppFTP) |
| Markdown preview | built in | built in | plugin |
| Licence | MIT | MIT source, Microsoft licence for the download | GPL |

In Nibbles, the Bash server comes from npm and needs Node.js, and Bash's problems come from ShellCheck, where you have it
on your path.

## Measured

| | Nibbles 0.1.6 | VS Code 1.151.1 |
|---|---|---|
| Start, until the window shows the folder | 0.6 s | 1.3 s |
| Memory, 10 s later | 159 MB, in 1 process | 1,419 MB, in 11 processes |
| Windows installer | 93 MiB | 250 MiB |

Measured on 2026-12-26.

Start and memory were measured on one laptop (Intel Core i5-1335U, 32 GB, Windows 11) by `scripts/measure.ps1`. Each
program opens the same text file with a fresh profile and no extensions. The figure is the middle of five starts after a
warm-up; memory is every process's private memory, added up. The installers' sizes are the files' own: Nibbles'
`Setup.exe` for 0.1.6, and the size VS Code's download server gives for its 1.151.1 user installer. Your numbers will differ.
