# Source after compinit in a trusted, already provisioned profile.
_islamu_candidates() {
    emulate -L zsh
    local host=${ISLAMU_DOTNET-} entry=${ISLAMU_ENTRY-} digest
    [[ $host = /* && $entry = /* && -x $host && -f $entry && ! -L $host && ! -L $entry ]] || return 1
    digest=$(/usr/bin/sha256sum < "$host") || return 1
    [[ ${digest%% *} = "${ISLAMU_DOTNET_SHA256-}" ]] || return 1
    digest=$(/usr/bin/sha256sum < "$entry") || return 1
    [[ ${digest%% *} = "${ISLAMU_ENTRY_SHA256-}" ]] || return 1
    /usr/bin/timeout --kill-after=0.05s 0.75s /usr/bin/env -i HOME="$HOME" LANG=C.UTF-8 \
        DOTNET_ROOT="${host:h}" DOTNET_EnableDiagnostics=0 DOTNET_CLI_TELEMETRY_OPTOUT=1 \
        "$host" "$entry" completion query zsh
}

_islamu_complete() {
    emulate -L zsh
    local word reply item prefix=$PREFIX offset=1
    local -a tokens choices
    if [[ $words[1] != islamu ]]; then
        [[ ${ISLAMU_LOCAL_TOOL_PREFIX-} = 1 && $words[1] = dotnet && $words[2] = tool &&
            $words[3] = run && $words[4] = islamu && $words[5] = -- ]] || return 0
        offset=5
    fi
    (( CURRENT > offset && $#words - offset <= 128 )) || return 0
    [[ $BUFFER != *[$'\r\n;|&$`<>()']* ]] || return 0
    for word in "${words[@]:$offset}"; do
        tokens+=("${(Q)word}")
    done
    local LC_ALL=C
    reply=$({ printf 'v1 %d %d\n' "$((CURRENT-offset-1))" "${#prefix}"; printf '%s\n' "${tokens[@]}"; } |
        _islamu_candidates 2>/dev/null && printf '.') || return 0
    [[ $reply = *$'\n.' ]] || return 0
    reply=${reply%$'\n.'}
    for item in "${(@f)reply}"; do
        [[ $item =~ '^(--)?[A-Za-z0-9][A-Za-z0-9._-]*$' && $item = "$prefix"* ]] || return 0
        choices+=("$item")
    done
    if (( $#choices )); then
        if [[ $RBUFFER = ' '* ]]; then
            compadd -Q -U -S '' -- "${choices[@]}"
        else
            compadd -Q -U -- "${choices[@]}"
        fi
    fi
    return 0
}
compdef _islamu_complete islamu
if [[ ${ISLAMU_LOCAL_TOOL_PREFIX-} = 1 ]]; then
    compdef _islamu_complete dotnet
fi
