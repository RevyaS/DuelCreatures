#!/usr/bin/env bash
# Reports how .NET is installed on this Linux machine, to find out why an SDK can't be installed.
# Only reads: no sudo, installs and removes nothing. Writes dotnet-report.txt beside this script.
#
# Run: bash check-dotnet-linux.sh

export LC_ALL=C
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

cd "$(dirname "${BASH_SOURCE[0]}")" || exit 1
report="dotnet-report.txt"

section() { printf '\n===== %s =====\n' "$1"; }

# Prints a command, then its output and its exit code when it fails.
run() {
    printf '\n$ %s\n' "$*"
    "$@" 2>&1 || printf '(exit code %s)\n' "$?"
}

# Hides the home folder's name and any login inside a repository address.
redact() { sed -E -e "s|${HOME:-/nonexistent}|~|g" -e 's#(https?://)[^/@ ]+@#\1***@#g'; }

collect() {
    section "Distro"
    run grep -E '^(ID|ID_LIKE|VERSION_ID|VERSION_CODENAME|UBUNTU_CODENAME)=' /etc/os-release
    run uname -m

    section "Installed .NET"
    run which -a dotnet
    run readlink -f /usr/bin/dotnet
    run dotnet --list-sdks
    run dotnet --list-runtimes
    run ls -d /usr/share/dotnet /usr/lib/dotnet "$HOME/.dotnet"

    if command -v apt-get >/dev/null; then
        section "Packages"
        printf '\n.NET and ICU packages (ii = installed):\n'
        dpkg -l 2>/dev/null | grep -E 'dotnet|aspnetcore|netstandard|libicu' | awk '{print $1, $2, $3}'
        run apt-mark showhold

        section "Repositories"
        printf '\nRepository lines:\n'
        grep -rhsE '^[[:space:]]*(deb |Types:|URIs:|Suites:|Components:|Enabled:)' \
            /etc/apt/sources.list /etc/apt/sources.list.d/
        printf '\nFiles that name Microsoft or the .NET backports:\n'
        grep -rlsE 'packages\.microsoft\.com|dotnet' /etc/apt/sources.list /etc/apt/sources.list.d/
        printf '\nPins:\n'
        grep -rhsE '^(Package|Pin|Pin-Priority):' /etc/apt/preferences /etc/apt/preferences.d/

        section "What apt can install"
        run apt-cache policy dotnet-host dotnet-sdk-8.0 dotnet-sdk-9.0 dotnet-sdk-10.0 dotnet-runtime-deps-10.0
        run apt-cache search --names-only '^libicu[0-9]+$'
        run apt-cache depends dotnet-runtime-deps-10.0

        section "Trial install (simulated, changes nothing)"
        run apt-get install --simulate dotnet-sdk-10.0
    else
        section "Packages"
        printf '\napt was not found: this script only looks into apt packages.\n'
    fi

    section "NuGet"
    run dotnet nuget list source
    run ls "$HOME/.nuget/packages/godot.net.sdk"
}

collect 2>&1 | redact > "$report"
if [ ! -s "$report" ]; then
    echo "Could not write $PWD/$report" >&2
    exit 1
fi
echo "Done: $PWD/$report"
