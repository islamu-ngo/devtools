#!/usr/bin/env bash
# Provision external lint tools before admitting the untrusted build.
set -euo pipefail
umask 077
tools="${RUNNER_TEMP:?missing worker storage}/devtools-linters"
mkdir -m 700 -- "$tools"

install_archive() {
  local name=$1 url=$2 sha256=$3
  local archive="$tools/$name.tar.gz"
  curl --proto '=https' --proto-redir '=https' --fail --silent --show-error \
    --location --max-time 90 --output "$archive" "$url"
  printf '%s  %s\n' "$sha256" "$archive" | sha256sum --check --status -
  tar --extract --gzip --file "$archive" --to-stdout --no-anchored "$name" >"$tools/$name"
  test -s "$tools/$name"
  chmod 500 "$tools/$name"
}

install_archive actionlint \
  'https://github.com/rhysd/actionlint/releases/download/v1.7.12/actionlint_1.7.12_linux_amd64.tar.gz' \
  '8aca8db96f1b94770f1b0d72b6dddcb1ebb8123cb3712530b08cc387b349a3d8'
install_archive zizmor \
  'https://github.com/zizmorcore/zizmor/releases/download/v1.33.1/zizmor-x86_64-unknown-linux-gnu.tar.gz' \
  '3e6a301c7a820a2501915f5a9de8c0486da82bdec7965f068477538a98743d43'
