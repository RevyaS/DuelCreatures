#!/usr/bin/env bash
# Linux: installs the newest .NET SDK 10.0.4xx in ~/.dotnet and makes it the default for your user.
# C# Dev Kit asks for 10.0.400 or newer, and Ubuntu's packages stop at 10.0.1xx. Those packages stay as they are.
#
# Needs internet, not sudo. Run it again to update. Writes dotnet-install-log.txt beside this script.
#
# Run: bash install-dotnet-home.sh

set -uo pipefail
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

dir="$HOME/.dotnet"
profile="$HOME/.profile"
settings="$HOME/.config/Code/User/settings.json"
project="Duel Creatures.csproj"
needed_mb=2000

cd "$(dirname "${BASH_SOURCE[0]}")" || exit 1
exec > >(tee dotnet-install-log.txt) 2>&1

step() { printf '\n===== %s =====\n' "$1"; }
die() { printf '\nSTOPPED: %s\n' "$1"; exit 1; }

installer=$(mktemp) || exit 1
trap 'rm -f "$installer"' EXIT

step "1. Checks"
[ "$(id -u)" -ne 0 ] || die "run it as yourself, without sudo."
command -v curl > /dev/null || die "curl is missing: sudo apt install curl"
free_mb=$(df -Pm "$HOME" | awk 'NR == 2 { print $4 }')
[ "$free_mb" -ge "$needed_mb" ] || die "only $free_mb MB free in your home folder; $needed_mb MB is needed."
echo "OK ($free_mb MB free)"

step "2. Install in $dir"
curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$installer" || die "could not download Microsoft's installer."
bash "$installer" --channel 10.0.4xx --install-dir "$dir" --no-path || die "the .NET 10 SDK was not installed."
# Only the runtimes: SDK 10 builds these versions, but running their programs needs them.
for channel in 9.0 8.0; do
    bash "$installer" --channel "$channel" --runtime dotnet --install-dir "$dir" --no-path ||
        die "the .NET $channel runtime was not installed."
done

step "3. Verify"
export DOTNET_ROOT="$dir" PATH="$dir:$PATH"
sdks=$("$dir/dotnet" --list-sdks) || die "$dir/dotnet doesn't run."
runtimes=$("$dir/dotnet" --list-runtimes) || die "$dir/dotnet doesn't run."
printf '%s\n%s\n' "$sdks" "$runtimes"
grep -qE '^10\.0\.4[0-9]{2} ' <<< "$sdks" || die "SDK 10.0.4xx is missing."
for major in 8 9; do
    grep -q "^Microsoft\.NETCore\.App $major\." <<< "$runtimes" || die "the .NET $major runtime is missing."
done

step "4. Make it the default"
if grep -qs '^export DOTNET_ROOT="\$HOME/\.dotnet"' "$profile"; then
    echo "$profile already has it."
else
    if [ -e "$profile" ]; then cp -p "$profile" "$profile.before-dotnet" || die "could not back up $profile."; fi
    cat >> "$profile" <<'EOF' || die "could not write the profile."

# .NET in the home folder comes before the one from apt
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
EOF
    echo "Added to $profile"
fi

# Only the exact path from before is replaced; other settings stay.
if grep -qs '"/usr/bin/dotnet"' "$settings"; then
    cp -p "$settings" "$settings.before-dotnet" || die "could not back up the VS Code settings."
    sed -i "s|\"/usr/bin/dotnet\"|\"$dir/dotnet\"|g" "$settings" || die "could not change the VS Code settings."
    echo "VS Code settings now use $dir/dotnet"
else
    echo "VS Code settings don't name /usr/bin/dotnet: nothing to change."
fi

step "5. Restore the project's packages"
if [ -e "$project" ]; then
    "$dir/dotnet" restore "$project" || echo "The restore failed, but .NET itself is installed."
else
    echo "$project isn't beside this script: skipped."
fi

printf '\nDONE. Log out and log in again, then open VS Code.\n'
