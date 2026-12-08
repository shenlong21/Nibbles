// Adapted from Passenger (https://github.com/Zaneris/passenger), MIT, Copyright (c) 2026 Ted L.
// See THIRD_PARTY_NOTICES.md.
using Nibbles.Terminal.Support;

namespace Nibbles.Terminal;

/// <summary>Shell integration's marks (OSC 133), set up through the shell's own startup after the person's: A as each prompt
/// begins, C as a command runs, D with its exit status as it ends, which the screen reads. bash through PROMPT_COMMAND,
/// its runs through PS0 from bash 4.4; PowerShell by wrapping the prompt its profile left, a run told by its history. A
/// shell given a command or a script of its own to run is left as it is.</summary>
public static class ShellMarks
{
    private const string BashVariable = "NIBBLES_SHELL_MARKS";

    /// <summary>bash's marks, set up once at the first prompt: the status taken first at every prompt, before anything else
    /// in PROMPT_COMMAND changes it, then given back to what follows there.</summary>
    private const string BashMarks = """
        PROMPT_COMMAND=${PROMPT_COMMAND#'eval "$NIBBLES_SHELL_MARKS"'}
        PROMPT_COMMAND=${PROMPT_COMMAND#"${PROMPT_COMMAND%%[![:space:];]*}"}
        __nibbles_marks() { printf '\033]133;D;%s\007\033]133;A\007' "$1"; return "$1"; }
        PROMPT_COMMAND='__nibbles_marks "$?" && :'"${PROMPT_COMMAND:+;$PROMPT_COMMAND}"
        if [ "${BASH_VERSINFO[0]}" -gt 4 ] || { [ "${BASH_VERSINFO[0]}" -eq 4 ] && [ "${BASH_VERSINFO[1]}" -ge 4 ]; }; then PS0='\e]133;C\a'"${PS0-}"; fi
        printf '\033]133;A\007'
        export -n PROMPT_COMMAND
        unset NIBBLES_SHELL_MARKS

        """;

    /// <summary>PowerShell's prompt wrapped: a command line its history gained since the last prompt ran, failed where $?
    /// said so (its exit code, else 1); $? and $LASTEXITCODE given back to the prompt it wraps.</summary>
    private const string PowerShellMarks =
        "$global:__NibblesPrompt = $function:prompt; $global:__NibblesSeen = (Get-History -Count 1).Id; "
        + "function global:prompt { $ok = $?; $code = $global:LASTEXITCODE; $esc = [char]27; $bel = [char]7; "
        + "$last = (Get-History -Count 1).Id; $marks = ''; "
        + "if ($last -ne $global:__NibblesSeen) { $global:__NibblesSeen = $last; $s = if ($ok) { 0 } elseif ($code) { $code } else { 1 }; "
        + "$marks = $esc + ']133;C' + $bel + $esc + ']133;D;' + $s + $bel }; "
        + "$global:LASTEXITCODE = $code; if (-not $ok) { Write-Error 'failed' -ErrorAction Ignore }; "
        + "$marks + $esc + ']133;A' + $bel + (& $global:__NibblesPrompt) }";

    /// <summary>The arguments a shell starts with, its environment set up beside them to mark its commands; as given for any
    /// other program.</summary>
    public static IReadOnlyList<string> Give(string program, IReadOnlyList<string> arguments, IDictionary<string, string> environment)
    {
        switch (ShellKinds.Of(program))
        {
            case ShellKind.Bash when !Has(arguments, "-c"):
                string? prompt = Environment.GetEnvironmentVariable("PROMPT_COMMAND");
                environment["PROMPT_COMMAND"] = $"eval \"${BashVariable}\"{(string.IsNullOrEmpty(prompt) ? "" : $";{prompt}")}";
                environment[BashVariable] = BashMarks.ReplaceLineEndings("\n");
                return arguments;
            case ShellKind.PowerShell when !Has(arguments, "-Command", "-c", "-File", "-f", "-EncodedCommand", "-e", "-ec"):
                return [.. arguments, "-NoExit", "-Command", PowerShellMarks];
            default:
                return arguments;
        }
    }

    private static bool Has(IReadOnlyList<string> arguments, params string[] options) =>
        arguments.Any(argument => options.Any(option => argument.Equals(option, StringComparison.OrdinalIgnoreCase)));
}
