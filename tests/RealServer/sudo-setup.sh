#!/bin/bash
# sudo-setup.sh: one-time setup of the real-server sudo tests (tests/Nibbles.Tests/SudoServerTests.cs).
#
# Run it once, from your own user, with sudo, in the Linux where the tests run (WSL Ubuntu, or a CI runner):
#
#     sudo bash tests/RealServer/sudo-setup.sh
#
# Without it those tests are skipped, saying so; everything else is tested against the in-memory server.
#
# WHAT IT DOES (and nothing else):
#   1. Makes three local test users, with no shell login except by the key a test gives them:
#        nibbles-nopw     may use sudo with no password        (NOPASSWD: ALL)
#        nibbles-pw       may use sudo with a password         (a random one, kept for the tests, see below)
#        nibbles-nosudo   may not use sudo at all
#   2. Writes /etc/sudoers.d/nibbles-users: those three users' rules, and one line that lets YOU (the user who ran sudo) run
#      the helper below as root with no password, and nothing else. It is checked with `visudo -c -f` before it is put in place.
#   3. Installs /usr/local/sbin/nibbles-sudo-fixture (from tests/RealServer/nibbles-sudo-fixture beside this file), owned by
#      root so no one can change it: the fixed-verb helper that lays out the test files, starts and stops a throwaway sshd on
#      127.0.0.1 for each test user, and prints a test file. It takes no path and no command.
#   4. Runs the helper's `reset`, which makes /srv/nibbles-sudo (root-owned test files) and /etc/sudoers.d/nibbles-test (one
#      harmless line, also checked with visudo first). The sudo tests save over these, never over a real file.
#   5. Writes nibbles-pw's password, once, to ~/.config/nibbles-tests/sudo-password of the user who ran sudo (mode 600).
#
# WHAT TO KNOW FIRST: nibbles-pw has a real password and full sudo, so whoever reads that file is root here, and so are you
# through the helper and nibbles-nopw. If this Linux runs an sshd of its own, it should not let people log in with a password:
#     sudo sshd -T | grep -i passwordauthentication
#
# WHAT IT NEVER DOES: write /etc/sudoers (it only reads it, to check that /etc/sudoers.d is included), touch a file you made, or
# open a port beyond 127.0.0.1.
#
# HOW TO UNDO IT (from Windows; from Linux drop the `wsl -d Ubuntu-24.04 -u root` part and use sudo):
#     wsl -d Ubuntu-24.04 -u root rm -f /etc/sudoers.d/nibbles-test /etc/sudoers.d/nibbles-users /usr/local/sbin/nibbles-sudo-fixture
#     wsl -d Ubuntu-24.04 -u root rm -rf /srv/nibbles-sudo /run/nibbles-sudo
#     wsl -d Ubuntu-24.04 -u root userdel -r nibbles-nopw
#     wsl -d Ubuntu-24.04 -u root userdel -r nibbles-pw
#     wsl -d Ubuntu-24.04 -u root userdel -r nibbles-nosudo
#     rm -rf ~/.config/nibbles-tests

set -eu
umask 022
PATH=/usr/sbin:/usr/bin:/sbin:/bin
export PATH

die() {
    echo "sudo-setup: $*" >&2
    exit 1
}

[ "$(id -u)" -eq 0 ] || die "run it with sudo: sudo bash tests/RealServer/sudo-setup.sh"
tester=${SUDO_USER:-}
{ [ -n "$tester" ] && [ "$tester" != root ]; } || die "run it with sudo from your own user (not from a root shell)"
here=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
[ -f "$here/nibbles-sudo-fixture" ] || die "nibbles-sudo-fixture is not beside this file"
helper=/usr/local/sbin/nibbles-sudo-fixture

# /etc/sudoers is only read: the files below are only useful if it includes /etc/sudoers.d.
if ! grep -Eq '^[#@]includedir[[:space:]]+/etc/sudoers\.d' /etc/sudoers; then
    die "/etc/sudoers does not include /etc/sudoers.d, so nothing here would take effect; it was not changed"
fi
command -v visudo >/dev/null || die "visudo is not installed"
getent group adm >/dev/null || die "there is no group adm (the tests give a file to it)"

# 1. The users. A star in the password field means "no password login" without locking the account, which sshd would refuse.
for user in nibbles-nopw nibbles-pw nibbles-nosudo; do
    if ! id "$user" >/dev/null 2>&1; then
        useradd --create-home --shell /bin/bash "$user"
    fi
done
usermod --password '*' nibbles-nopw
usermod --password '*' nibbles-nosudo

# 5. nibbles-pw's password: made once, kept for the tests to read, never printed.
tester_home=$(getent passwd "$tester" | cut -d: -f6)
passfile="$tester_home/.config/nibbles-tests/sudo-password"
if [ ! -s "$passfile" ]; then
    install -d -o "$tester" -g "$(id -gn "$tester")" -m 0700 "$tester_home/.config" "$tester_home/.config/nibbles-tests"
    (umask 077 && head -c 48 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 24 >"$passfile")
    chown "$tester" "$passfile"
    chmod 0600 "$passfile"
fi
printf 'nibbles-pw:%s\n' "$(cat "$passfile")" | chpasswd

# 3. The helper.
install -o root -g root -m 0755 "$here/nibbles-sudo-fixture" "$helper"

# 2. The sudoers file for the test users and for you. A name with a dot is one sudo never reads, so it is checked first and
# only then moved to its real name.
made=/etc/sudoers.d/.nibbles-users.new
# The classic sudo asks a user with no rule for a password before it refuses; this has it say so at once. sudo-rs (Ubuntu
# 26.04) always does, and its visudo refuses the setting, which it does not know.
case "$(visudo --version 2>&1)" in
    visudo-rs*) refuse_at_once="# (sudo-rs refuses a user with no rule at once, with no setting.)" ;;
    *) refuse_at_once='Defaults:nibbles-nosudo !authenticate' ;;
esac
cat >"$made" <<EOF
# Written by tests/RealServer/sudo-setup.sh for Nibbles' sudo tests. Remove it with the other files that script lists.
nibbles-nopw ALL=(ALL) NOPASSWD: ALL
nibbles-pw ALL=(ALL) ALL
# The user with no rule is told so at once, without being asked for a password first.
$refuse_at_once
# You may run the fixture helper as root, with no password, and nothing else.
$tester ALL=(root) NOPASSWD: $helper
EOF
chown root:root "$made"
chmod 0440 "$made"
if ! visudo -c -f "$made" >/dev/null; then
    rm -f "$made"
    die "visudo did not accept the sudoers file for the tests, so nothing was put in place"
fi
mv -f "$made" /etc/sudoers.d/nibbles-users

# 4. The test files (the helper checks /etc/sudoers.d/nibbles-test with visudo too).
"$helper" reset

echo "sudo-setup: done. Users nibbles-nopw, nibbles-pw and nibbles-nosudo, $helper and /srv/nibbles-sudo are in place."
echo "sudo-setup: the real-server sudo tests now run: dotnet test tests/Nibbles.Tests --filter FullyQualifiedName~SudoServerTests"
