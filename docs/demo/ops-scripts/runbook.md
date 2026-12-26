# Disk space runbook

What to do when `Get-DiskReport.ps1` says a disk is low. Every server here is made up.

## Thresholds

| Disk | Warn below | Act below |
|---|---|---|
| `/` | 15% | 5% |
| `/var/log` | 15% | 10% |
| Data disks | 10% | 5% |

## Steps

- [x] Run `./Get-DiskReport.ps1` and note the servers marked **LOW**
- [x] Check the largest folders: `du -xh --max-depth=1 /var/log | sort -h`
- [ ] Rotate or compress old logs (`backup.sh` keeps a copy first)
- [ ] For web logs, keep 14 days and compress: `/etc/logrotate.d/nginx` (`web01/logrotate.d/nginx` here)
- [ ] If it is a data disk, open a ticket to grow it

> Never delete a database's files by hand: ask the database team.

## Who to call

1. The on-call admin, in `#ops-alerts`
2. The team lead, if nothing moves in an hour
