#!/usr/bin/env bash
# Linux Mint 22 / Ubuntu 24.04: replaces the .NET packages of Microsoft's Debian repository with Ubuntu's,
# and installs the .NET 8, 9 and 10 SDKs. The Debian ones need a libicu that this distro doesn't have.
#
# Nothing is removed until the new packages are downloaded and you answer yes.
# Writes dotnet-fix-log.txt beside this script. Can be run again if it stops halfway.
#
# Run as yourself, not with sudo (it asks for the password): bash fix-dotnet-linux.sh

set -uo pipefail
export LC_ALL=C DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

os_release=/etc/os-release
ms_repo=/etc/apt/sources.list.d/microsoft-prod.list
dpkg_status=/var/lib/dpkg/status
sdks=(dotnet-sdk-8.0 dotnet-sdk-9.0 dotnet-sdk-10.0)
names='^(dotnet|aspnetcore|netstandard)'

cd "$(dirname "${BASH_SOURCE[0]}")" || exit 1
exec > >(tee dotnet-fix-log.txt) 2>&1

clean_status=$(mktemp) || exit 1
repo_disabled_now=false
removal_started=false

step() { printf '\n===== %s =====\n' "$1"; }
die() { printf '\nSTOPPED: %s\n' "$1"; exit 1; }

# Puts the repository back when the script stops before it removed anything.
finish() {
    local code=$?
    rm -f "$clean_status"
    if [ "$code" -ne 0 ]; then
        if $removal_started; then
            echo "The old .NET may already be removed. Run this script again to finish the install."
        elif $repo_disabled_now; then
            sudo mv "$ms_repo.disabled" "$ms_repo" && echo "Nothing was removed; the Microsoft repository is back."
        else
            echo "Nothing was removed."
        fi
    fi
}
trap finish EXIT
trap 'exit 130' INT TERM

step "1. Checks"
[ "$(id -u)" -ne 0 ] || die "run it as yourself, without sudo."
grep -qE '^(UBUNTU_CODENAME|VERSION_CODENAME)=noble$' "$os_release" || die "this is only for Linux Mint 22 / Ubuntu 24.04."
sudo -v || die "sudo is needed."
echo "OK"

step "2. Repositories"
if [ -e "$ms_repo" ]; then
    sudo mv "$ms_repo" "$ms_repo.disabled" || die "could not disable $ms_repo."
    repo_disabled_now=true
    echo "Disabled $ms_repo (kept as $ms_repo.disabled)"
else
    echo "The Microsoft repository is already disabled."
fi
sudo add-apt-repository -y ppa:dotnet/backports || die "could not add the .NET backports repository."
sudo apt-get update || echo "Some repositories failed to update; the next step checks whether that matters."

step "3. Download the new packages"
# apt gets a package list without .NET, so it plans the install as if the old packages were already gone.
awk -v names="$names" 'BEGIN { RS = ""; ORS = "\n\n" } { split($0, line, "\n"); name = line[1]; sub(/^Package: /, "", name); if (name !~ names) print }' \
    "$dpkg_status" > "$clean_status" || die "could not read the installed packages."
as_if_removed=(-o "Dir::State::status=$clean_status" -o Dir::Cache::pkgcache= -o Dir::Cache::srcpkgcache=)

for sdk in "${sdks[@]}"; do
    version=$(apt-cache "${as_if_removed[@]}" policy "$sdk" | awk '/Candidate:/ { print $2 }')
    echo "$sdk: ${version:-(none)}"
    [[ "$version" == *ubuntu* ]] || die "$sdk has no Ubuntu package."
done

sudo apt-get "${as_if_removed[@]}" install -y --no-remove --download-only "${sdks[@]}" ||
    die "the new packages can't be installed or downloaded."

step "4. Remove the old packages"
# Ubuntu's own packages have "ubuntu" in their version: they stay.
mapfile -t old < <(dpkg-query -W -f '${Package}|${db:Status-Abbrev}|${Version}\n' |
    awk -F'|' -v names="$names" '$1 ~ names && $2 !~ /^un/ && $3 !~ /ubuntu/ { print $1 }')

if [ "${#old[@]}" -eq 0 ]; then
    echo "None left."
else
    plan=$(apt-get purge --simulate "${old[@]}") || die "apt can't remove the old packages."
    others=$(awk -v names="$names" '($1 == "Remv" || $1 == "Purg") && $2 !~ names { print $2 }' <<< "$plan" | sort -u)
    [ -z "$others" ] || die "this would also remove other packages: $(tr '\n' ' ' <<< "$others")"

    printf '  %s\n' "${old[@]}"
    printf '\nRemove these and install .NET 8, 9 and 10? [y/N] ' > /dev/tty
    read -r answer < /dev/tty
    [[ "$answer" =~ ^[Yy]([Ee][Ss])?$ ]] || die "you didn't answer yes."

    removal_started=true
    sudo apt-get purge -y "${old[@]}" || die "the removal failed."
fi

step "5. Install"
removal_started=true
sudo apt-get install -y "${sdks[@]}" || die "the install failed."

step "6. Result"
hash -r
readlink -f "$(command -v dotnet)"
cat /etc/dotnet/install_location 2>/dev/null
installed=$(dotnet --list-sdks) || die "dotnet doesn't run."
echo "$installed"
for major in 8 9 10; do
    grep -q "^$major\." <<< "$installed" || die "the .NET $major SDK is missing."
done

printf '\nDONE: .NET 8, 9 and 10 are installed. Reload VS Code, then build the project.\n'
