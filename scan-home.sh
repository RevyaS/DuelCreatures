#!/usr/bin/env bash
# Linux: shows what takes up space in your home folder, which app owns it, and what to do with it.
# Only reads: no sudo, deletes and moves nothing. Prints recommendations, and writes them with the full lists
# to home-scan-report.txt beside this script.
# The report names your files and folders: read it before you share it.
#
# Run: bash scan-home.sh

set -uo pipefail
export LC_ALL=C

min_folder_mb=200
min_known_mb=50
min_file_mb=300
max_rows=60

cd "$(dirname "${BASH_SOURCE[0]}")" || exit 1
report="home-scan-report.txt"
work=$(mktemp -d) || exit 1
trap 'rm -f "$work/totals" "$work/apps" "$work/rows"; rmdir "$work"' EXIT

section() { printf '\n===== %s =====\n' "$1"; }

# Path in the home folder | who uses it | what to do. A folder that isn't here is unknown, not useless.
known_folders() {
    cat <<'EOF'
.local/share/Trash|Trash|DELETE: empty the trash
.cache|All apps|DELETE: close the apps first; they make it again
.cache/huggingface|AI models|CHECK: downloads again when needed
.config/Code/Cache|VS Code|DELETE: close VS Code first
.config/Code/CachedData|VS Code|DELETE: close VS Code first
.config/Code/CachedExtensionVSIXs|VS Code|DELETE: installers of extensions
.config/Code/User/workspaceStorage|VS Code|CHECK: state per project, also of projects you deleted
.config/Code/User/globalStorage|VS Code extensions|KEEP
.vscode/extensions|VS Code extensions|CHECK: uninstall extensions inside VS Code
.local/share/Steam|Steam|MOVE: Steam > Settings > Storage
.steam|Steam|KEEP: move the games inside Steam
.var/app|Flatpak apps|CHECK: uninstall the apps you do not use
.local/share/flatpak|Flatpak apps|CHECK: flatpak uninstall --unused
.wine|Wine (Windows apps)|CHECK: may hold programs and saves
.local/share/lutris|Lutris|CHECK: uninstall inside Lutris
.local/share/bottles|Bottles|CHECK: may hold programs and saves
Games|Games|CHECK: may hold saves
.nuget/packages|.NET projects|KEEP: needed to build offline
.dotnet|.NET SDK|KEEP: only old versions in sdk/ can go
.templateengine|.NET templates|KEEP
.local/share/godot|Godot|CHECK: export templates of old versions
.local/share/NuGet|NuGet|DELETE: download cache, but needs internet to fill again
.npm|Node.js|DELETE: npm cache clean --force
.gradle|Android and Java builds|DELETE: downloads again, needs internet
.m2|Java builds|DELETE: downloads again, needs internet
.cargo|Rust|CHECK: also holds installed programs
.rustup|Rust|CHECK: old toolchains
.pyenv|Python|CHECK: old versions
.conda|Python|CHECK: old environments
miniconda3|Python|CHECK: old environments
anaconda3|Python|CHECK: old environments
.nvm|Node.js|CHECK: old versions
Android/Sdk|Android Studio, Godot export|CHECK: remove old versions in the SDK Manager
.android|Android emulators|CHECK: remove unused emulators in Android Studio
.local/share/JetBrains|JetBrains apps|CHECK: folders of old versions
.ollama|Ollama (AI models)|CHECK: ollama list, then ollama rm
.local/share/docker|Docker|CHECK: docker system df
.local/share/containers|Podman|CHECK: podman system df
.local/share/libvirt|Virtual machines|MOVE
.local/share/gnome-boxes|Virtual machines|MOVE
VirtualBox VMs|Virtual machines|MOVE: inside VirtualBox
.mozilla|Firefox|KEEP: passwords and bookmarks
.thunderbird|Thunderbird|KEEP: your mail
.config/google-chrome|Chrome|KEEP: clear the cache inside Chrome
.config/BraveSoftware|Brave|KEEP: clear the cache inside Brave
.config/discord|Discord|KEEP: only its Cache folder can go
.local/share/keyrings|Passwords|KEEP: never delete
.ssh|SSH keys|KEEP: never delete
.gnupg|GPG keys|KEEP: never delete
Downloads|You|MOVE
Videos|You|MOVE
Pictures|You|MOVE
Music|You|MOVE
Documents|You|MOVE
EOF
}

# One pass over the home folder. Writes: kind, size in bytes, newest change, path.
# Kinds: total, folder (up to 4 levels deep), build (what a build or package manager made in a project), file.
scan() {
    nice -n 19 find "$HOME" -xdev -type f -printf '%b\t%TY-%Tm-%Td\t%n\t%D:%i\t%P\n' 2>/dev/null |
        awk -F '\t' -v OFS='\t' -v min_file="$min_file_mb" '
            NF != 5 { next }                    # a file name with a tab or a line break
            $3 > 1 && seen[$4]++ { next }       # a hard link to a file already counted
            {
                size = $1 * 512; path = $5
                total += size
                parts = split(path, part, "/")
                folder = ""; build = ""; prefix = ""
                for (i = 1; i < parts; i++) {
                    prefix = prefix (i > 1 ? "/" : "") part[i]
                    if (i <= 4) {
                        sizes[prefix] += size
                        if ($2 > newest[prefix]) newest[prefix] = $2
                    }
                    if (build == "" && part[1] !~ /^\./ &&
                        (part[i] ~ /^(node_modules|\.godot|\.venv|venv)$/ ||
                         (part[i] ~ /^(bin|obj)$/ && part[i + 1] ~ /^(Debug|Release|project\.assets\.json)$/)))
                        build = prefix
                }
                if (build != "") {
                    builds[build] += size
                    if ($2 > build_newest[build]) build_newest[build] = $2
                }
                if (size >= min_file * 1048576) printf "file\t%.0f\t%s\t%s\n", size, $2, path
            }
            END {
                printf "total\t%.0f\t-\t-\n", total
                for (p in sizes) printf "folder\t%.0f\t%s\t%s\n", sizes[p], newest[p], p
                for (p in builds) printf "build\t%.0f\t%s\t%s\n", builds[p], build_newest[p], p
            }' > "$work/totals"
}

# Prints the biggest rows of a kind. $1 = kind, $2 = smallest size in MB.
biggest() {
    printf '%10s  %-10s  %s\n' SIZE NEWEST PATH
    awk -F '\t' -v kind="$1" -v min="$2" '$1 == kind && $2 >= min * 1048576' "$work/totals" |
        sort -t "$(printf '\t')" -k2,2nr | awk -F '\t' -v rows="$max_rows" '
            NR <= rows { printf "%7.2f GB  %-10s  ~/%s\n", $2 / 1073741824, $3, $4 }
            END { if (NR == 0) print "  (none)"; if (NR > rows) print "  ... and " NR - rows " smaller ones" }'
}

# One row per folder that matters: action, size, newest change, path, who uses it, note.
recommend() {
    : > "$work/apps"
    local flatpak_known=0
    if command -v flatpak > /dev/null && flatpak list --app --columns=application > "$work/apps" 2>/dev/null; then
        flatpak_known=1
    fi
    known_folders | awk -v OFS='\t' -v min_known="$min_known_mb" -v min_folder="$min_folder_mb" \
        -v apps="$work/apps" -v totals="$work/totals" -v flatpak_known="$flatpak_known" '
        function row(action, p, who, note) { print action, size[p], newest[p], "~/" p, who, note }
        # Whether a folder above p is in the list.
        function inside(p, list) {
            while (sub(/\/[^\/]*$/, "", p)) if (p in list) return 1
            return 0
        }
        BEGIN {
            while ((getline line < apps) > 0) installed[line] = 1
            while ((getline line < totals) > 0) {
                split(line, f, "\t")
                if (f[1] == "folder") { size[f[4]] = f[2]; newest[f[4]] = f[3] }
                if (f[1] == "build" && f[2] >= min_known * 1048576)
                    print "DELETE", f[2], f[3], "~/" f[4], "Project build output", "the project makes it again, some need internet"
            }
        }
        {
            split($0, k, "|"); p = k[1]; known[p] = 1
            up = p
            while (sub(/\/[^\/]*$/, "", up)) holds_known[up] = 1
            if (size[p] < min_known * 1048576) next
            action = k[3]; sub(/:.*/, "", action)
            note = k[3]; if (!sub(/^[A-Z]+: */, "", note)) note = ""
            row(action, p, k[2], note)
        }
        END {
            for (p in size) {
                if (flatpak_known && p ~ /^\.var\/app\/[^\/]+$/) {
                    app = p; sub(/^\.var\/app\//, "", app)
                    if (!(app in installed) && size[p] >= min_known * 1048576)
                        row("CHECK", p, "Uninstalled Flatpak app", "delete it if you do not need its saves and settings")
                }
                if (size[p] >= min_folder * 1048576 && !(p in known) && !(p in holds_known) && !inside(p, known))
                    unknown[p] = 1
            }
            # Only the topmost unknown folder: its size includes the ones inside it.
            for (p in unknown) if (!inside(p, unknown)) row("CHECK", p, "Unknown to this script", "look inside before you decide")
        }' > "$work/rows"
}

# Prints the recommendations, grouped by action.
show_recommendations() {
    local action title
    for action in DELETE MOVE CHECK KEEP; do
        case $action in
            DELETE) title="CAN BE DELETED (pwede i-delete)" ;;
            MOVE) title="MOVE TO THE OTHER DRIVE (ibalhin sa laing drive)" ;;
            CHECK) title="CHECK FIRST (i-check una)" ;;
            KEEP) title="KEEP (pabilinon)" ;;
        esac
        printf '\n--- %s ---\n' "$title"
        awk -F '\t' -v action="$action" '$1 == action' "$work/rows" | sort -t "$(printf '\t')" -k2,2nr |
            awk -F '\t' '
                { printf "%7.2f GB  %s\n            %s%s (last change %s)\n", $2 / 1073741824, $4, $5, ($6 == "" ? "" : ": " $6), $3 }
                END { if (NR == 0) print "  (none)" }'
    done
    printf '\nThese are suggestions: nothing was deleted or moved. A folder can include another one in the list.\n'
}

collect() {
    echo "Scanned on $(date +%F). NEWEST = the last time a file in there changed; an old date is a hint, not"
    echo "proof, that it's unused: games and SDKs are used without being changed."

    section "Disk"
    df -hT "$HOME"
    awk -F '\t' '$1 == "total" { printf "\nFiles in your home folder: %.2f GB\n", $2 / 1073741824 }' "$work/totals"

    section "Recommendations"
    show_recommendations
    section "Biggest folders ($min_folder_mb MB or more; a folder includes the ones inside it)"
    biggest folder "$min_folder_mb"
    section "Biggest files ($min_file_mb MB or more)"
    biggest file "$min_file_mb"
}

[ "$(id -u)" -ne 0 ] || { echo "Run it as yourself, without sudo."; exit 1; }
echo "Scanning $HOME: this can take a few minutes..."
scan
[ -s "$work/totals" ] || { echo "The scan failed." >&2; exit 1; }
recommend || { echo "Could not work out the recommendations." >&2; exit 1; }
collect > "$report" 2>&1 || { echo "Could not write $PWD/$report" >&2; exit 1; }
show_recommendations
printf '\nFull report: %s\n' "$PWD/$report"
