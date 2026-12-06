#!/usr/bin/env bash
# SPDX-License-Identifier: MIT
# Copyright (c) 2026 Cristian Antonioli (crisim)
#
# Build the P7mLinuxToolbox release assets: CLI + GUI for Linux and Windows,
# framework-dependent and self-contained.
#
# Usage:
#   scripts/package-release.sh <version> [output-dir]
#
# Default output: artifacts/release/<version>/assets
# The directory contains one archive per RID/mode plus SHA256SUMS.txt.

set -euo pipefail

VERSION="${1:?usage: $0 <version> [output-dir]}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT="${2:-${ROOT}/artifacts/release/${VERSION}}"
# Resolve a relative output dir against the invocation directory: archive paths are
# consumed from per-variant subshells, where a relative path would point nowhere
# (zip fails with "Could not create output file", exit 15).
case "${OUT}" in
  /*) ;;
  *) OUT="$(pwd)/${OUT#./}" ;;
esac
ASSETS="${OUT}/assets"
WORK="${OUT}/work"

rm -rf "${ASSETS}" "${WORK}"
mkdir -p "${ASSETS}" "${WORK}"
cd "${ROOT}"

ARCHIVES=()

publish_variant() {
    local rid="$1"       # linux-x64 | win-x64
    local mode="$2"      # fd | sc
    local self="$3"      # false | true
    local label="$4"     # framework-dependent | self-contained
    local base="${WORK}/${rid}-${mode}"

    echo ">>> ${rid} / ${label}"
    rm -rf "${base}"
    mkdir -p "${base}/gui" "${base}/cli" "${base}/pkg"

    dotnet publish src/P7mLinuxToolbox.Gui/P7mLinuxToolbox.Gui.csproj \
        -c Release -r "${rid}" --self-contained "${self}" \
        -p:Version="${VERSION}" -o "${base}/gui" --nologo >/dev/null

    dotnet publish src/P7mLinuxToolbox.Cli/P7mLinuxToolbox.Cli.csproj \
        -c Release -r "${rid}" --self-contained "${self}" \
        -p:Version="${VERSION}" -o "${base}/cli" --nologo >/dev/null

    # Merge both apps into one folder so CLI and GUI share plugins/ at the package root.
    # GNU coreutils >= 9.1: --update=none is the portable replacement for cp -n.
    cp -a "${base}/gui/." "${base}/pkg/"
    # Docnet.Core ships the native PDFium license as LICENSE at the publish root. Keep it
    # under a distinct name before the project's own MIT LICENSE takes that well-known path.
    if [[ -f "${base}/pkg/LICENSE" ]]; then
        mv "${base}/pkg/LICENSE" "${base}/pkg/PDFium-LICENSE.txt"
    fi
    cp -a --update=none "${base}/cli/." "${base}/pkg/"

    cp README.md LICENSE THIRD-PARTY-NOTICES.md "${base}/pkg/"
    mkdir -p "${base}/pkg/plugins"
    cat > "${base}/pkg/plugins/README.txt" <<'EOF'
Plugin deployment
=================

Install each plugin in its own folder, for example:

  plugins/
    remote-sign/
      P7mLinuxToolbox.Plugin.Example.dll

The plugin version must match this host release. Do not copy
P7mLinuxToolbox.Core.dll, Avalonia*, CommunityToolkit.Mvvm or BCL DLLs here:
the host supplies them. See README.md for the full packaging rules.
EOF

    if [[ "${rid}" == win-* ]]; then
        [[ -f "${base}/pkg/P7mLinuxToolbox.Gui.exe" && -f "${base}/pkg/P7mLinuxToolbox.Cli.exe" ]] \
            || { echo "missing GUI/CLI apphost for ${rid}/${label}" >&2; exit 1; }
        cat > "${base}/pkg/RUNNING.txt" <<EOF
P7mLinuxToolbox ${VERSION} - ${rid} - ${label}
================================================

GUI:  P7mLinuxToolbox.Gui.exe
CLI:  P7mLinuxToolbox.Cli.exe --help

Requires: $( [[ "${self}" == true ]] && echo "nothing (self-contained)" || echo ".NET 10 runtime" )

Plugins: put each plugin in plugins/<plugin-id>/ under this folder.
EOF
        local archive="${ASSETS}/P7mLinuxToolbox-${VERSION}-${rid}-${label}.zip"
        (cd "${base}/pkg" && zip -qr "${archive}" .)
    else
        [[ -x "${base}/pkg/P7mLinuxToolbox.Gui" && -x "${base}/pkg/P7mLinuxToolbox.Cli" ]] \
            || { echo "missing GUI/CLI apphost for ${rid}/${label}" >&2; exit 1; }
        cat > "${base}/pkg/RUNNING.txt" <<EOF
P7mLinuxToolbox ${VERSION} - ${rid} - ${label}
================================================

GUI:  ./P7mLinuxToolbox.Gui
CLI:  ./P7mLinuxToolbox.Cli --help

Requires: $( [[ "${self}" == true ]] && echo "nothing (self-contained)" || echo ".NET 10 runtime" )

Plugins: put each plugin in plugins/<plugin-id>/ under this folder.
EOF
        local archive="${ASSETS}/P7mLinuxToolbox-${VERSION}-${rid}-${label}.tar.gz"
        tar -C "${base}/pkg" -czf "${archive}" .
    fi

    ARCHIVES+=("${archive}")
    echo "    ${archive}"
}

publish_variant linux-x64 fd false framework-dependent
publish_variant linux-x64 sc true  self-contained
publish_variant win-x64   fd false framework-dependent
publish_variant win-x64   sc true  self-contained

(cd "${ASSETS}" && sha256sum "${ARCHIVES[@]##*/}" > SHA256SUMS.txt)

echo
echo "Release assets in ${ASSETS}:"
ls -lh "${ASSETS}"
