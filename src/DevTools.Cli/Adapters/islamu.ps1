# Dot-source only after validating the exported script. Never evaluate command text.
$islamuCommands = if ($env:ISLAMU_LOCAL_TOOL_PREFIX -ceq '1') { 'islamu','dotnet' } else { 'islamu' }
Register-ArgumentCompleter -Native -CommandName $islamuCommands -ScriptBlock {
    param($wordToComplete, $commandAst, $cursorPosition)
    # An explicit null suppresses PowerShell's fallback to matching filesystem paths.
    $tokens = [Collections.Generic.List[string]]::new()
    $elements = $commandAst.CommandElements
    $offset = 1
    if ($elements[0].Extent.Text -cne 'islamu') {
        if ($env:ISLAMU_LOCAL_TOOL_PREFIX -cne '1' -or $elements.Count -lt 5 -or
            ($elements[0..4].Extent.Text -join ' ') -cne 'dotnet tool run islamu --' -or
            $cursorPosition -le $elements[4].Extent.EndOffset) { return $null }
        $offset = 5
    }
    if ($elements.Count - $offset -gt 128 -or
        $commandAst.Extent.Text -match '[\r\n;|&$`<>()]') { return $null }
    $active = -1
    $prefix = ''
    for ($index = $offset; $index -lt $elements.Count; $index++) {
        $element = $elements[$index]
        if ($element -is [Management.Automation.Language.StringConstantExpressionAst]) {
            $token = $element.Value
        } elseif ($element -is [Management.Automation.Language.CommandParameterAst] -and !$element.Argument) {
            $token = $element.Extent.Text
        } else { return $null }
        if ($active -lt 0 -and $cursorPosition -lt $element.Extent.StartOffset) {
            $active = $tokens.Count
            $tokens.Add('')
        } elseif ($cursorPosition -ge $element.Extent.StartOffset -and $cursorPosition -le $element.Extent.EndOffset) {
            $active = $tokens.Count
            $prefix = $element.Extent.Text.Substring(0, $cursorPosition - $element.Extent.StartOffset)
        }
        $tokens.Add($token)
    }
    if ($active -lt 0) { $active = $tokens.Count; $tokens.Add('') }
    $utf8 = [Text.UTF8Encoding]::new($false, $true)
    $frame = "v1 $active $($utf8.GetByteCount($prefix))`n" + ($tokens -join "`n") + "`n"
    if ($utf8.GetByteCount($frame) -gt 16384) { return $null }
    $process = [Diagnostics.Process]::new()
    try {
        foreach ($pair in @(@($env:ISLAMU_DOTNET, $env:ISLAMU_DOTNET_SHA256), @($env:ISLAMU_ENTRY, $env:ISLAMU_ENTRY_SHA256))) {
            if (![IO.Path]::IsPathFullyQualified($pair[0]) -or ![IO.File]::Exists($pair[0]) -or
                [IO.File]::ResolveLinkTarget($pair[0], $false)) { return $null }
            $stream = [IO.File]::OpenRead($pair[0])
            try { $digest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
            finally { $stream.Dispose() }
            if ($digest -ine $pair[1]) { return $null }
        }
        $start = $process.StartInfo
        $start.FileName = $env:ISLAMU_DOTNET
        $start.UseShellExecute = $false
        $start.RedirectStandardInput = $start.RedirectStandardOutput = $start.RedirectStandardError = $true
        $start.StandardInputEncoding = $start.StandardOutputEncoding = $utf8
        $start.Environment.Clear()
        $start.Environment['HOME'] = $HOME
        $start.Environment['DOTNET_ROOT'] = [IO.Path]::GetDirectoryName($env:ISLAMU_DOTNET)
        $start.Environment['DOTNET_EnableDiagnostics'] = '0'
        $start.Environment['DOTNET_CLI_TELEMETRY_OPTOUT'] = '1'
        foreach ($arg in @($env:ISLAMU_ENTRY, 'completion', 'query', 'pwsh')) { $start.ArgumentList.Add($arg) }
        if (!$process.Start()) { return $null }
        $out = $process.StandardOutput.ReadToEndAsync()
        $err = $process.StandardError.ReadToEndAsync()
        $process.StandardInput.Write($frame)
        $process.StandardInput.Close()
        if (!$process.WaitForExit(750)) { $process.Kill($true); $process.WaitForExit(); return $null }
        if ($process.ExitCode -ne 0 -or $err.Result.Length -ne 0 -or $out.Result.Length -gt 262144) { return $null }
        $choices = $out.Result -split "`n"
        if ($choices[-1] -ne '' -or $choices.Count -lt 2) { return $null }
        foreach ($value in $choices[0..($choices.Count-2)]) {
            if ($value -cnotmatch '^(--)?[A-Za-z0-9][A-Za-z0-9._-]*$' -or
                !$value.StartsWith($prefix, [StringComparison]::Ordinal)) { return $null }
        }
        foreach ($value in $choices[0..($choices.Count-2)]) {
            [Management.Automation.CompletionResult]::new($value, $value, 'ParameterValue', $value)
        }
    } catch { return $null } finally { $process.Dispose() }
}
Remove-Variable islamuCommands
