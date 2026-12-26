# How updates work

Nibbles asks GitHub for the list of releases when it starts and once a day, sending nothing but its name and version.
Drafts and pre-releases are not offered. What it finds is shown in the status bar.

- **The copy installed by the Windows `Setup.exe`** downloads a newer release by itself and checks it against the
  release's SHA-256. It is installed when you close Nibbles, or when you press "Restart to update" in the status bar. With
  other Nibbles windows open, it waits for the last one to close.
- **The portable zip and the Linux copy** only say that a newer release is out. Click the words to open its page.

**Settings** turns the checks off. **Help, Check for Updates** asks at once.

To try an update before it is released, see [CONTRIBUTING.md](../CONTRIBUTING.md).
