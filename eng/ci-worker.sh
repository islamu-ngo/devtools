#!/usr/bin/env bash
# The single-job image supplies the VM, a trusted SDK and private RUNNER_TEMP.
set -euo pipefail
umask 077
sdk=$(dirname "$(readlink -f "$(command -v dotnet)")")
export PATH=/usr/bin
test -n "${RUNNER_TEMP:?missing worker storage}"
test "${RUNNER_TEMP:0:1}" = /
test -d "$RUNNER_TEMP" && test -O "$RUNNER_TEMP" || exit 1
test ! -L "$RUNNER_TEMP"
root="$RUNNER_TEMP/devtools"
mkdir -p -m 700 -- "$root"
test ! -L "$root"
test -O "$root"
test "$(stat -c '%a' "$root")" = 700
mkdir -p -m 700 -- "$root/home" "$root/tmp"
log=$(mktemp "$root/step.XXXXXXXX")

network=(--unshare-net)
case "$1" in
  actionlint|zizmor) ;;
  dotnet)
    if test "$2" = restore; then
      network=(--ro-bind /etc/resolv.conf /etc/resolv.conf
        --ro-bind "$(readlink -f /etc/ssl/certs/ca-certificates.crt)" /etc/ssl/certs/ca-certificates.crt
        --setenv SSL_CERT_FILE /etc/ssl/certs/ca-certificates.crt)
    fi
    ;;
  *) exit 2 ;;
esac

ulimit -c 0
ulimit -f 524288
ulimit -n 1024
mounts=(--ro-bind /usr /usr --symlink usr/bin /bin --ro-bind /lib /lib --ro-bind /lib64 /lib64)
for input in .editorconfig .github DevTools.slnx Directory.Build.props Directory.Packages.props \
  NuGet.Config global.json docs eng schemas src tests; do
  mounts+=(--ro-bind "$PWD/$input" "/repo/$input")
done

output_mount=--bind
if [[ $1 == dotnet && $2 == run && ${!#} == shells && ${*: -2:1} == -- ]]; then
  mounts+=(--ro-bind "$root/shell-entry" /binding)
  output_mount=--ro-bind
elif [[ $1 == dotnet && $2 == run && ${*: -2} == 'shells prepare' ]]; then
  mkdir -m 700 -- "$root/shell-entry"
  mounts+=(--bind "$root/shell-entry" /binding)
fi

# Supply mount points on clean checkouts, but never expose existing build artifacts.
for project in src/DevTools.Core src/DevTools.Execution src/DevTools.Cli tests/DevTools.Tests tests/DevTools.Conformance \
  tests/fixtures/DevTools.Alpha tests/fixtures/DevTools.Beta tests/fixtures/DevTools.Child; do
  for output in bin obj; do
    mkdir -p -- "$project/$output" "$root/$project/$output"
    mounts+=("$output_mount" "$root/$project/$output" "/repo/$project/$output")
  done
done

# No command files, credentials, OTLP exporters or raw output reach the runner protocol.
exec env -i PATH=/sdk:/tools:/usr/bin LANG=C.UTF-8 HOME=/home/worker TMPDIR=/tmp \
  DOTNET_ROOT=/sdk DOTNET_CLI_HOME=/home/worker GITHUB_ACTIONS=true \
  ISLAMU_EXECUTION_PROFILE=constrained DOTNET_PROCESSOR_COUNT=2 DOTNET_GCConserveMemory=5 \
  DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true \
  DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 \
  MSBUILDDISABLENODEREUSE=1 DOTNET_NOLOGO=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false \
  TESTINGPLATFORM_TELEMETRY_OPTOUT=1 TUNIT_DISABLE_GITHUB_REPORTER=true \
  TUNIT_DISABLE_JUNIT_REPORTER=true TUNIT_DISABLE_LOGO=true \
  TUNIT_DISABLE_ARTIFACT_UPLOAD=true TUNIT_AGGREGATE_REPORTS=off \
  /usr/bin/timeout -k 5s 240s /usr/bin/bwrap --die-with-parent --new-session \
  --unshare-user --unshare-pid --unshare-uts --unshare-ipc "${network[@]}" \
  "${mounts[@]}" --ro-bind /etc/passwd /etc/passwd --proc /proc --dev /dev \
  --ro-bind /sys/fs/cgroup /sys/fs/cgroup \
  --ro-bind "$sdk" /sdk --ro-bind "$RUNNER_TEMP/devtools-linters" /tools \
  --bind "$root/home" /home/worker --bind "$root/tmp" /tmp \
  --chdir /repo -- /usr/bin/bash -euc '
    if test -w tests || test -w src; then
      printf "Laboratory inputs are writable.\n" >&2
      exit 73
    fi
    if [[ ${!#} == shells && ( -w /binding/entry-v1 || -w src/DevTools.Cli/bin ) ]]; then
      printf "Shell binding is writable.\n" >&2
      exit 73
    fi
    exec "$@"
  ' worker "$@" >"$log" 2>&1
