using System.Diagnostics;

namespace Nibbles.Core.SourceControl;

/// <summary>Git run with no terminal has no one to ask: it must fail and say why, never wait. Windows' own ssh waits for ever
/// for a passphrase it has nowhere to read, so ssh is told to ask through a program that is not there. A credential
/// manager's own window, ssh-agent and an askpass the person has set up are left to do their work.</summary>
public static class GitPrompts
{
    public static void Refuse(ProcessStartInfo start)
    {
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        if (!start.Environment.TryGetValue("SSH_ASKPASS", out string? askpass) || string.IsNullOrEmpty(askpass))
        {
            start.Environment["SSH_ASKPASS"] = "nibbles-cannot-ask";
            start.Environment["SSH_ASKPASS_REQUIRE"] = "force";
        }
    }

    /// <summary>Git's complaint, with what to do where it is one that an answer would have settled.</summary>
    public static string Explain(string complaint)
    {
        string[] unanswered = ["Permission denied (publickey", "Host key verification failed", "terminal prompts disabled", "nibbles-cannot-ask"];
        return unanswered.Any(sign => complaint.Contains(sign, StringComparison.OrdinalIgnoreCase))
            ? complaint + "\n\nNibbles cannot answer a password, passphrase or new-host question. Run the command once in the "
                + "terminal, or add your key to ssh-agent."
            : complaint;
    }
}
