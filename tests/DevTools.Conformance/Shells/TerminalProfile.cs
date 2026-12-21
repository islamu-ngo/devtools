namespace DevTools.Conformance.Shells;

/// <summary>Fixed keyboard probes. Capture the edit buffer on Ctrl-G, clear it and never press Enter on candidate text.</summary>
internal sealed record TerminalProfile(string Command, string Setup)
{
    internal static TerminalProfile For(ShellEngine engine) => engine switch
    {
        ShellEngine.Bash => new("/usr/bin/bash --noprofile --norc -i", """
            set +o history; source "$ADAPTER"; before() { printf '\nINPUT:%s\n' "$READLINE_LINE"; }; snapshot() { printf '\nRESULT:%s\n' "$READLINE_LINE"; READLINE_LINE=; READLINE_POINT=0; }; bind -x '"\C-o":before'; bind -x '"\C-g":snapshot'; printf '\n%s%s\n' RE ADY
            """),
        ShellEngine.Zsh => new("/usr/bin/zsh -fi", """
            unset HISTFILE; autoload -Uz compinit; compinit -D -i; source "$ADAPTER"; before() { printf '\nINPUT:%s\n' "$BUFFER"; }; snapshot() { printf '\nRESULT:%s\n' "$BUFFER"; BUFFER=; CURSOR=0; zle reset-prompt; }; zle -N before; bindkey '^O' before; zle -N snapshot; bindkey '^G' snapshot; printf '\n%s%s\n' RE ADY
            """),
        ShellEngine.Fish => new("/usr/bin/fish --no-config -i", """
            source "$ADAPTER"; function before; printf '\nINPUT:%s\n' (commandline -b); end; function snapshot; printf '\nRESULT:%s\n' (commandline -b); commandline -r ''; end; bind \co before; bind \cg snapshot; printf '\n%s%s\n' RE ADY
            """),
        ShellEngine.Pwsh => new("""
            /usr/bin/pwsh -NoLogo -NoProfile -NoExit -Command 'Import-Module PSReadLine; Set-PSReadLineOption -HistorySaveStyle SaveNothing -PredictionSource None; . $env:ADAPTER; Set-PSReadLineKeyHandler -Key Tab -Function Complete; Set-PSReadLineKeyHandler -Chord Ctrl+o -ScriptBlock { $s=""; $i=0; [Microsoft.PowerShell.PSConsoleReadLine]::GetBufferState([ref]$s,[ref]$i); [Console]::WriteLine("`nINPUT:$s") }; Set-PSReadLineKeyHandler -Chord Ctrl+g -ScriptBlock { $s=""; $i=0; [Microsoft.PowerShell.PSConsoleReadLine]::GetBufferState([ref]$s,[ref]$i); [Microsoft.PowerShell.PSConsoleReadLine]::RevertLine(); [Console]::WriteLine("`nRESULT:$s") }; [Console]::WriteLine("`nRE"+"ADY")'
            """, string.Empty),
        _ => throw new ArgumentOutOfRangeException(nameof(engine)),
    };
}
