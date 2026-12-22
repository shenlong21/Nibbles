using System.Globalization;
using System.Text;

namespace Nibbles.Core.Remote;

/// <summary>The step of the root script that failed. Each has an exit code of its own, which sudo never uses (its refusals are
/// exit 1 with <c>sudo:</c> lines), so the two are never confused. The numbers are also in <see cref="SudoCommand.Script"/>.</summary>
public enum SudoStep
{
    /// <summary>Copying the private copy beside the target.</summary>
    Copy = 71,

    /// <summary>Giving the new file the target's owner and group.</summary>
    Owner = 72,

    /// <summary>Giving it the target's mode.</summary>
    Mode = 73,

    /// <summary>The new file is not the copy.</summary>
    Compare = 74,

    /// <summary>Swapping it over the target.</summary>
    Swap = 75,

    /// <summary>Making the backup of a file to be written in place.</summary>
    Backup = 76,

    /// <summary>Writing over the file in place.</summary>
    Write = 77,

    /// <summary>Cutting the file to its length.</summary>
    Length = 78,

    /// <summary>Working out where a target really is, or finding it is no longer what the program looked at.</summary>
    Resolve = 79,

    /// <summary><c>visudo</c> refused a sudoers file, alone or with the rest of the configuration.</summary>
    Check = 80,

    /// <summary>The server has no <c>visudo</c>, so a sudoers file cannot be checked.</summary>
    NoVisudo = 81,

    /// <summary>Holding a file to be written in place by a hard link to it, which its folder or file system does not allow.</summary>
    Hold = 82,
}

/// <summary>What sudo, or the root script, answered.</summary>
public enum SudoAnswer
{
    Done,

    /// <summary>A password is required and none was sent.</summary>
    NeedsPassword,

    /// <summary>The password was not accepted.</summary>
    WrongPassword,

    /// <summary>This login may not use sudo (or not for this): the server's own line is the words.</summary>
    NotAllowed,

    /// <summary>sudo needs a terminal (<c>requiretty</c>).</summary>
    NeedsTty,

    /// <summary>The server has no sudo.</summary>
    NoSudo,

    /// <summary>A step of the root script failed: the step, and the failing command's words.</summary>
    StepFailed,

    /// <summary>Anything else: the last <c>sudo:</c> line, or the last line said.</summary>
    Failed,

    /// <summary><c>visudo</c> refused a sudoers file: its message, with its line, on the target's name.</summary>
    CheckFailed,

    /// <summary>A sudoers file cannot be checked: the server has no <c>visudo</c>.</summary>
    NoVisudo,

    /// <summary>The person did not give the password.</summary>
    Cancelled,
}

/// <summary>What <see cref="SudoCommand.Read"/> made of an answer.</summary>
/// <param name="Answer">The kind of answer.</param>
/// <param name="Words">The server's words where it has them (never sudo's lecture).</param>
/// <param name="Step">Where the root script stopped, for <see cref="SudoAnswer.StepFailed"/>.</param>
public sealed record SudoReply(SudoAnswer Answer, string Words = "", SudoStep? Step = null);

/// <summary>
/// The lines that run as root, and how sudo's answers are read. Every sudo call of the program is made here (a rule test holds
/// it): the script is a constant, every path an argument, each quoted, and no builder takes the password, which only goes to
/// sudo's standard input. <c>env LC_ALL=C</c> keeps sudo's words readable and makes the line work under any login shell.
/// </summary>
public static class SudoCommand
{
    private const string Prefix = "env LC_ALL=C sudo ";
    private const string NoPasswordFlags = "-n -- ";
    private const string PasswordFlags = "-S -p '' -- ";

    /// <summary>The kinds of put, the script's seventh argument.</summary>
    private const string Swap = "swap", InPlace = "inplace";

    // The exit codes of SudoStep, as the script writes them (a const string cannot hold a number: a test holds them equal).
    private const string CopyExit = "71", OwnerExit = "72", ModeExit = "73", CompareExit = "74", SwapExit = "75";
    private const string BackupExit = "76", WriteExit = "77", LengthExit = "78", ResolveExit = "79", CheckExit = "80", NoVisudoExit = "81", HoldExit = "82";

    /// <summary>What the script's private folder adds to the name it is given.</summary>
    private const string RoomSuffix = ".d";

    /// <summary>The root script, on one line (csh cannot read a quoted line break), with no single quote, backslash or
    /// <c>!</c> in it, so it passes as one word through sh, csh and fish. It finishes after a drop (it ignores HUP and PIPE and
    /// says nothing on standard output) and reads no leftover input.
    /// The target's folder may be one that others can write, and the target may be turned into a link while the person types
    /// the password, so the script acts only on what the program looked at. A file the program saw as a plain file is replaced
    /// at its own name (a rename onto a name replaces a link there and follows nothing; one there already is refused). A link
    /// is written through only where it still leads where root found it before the save (<c>expect</c>), through <c>held</c>,
    /// a hard link in the room to the file itself, whose owner and group must be the ones the program saw. The folder the name
    /// is in must still be the one the program found it in (<c>place</c>), whatever a folder above it was turned into: a plain
    /// file's folder, and a link's, where its backup is made.
    /// Every new file is made in <c>room</c>, a folder of root's own (0700) made in the target's folder under a name that is new
    /// each save, entered, and checked to be that very folder; a file leaves it only by a rename onto its name.
    /// A sudoers file (<c>/etc/sudoers</c>, <c>/etc/sudoers.d/*</c>) is always put by the checked swap: given root and mode
    /// 0440, checked with <c>visudo -c -f</c>, and only then moved; where the whole configuration was good before and is not
    /// with it, the old file is put back. That <c>case</c> comes before the choice of swap or in place, and nothing a caller
    /// passes skips it.</summary>
    public const string Script =
        "trap \"\" HUP PIPE; exec </dev/null >/dev/null; umask 077; set -C; " +
        "copy=$1; target=$2; beside=$3; owner=$4; mode=$5; length=$6; kind=$7; expect=$8; place=$9; " +
        "name=${beside##*/}; room=$name" + RoomSuffix + "; over=-f; link=; " +
        "die() { { rm -f -- new old held; cd .. && rmdir -- \"$room\"; } 2>/dev/null; exit \"$1\"; }; " +
        "where() { readlink -f -- \"$1\" 2>/dev/null || realpath -- \"$1\" 2>/dev/null; }; " +
        "enter() { cd -P -- \"${1:-/}\" || exit \"$2\"; at=$(pwd -P); [ \"${at%/}\" = \"$1\" ] || exit " + ResolveExit + "; " +
        "mkdir -m 0700 -- \"$room\" && cd -P -- \"$room\" || exit \"$2\"; " +
        "[ \"$(pwd -P)\" = \"$1/$room\" ] && [ -O . ] || exit \"$2\"; " +
        "case \"$(ls -ldn .)\" in drwx--[-S]---*) ;; *) exit \"$2\";; esac; " +
        ": > new; ln -P -- new old 2>/dev/null && link=-P; rm -f -- old; " +
        "mv -fT -- new old 2>/dev/null && over=-fT; rm -f -- new old; }; " +
        "put() { [ -d \"../$2\" ] && return 1; mv $over -- \"$1\" \"../$2\"; }; " +
        "case \"$kind\" in " + Swap + ") " +
        "[ -h \"$target\" ] && exit " + ResolveExit + "; " +
        "up=${target%/*}; folder=$(where \"${up:-/}\"); [ -n \"$folder\" ] || exit " + ResolveExit + "; folder=${folder%/}; " +
        "[ \"${folder:-/}\" = \"$place\" ] || exit " + ResolveExit + "; base=${target##*/}; real=$folder/$base;; " +
        "*) real=$(where \"$target\"); [ -n \"$expect\" ] && [ \"$real\" = \"$expect\" ] || exit " + ResolveExit + "; " +
        "folder=${real%/*}; base=${real##*/};; esac; " +
        "[ -n \"$base\" ] || exit " + ResolveExit + "; " +
        "case \"$real\" in /etc/sudoers|/etc/sudoers.d/*) " +
        "command -v visudo >/dev/null 2>&1 || exit " + NoVisudoExit + "; " +
        "enter \"$folder\" " + CopyExit + "; " +
        "cat -- \"$copy\" > new || die " + CopyExit + "; " +
        "chown 0:0 new || die " + OwnerExit + "; " +
        "chmod 0440 new || die " + ModeExit + "; " +
        "cmp -s -- \"$copy\" new || die " + CompareExit + "; " +
        "visudo -c -f \"$folder/$room/new\" >/dev/null || die " + CheckExit + "; " +
        "whole=; visudo -c >/dev/null 2>&1 && whole=good; " +
        "ln $link -- \"../$base\" old || die " + SwapExit + "; " +
        "put new \"$base\" || die " + SwapExit + "; " +
        "[ -z \"$whole\" ] || visudo -c >/dev/null || { put old \"$base\" || exit " + SwapExit + "; die " + CheckExit + "; }; " +
        "die 0;; " +
        "*) case \"$kind\" in " +
        Swap + ") " +
        "enter \"$folder\" " + CopyExit + "; " +
        "cat -- \"$copy\" > new || die " + CopyExit + "; " +
        "chown \"$owner\" new || die " + OwnerExit + "; " +
        "chmod \"$mode\" new || die " + ModeExit + "; " +
        "cmp -s -- \"$copy\" new || die " + CompareExit + "; " +
        "put new \"$base\" || die " + SwapExit + "; " +
        "die 0;; " +
        "*) spot=${beside%/*}; spot=$(where \"${spot:-/}\"); [ -n \"$spot\" ] || exit " + BackupExit + "; " +
        "[ \"$spot\" = \"$place\" ] || exit " + ResolveExit + "; " +
        "enter \"$folder\" " + HoldExit + "; " +
        "ln $link -- \"../$base\" held || die " + HoldExit + "; " +
        "[ -h held ] && die " + ResolveExit + "; [ -f held ] || die " + ResolveExit + "; " +
        "set -- $(ls -ldn held); [ \"$3:$4\" = \"$owner\" ] || die " + ResolveExit + "; " +
        // The backup's room is in the link's folder, which may be the same one: it has a name of its own.
        "( room=$name.b; enter \"${spot%/}\" " + BackupExit + "; " +
        "cat > new || die " + BackupExit + "; " +
        "chown \"$owner\" new || die " + OwnerExit + "; " +
        "chmod \"$mode\" new || die " + ModeExit + "; " +
        "cmp -s - new <&3 || die " + BackupExit + "; " +
        "put new \"$name\" || die " + BackupExit + "; " +
        "die 0 ) <held 3<held || die \"$?\"; " +
        "msg=$(dd if=\"$copy\" of=held conv=notrunc 2>&1) || { echo \"$msg\" >&2; die " + WriteExit + "; }; " +
        "msg=$(dd if=/dev/null of=held bs=1 seek=\"$length\" 2>&1) || { echo \"$msg\" >&2; die " + LengthExit + "; }; " +
        "die 0;; esac;; esac";

    /// <summary>Where the script has <c>visudo</c> check a sudoers file's copy: the path its message names.</summary>
    public static string CheckedCopy(string real, string beside) =>
        RemotePath.Combine(RemotePath.Combine(RemotePath.Parent(real), RemotePath.Name(beside) + RoomSuffix), "new");

    /// <summary>Asks whether sudo needs no password: exit 0 says so, "a password is required" says it does.</summary>
    public static string Probe() => Prefix + NoPasswordFlags + "true";

    /// <summary>The line that puts the private copy in place of the target (see <see cref="Script"/>). <paramref name="inPlace"/>
    /// is for a link, written through as it is; a plain file is swapped. <paramref name="beside"/> is the backup's path, whose
    /// name also names the script's private folder. <paramref name="leads"/> is, for a link, where root found it leads before
    /// the save: the script writes nothing if it leads elsewhere by then. <paramref name="place"/> is the real path of the
    /// folder the target's name is in, as the program found it: the script writes nothing if it is elsewhere by then.</summary>
    public static string Put(bool inPlace, bool password, string copy, string target, string beside, uint uid, uint gid, int mode, long length, string leads = "", string place = "") =>
        Prefix + Flags(password) + "sh -c " + PosixShell.Quote(Script) + " nibbles-sudo "
        + Arguments(copy, target, beside, uid.ToString(CultureInfo.InvariantCulture) + ":" + gid.ToString(CultureInfo.InvariantCulture),
            Convert.ToString(mode & RemoteEntry.ModeBits, 8), length.ToString(CultureInfo.InvariantCulture), inPlace ? InPlace : Swap, inPlace ? leads : string.Empty, place);

    /// <summary>The line that gives a file's bytes through sudo, for a file this login cannot read.</summary>
    public static string Cat(bool password, string path) => Prefix + Flags(password) + "cat -- " + PosixShell.Quote(path);

    /// <summary>The line that removes a file sudo left (a backup).</summary>
    public static string Remove(bool password, string path) => Prefix + Flags(password) + "rm -f -- " + PosixShell.Quote(path);

    /// <summary>The line that says where a path really leads, links followed: its one line of output.</summary>
    public static string Resolve(bool password, string path) => Prefix + Flags(password) + "readlink -f -- " + PosixShell.Quote(path);

    /// <summary>Whether a path is <c>/etc/sudoers</c> or inside <c>/etc/sudoers.d</c>, by its name. It is only to tell the person
    /// first: the script decides for itself, through links, every time.</summary>
    public static bool IsSudoersName(string path)
    {
        string normal = RemotePath.Normalize(path);
        return string.Equals(normal, "/etc/sudoers", StringComparison.Ordinal)
            || normal.StartsWith("/etc/sudoers.d/", StringComparison.Ordinal);
    }

    /// <summary>Whether a path holds a control character (a line break), which no shell line can be trusted to carry.</summary>
    public static bool HasControl(string path) => path.Any(char.IsControl);

    /// <summary>Makes sense of an answer. <paramref name="stderr"/> is read as sudo writes it in the C locale.</summary>
    public static SudoReply Read(int exit, string stderr)
    {
        if (exit == 0)
        {
            return new SudoReply(SudoAnswer.Done);
        }
        List<string> lines = [.. stderr.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];
        if (Enum.IsDefined((SudoStep)exit))
        {
            return ReadStep((SudoStep)exit, lines);
        }
        if (exit == 127 || lines.Any(line => line.Contains("sudo: not found", StringComparison.Ordinal) || line.Contains("'sudo': No such file", StringComparison.Ordinal)))
        {
            return new SudoReply(SudoAnswer.NoSudo);
        }
        if (Find(lines, "a password is required") is not null)
        {
            return new SudoReply(SudoAnswer.NeedsPassword);
        }
        if (Find(lines, "incorrect password attempt", "Sorry, try again", "no password was provided") is not null)
        {
            return new SudoReply(SudoAnswer.WrongPassword);
        }
        if (Find(lines, "not in the sudoers file", "may not run sudo", "not allowed to execute", "not allowed to run sudo") is { } refusal)
        {
            return new SudoReply(SudoAnswer.NotAllowed, Words(refusal));
        }
        if (Find(lines, "must have a tty", "requiretty") is not null)
        {
            return new SudoReply(SudoAnswer.NeedsTty);
        }
        string? last = lines.LastOrDefault(line => line.StartsWith("sudo:", StringComparison.Ordinal)) ?? lines.LastOrDefault();
        return new SudoReply(SudoAnswer.Failed, last is null ? string.Empty : Words(last));
    }

    private static SudoReply ReadStep(SudoStep step, List<string> lines)
    {
        string first = lines.Count > 0 ? lines[0] : string.Empty;
        return step switch
        {
            SudoStep.NoVisudo => new SudoReply(SudoAnswer.NoVisudo, string.Empty, step),
            SudoStep.Check => new SudoReply(SudoAnswer.CheckFailed, string.Join('\n', lines.Select(Words)), step),
            _ => new SudoReply(SudoAnswer.StepFailed, Words(first), step),
        };
    }

    /// <summary>The words of a check's message with the private copy's path put as the target's, so the line reads
    /// <c>/etc/sudoers.d/web:3:12: syntax error</c>.</summary>
    public static string OnTarget(string words, string beside, string target) =>
        words.Replace(beside, target, StringComparison.Ordinal);

    private static string? Find(List<string> lines, params string[] needles) =>
        lines.FirstOrDefault(line => needles.Any(needle => line.Contains(needle, StringComparison.OrdinalIgnoreCase)));

    private static string Words(string line) => line.StartsWith("sudo: ", StringComparison.Ordinal) ? line["sudo: ".Length..] : line;

    private static string Flags(bool password) => password ? PasswordFlags : NoPasswordFlags;

    private static string Arguments(params string[] arguments)
    {
        StringBuilder line = new();
        foreach (string argument in arguments)
        {
            line.Append(line.Length == 0 ? string.Empty : " ").Append(PosixShell.Quote(argument));
        }
        return line.ToString();
    }
}
