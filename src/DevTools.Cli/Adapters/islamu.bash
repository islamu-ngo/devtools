# Source only after reviewing the exported file and provisioning the four binding values.
_islamu_candidates() {
    local host=${ISLAMU_DOTNET-} entry=${ISLAMU_ENTRY-} digest
    [[ $host = /* && $entry = /* && -x $host && -f $entry && ! -L $host && ! -L $entry ]] || return 1
    digest=$(/usr/bin/sha256sum < "$host") || return 1
    [[ ${digest%% *} = "${ISLAMU_DOTNET_SHA256-}" ]] || return 1
    digest=$(/usr/bin/sha256sum < "$entry") || return 1
    [[ ${digest%% *} = "${ISLAMU_ENTRY_SHA256-}" ]] || return 1
    /usr/bin/timeout --kill-after=0.05s 0.75s /usr/bin/env -i HOME="$HOME" LANG=C.UTF-8 \
        DOTNET_ROOT="${host%/*}" DOTNET_EnableDiagnostics=0 DOTNET_CLI_TELEMETRY_OPTOUT=1 \
        "$host" "$entry" completion query bash
}

_islamu_complete() {
    COMPREPLY=()
    local word prefix reply item index offset=1
    local -a tokens=() choices=()
    if [[ ${COMP_WORDS[0]} != islamu ]]; then
        [[ ${ISLAMU_LOCAL_TOOL_PREFIX-} = 1 && ${COMP_WORDS[0]} = dotnet &&
            ${COMP_WORDS[1]-} = tool && ${COMP_WORDS[2]-} = run &&
            ${COMP_WORDS[3]-} = islamu && ${COMP_WORDS[4]-} = -- ]] || return 0
        offset=5
    fi
    index=$((COMP_CWORD-offset))
    ((index >= 0 && ${#COMP_WORDS[@]} - offset <= 128)) || return 0
    [[ $COMP_LINE != *[$'\r\n;|&$`<>()']* ]] || return 0
    for word in "${COMP_WORDS[@]:offset}"; do
        case $word in
            \"*\"|\'*\') word=${word:1:${#word}-2} ;;
        esac
        [[ $word != *[\"\'\\]* ]] || return 0
        tokens+=("$word")
    done
    ((index < ${#tokens[@]})) || tokens+=("")
    prefix=${COMP_LINE:0:COMP_POINT}
    prefix=${prefix##* }
    [[ ${tokens[index]} = "$prefix"* ]] || return 0
    local LC_ALL=C
    reply=$({ printf 'v1 %d %d\n' "$index" "${#prefix}"; printf '%s\n' "${tokens[@]}"; } |
        _islamu_candidates 2>/dev/null && printf '.') || return 0
    [[ $reply = *$'\n.' ]] || return 0
    reply=${reply%$'\n.'}
    [[ -n $reply ]] || return 0
    while IFS= read -r item; do
        [[ $item =~ ^(--)?[A-Za-z0-9][A-Za-z0-9._-]*$ && $item = "$prefix"* ]] || return 0
        choices+=("$item")
    done <<< "$reply"
    COMPREPLY=("${choices[@]}")
}
complete -F _islamu_complete islamu
if [[ ${ISLAMU_LOCAL_TOOL_PREFIX-} = 1 ]]; then
    complete -F _islamu_complete dotnet
fi
