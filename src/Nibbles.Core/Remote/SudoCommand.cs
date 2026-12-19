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

    /// <summary>Working out where a target really is.</summary>
    Resolve = 79,

    /// <summary><c>visudo</c> refused a sudoers file.</summary>
    Check = 80,

    /// <summary>The server has no <c>visudo</c>, so a sudoers file cannot be checked.</summary>
    NoVisudo = 81,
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
    private const string BackupExit = "76", WriteExit = "77", LengthExit = "78", ResolveExit = "79", CheckExit = "80", NoVisudoExit = "81";

    /// <summary>The root script, on one line (csh cannot read a quoted line break), with no single quote, backslash or
    /// <c>!</c> in it, so it passes as one word through sh, csh and fish. It finishes after a drop (it ignores HUP and PIPE and
    /// says nothing on standard output), reads no leftover input, and makes every file new and exclusive.
    /// It works out where the target really is, and a sudoers file there (<c>/etc/sudoers</c>, <c>/etc/sudoers.d/*</c>, found
    /// through any link) is always put by the checked swap: given root and mode 0440, checked with <c>visudo -c -f</c>, and only
    /// then moved. That <c>case</c> comes before the choice of swap or in place, and nothing a caller passes skips it.</summary>
    public const string Script =
        "trap \"\" HUP PIPE; exec </dev/null >/dev/null; umask 077; set -C; " +
        "copy=$1; target=$2; beside=$3; owner=$4; mode=$5; length=$6; kind=$7; " +
        "die() { rm -f -- \"$beside\"; exit \"$1\"; }; " +
        "real=$(readlink -f -- \"$target\" 2>/dev/null || realpath -- \"$target\" 2>/dev/null); " +
        "[ -n \"$real\" ] || exit " + ResolveExit + "; " +
        "case \"$real\" in /etc/sudoers|/etc/sudoers.d/*) " +
        "command -v visudo >/dev/null 2>&1 || exit " + NoVisudoExit + "; " +
        "beside=${real%/*}/${beside##*/}; " +
        "cat -- \"$copy\" > \"$beside\" || die " + CopyExit + "; " +
        "chown 0:0 \"$beside\" || die " + OwnerExit + "; " +
        "chmod 0440 \"$beside\" || die " + ModeExit + "; " +
        "cmp -s -- \"$copy\" \"$beside\" || die " + CompareExit + "; " +
        "visudo -c -f \"$beside\" >/dev/null || die " + CheckExit + "; " +
        "mv -f -- \"$beside\" \"$real\" || die " + SwapExit + "; " +
        "exit 0;; " +
        "*) case \"$kind\" in " +
        Swap + ") " +
        "cat -- \"$copy\" > \"$beside\" || die " + CopyExit + "; " +
        "chown \"$owner\" \"$beside\" || die " + OwnerExit + "; " +
        "chmod \"$mode\" \"$beside\" || die " + ModeExit + "; " +
        "cmp -s -- \"$copy\" \"$beside\" || die " + CompareExit + "; " +
        "mv -f -- \"$beside\" \"$target\" || die " + SwapExit + "; " +
        "exit 0;; " +
        "*) cat -- \"$target\" > \"$beside\" || die " + BackupExit + "; " +
        "chown \"$owner\" \"$beside\" || die " + OwnerExit + "; " +
        "chmod \"$mode\" \"$beside\" || die " + ModeExit + "; " +
        "cmp -s -- \"$target\" \"$beside\" || die " + BackupExit + "; " +
        "msg=$(dd if=\"$copy\" of=\"$target\" conv=notrunc 2>&1) || { echo \"$msg\" >&2; exit " + WriteExit + "; }; " +
        "msg=$(dd if=/dev/null of=\"$target\" bs=1 seek=\"$length\" 2>&1) || { echo \"$msg\" >&2; exit " + LengthExit + "; }; " +
        "exit 0;; esac;; esac";

    /// <summary>Asks whether sudo needs no password: exit 0 says so, "a password is required" says it does.</summary>
    public static string Probe() => Prefix + NoPasswordFlags + "true";

    /// <summary>The line that puts the private copy in place of the target (see <see cref="Script"/>). <paramref name="inPlace"/>
    /// is for a link, written through as it is; a plain file is swapped. <paramref name="beside"/> is the new file's, or the
    /// backup's, path in the target's folder.</summary>
    public static string Put(bool inPlace, bool password, string copy, string target, string beside, uint uid, uint gid, int mode, long length) =>
        Prefix + Flags(password) + "sh -c " + PosixShell.Quote(Script) + " nibbles-sudo "
        + Arguments(copy, target, beside, uid.ToString(CultureInfo.InvariantCulture) + ":" + gid.ToString(CultureInfo.InvariantCulture),
            Convert.ToString(mode & RemoteEntry.ModeBits, 8), length.ToString(CultureInfo.InvariantCulture), inPlace ? InPlace : Swap);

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
