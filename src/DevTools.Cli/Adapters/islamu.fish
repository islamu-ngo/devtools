# Source in a provisioned session. Only literal strings and simple quoted tokens are transported.
function __islamu_complete
    set -l line (commandline -b)
    test (count $line) -eq 1; or return
    string match -rq '[\r\n;|&$`<>()\\\\]' -- "$line"; and return
    set -l left (commandline -bc)
    set -l words (string match -ar -- '"[^"]*"|\'[^\']*\'|[^ \t]+' "$line")
    set -l before (string match -ar -- '"[^"]*"|\'[^\']*\'|[^ \t]+' "$left")
    if test "$words[1]" != islamu
        test "$ISLAMU_LOCAL_TOOL_PREFIX" = 1; or return
        test (count $before) -ge 5; or return
        test (string join ' ' -- $words[1..5]) = 'dotnet tool run islamu --'; or return
        set words $words[5..-1]
        set before $before[5..-1]
    end
    set -l active (count $before)
    set -l prefix ''
    if string match -rq '\s$' -- "$left"
        set active (math $active + 1)
        set words $words[1..(math $active - 1)] '' $words[$active..-1]
    else
        set prefix "$before[-1]"
    end
    test $active -ge 2; and test (count $words) -le 129; or return
    set -l tokens
    for word in $words[2..-1]
        if string match -rq '^"[^"]*"$|^\'[^\']*\'$' -- "$word"
            set word (string sub -s 2 -e -1 -- "$word")
        end
        set -a tokens "$word"
    end
    string match -rq '["\']' -- $tokens; and return
    test -x "$ISLAMU_DOTNET"; and test -f "$ISLAMU_ENTRY"; or return
    string match -q '/*' -- "$ISLAMU_DOTNET"; and string match -q '/*' -- "$ISLAMU_ENTRY"; or return
    test ! -L "$ISLAMU_ENTRY"; and test ! -L "$ISLAMU_DOTNET"; or return
    set -l host_hash (/usr/bin/sha256sum < "$ISLAMU_DOTNET" | string split ' ')
    set -l entry_hash (/usr/bin/sha256sum < "$ISLAMU_ENTRY" | string split ' ')
    test "$host_hash[1]" = "$ISLAMU_DOTNET_SHA256"; and test "$entry_hash[1]" = "$ISLAMU_ENTRY_SHA256"; or return
    set -l reply (begin
        printf 'v1 %d %d\n' (math $active - 2) (printf '%s' "$prefix" | /usr/bin/wc -c)
        printf '%s\n' $tokens
    end | /usr/bin/timeout --kill-after=0.05s 0.75s /usr/bin/env -i HOME="$HOME" LANG=C.UTF-8 \
        DOTNET_ROOT=(path dirname "$ISLAMU_DOTNET") DOTNET_EnableDiagnostics=0 DOTNET_CLI_TELEMETRY_OPTOUT=1 \
        "$ISLAMU_DOTNET" "$ISLAMU_ENTRY" completion query fish 2>/dev/null; and printf 'END\n')
    test $status -eq 0; or return
    test "$reply[-1]" = END; or return
    set -e reply[-1]
    for item in $reply
        string match -rq '^(--)?[A-Za-z0-9][A-Za-z0-9._-]*$' -- "$item"; or return
    end
    if test (count $reply) -gt 0
        printf '%s\n' $reply
    end
end
complete -c islamu -f -a '(__islamu_complete)'
if test "$ISLAMU_LOCAL_TOOL_PREFIX" = 1
    complete -c dotnet -f -a '(__islamu_complete)'
end

# Inside a completion generator Fish exposes only the text up to the cursor.
# For an edit before the end, snapshot the complete line in the key handler.
function __islamu_tab
    set -l buffer (commandline -b)
    if not string match -rq '^(islamu|dotnet tool run islamu --)[ \t]' -- "$buffer"; or test (commandline -C) -eq (string length -- "$buffer")
        commandline -f complete
        return
    end
    set -l choices (__islamu_complete)
    if test (count $choices) -eq 1
        commandline -rt -- "$choices[1]"
    else if test (count $choices) -gt 1
        printf '\n%s' $choices
        commandline -f repaint
    end
end
bind \t __islamu_tab
