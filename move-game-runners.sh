#!/usr/bin/env bash
# Linux: moves the Wine/Proton versions of Lutris and Steam to another drive, and leaves a link in their place.
# Tells you what to do at each step. The original is deleted only after you tested a game and answered yes.
# Can be stopped at any question and run again: it continues where it was.
#
# Run: bash move-game-runners.sh /path/to/the/other/drive

set -uo pipefail
export LC_ALL=C

folder_on_drive="game-runners"
spare_mb=1024

lutris_folder="$HOME/.local/share/lutris/runners"
steam_folder="$HOME/.local/share/Steam/compatibilitytools.d"

step() { printf '\n===== %s =====\n' "$1"; }
die() { printf '\nMIHUNONG: %s\n' "$1"; exit 1; }

# Asks until the answer is one of the letters. $1 = question, $2 = letters. The answer goes in $answer.
ask() {
    while true; do
        printf '\n%s [%s] ' "$1" "$2"
        read -r answer < /dev/tty || die "walay tubag."
        answer=${answer,,}
        [[ "$answer" =~ ^[a-z]$ && "$2" == *"$answer"* ]] && return
    done
}

size_mb() { du -sm "$1" | cut -f1; }

# Moving files that are in use would break them.
wait_until_closed() {
    while pgrep -x 'steam|wineserver' > /dev/null || pgrep -f 'bin/lutris' > /dev/null; do
        echo
        echo "IMONG BUHATON: i-close ang tanang games, ang Lutris, ug ang Steam (Steam > Exit, dili lang ang window)."
        ask "Na-close na? y = oo, n = undang una" "y/n"
        [ "$answer" = y ] || exit 0
    done
}

choose_drive() {
    step "Ang laing drive"
    drive=${1:-}
    if [ -z "$drive" ]; then
        echo "Mga drive nga pwede (Linux filesystem):"
        findmnt -n -l -t ext4,btrfs,xfs -o TARGET,FSTYPE,AVAIL
        printf '\nI-type ang path sa laing drive (sama sa /mnt/data): '
        read -r drive < /dev/tty || die "walay tubag."
    fi
    drive=${drive%/}
    [[ "$drive" == /* && -d "$drive" ]] || die "walay folder nga '$drive'. Kinahanglan full path, ug naka-mount ang drive."

    local mount type options
    mount=$(findmnt -n -o TARGET -T "$drive") || die "dili mabasa ang drive sa $drive."
    type=$(findmnt -n -o FSTYPE -T "$drive")
    options=$(findmnt -n -o OPTIONS -T "$drive")
    case $type in
        ext4 | btrfs | xfs) ;;
        *) die "$type ang filesystem sa $drive. Kinahanglan ext4, btrfs, o xfs para mogana ang Wine ug Proton." ;;
    esac
    [[ ",$options," != *,noexec,* ]] || die "naka-noexec ang $mount, so dili maka-run ug programs didto."
    [ "$(stat -c %d "$drive")" != "$(stat -c %d "$HOME")" ] ||
        die "parehas ra nga drive ang $drive ug ang imong /home, so walay ma-save nga space."

    root="$drive/$folder_on_drive"
    if ! mkdir -p "$root" 2>/dev/null || [ ! -w "$root" ]; then
        echo "IMONG BUHATON: wala kay permission didto. I-run ni, dayon i-run balik ang script:"
        printf '  sudo mkdir -p "%s" && sudo chown "$USER": "%s"\n' "$root" "$root"
        exit 1
    fi
    echo "OK: $mount ($type)"

    if ! findmnt -s -n -M "$mount" > /dev/null; then
        echo
        echo "BANTAYI: wala sa /etc/fstab ang $mount, so basin dili siya automatic ma-mount inig boot."
        echo "Kung dili siya mounted, dili makita sa Lutris ug Steam ang ilang Wine/Proton versions."
        echo "Ma-set na sa Disks app: pilia ang partition > gear icon > Edit Mount Options."
        ask "Ipadayon gihapon? y = oo, n = undang una" "y/n"
        [ "$answer" = y ] || exit 0
    fi
}

# Copies a folder to the drive, checks the copy, and puts a link in its place. $1 = folder, $2 = copy.
# The original stays beside it as <folder>.old.
move_out() {
    local src=$1 dest=$2 free differences
    free=$(df -Pm "$root" | awk 'NR == 2 { print $4 }')
    if [ "$free" -lt $(($(size_mb "$src") + spare_mb)) ]; then
        die "kulang ang space sa laing drive ($free MB ra ang free)."
    fi

    echo
    echo "1/3 Gi-copy... (ayaw i-close ang terminal)"
    rsync -aHAX --info=progress2 "$src/" "$dest/" || die "napakyas ang copy. Walay nausab sa original."

    echo "2/3 Gi-check kung parehas ang copy... (basin pila ka minuto)"
    differences=$(rsync -aHAXnci --delete "$src/" "$dest/") || die "napakyas ang pag-check. Walay nausab sa original."
    if [ -n "$differences" ]; then
        head -n 10 <<< "$differences"
        die "dili parehas ang copy. Walay nausab sa original."
    fi

    echo "3/3 Gi-ilisan ug link ang original..."
    mv -T "$src" "$src.old" || die "dili ma-rename ang $src."
    if ! ln -s "$dest" "$src"; then
        mv -T "$src.old" "$src"
        die "dili mahimo ang link. Gibalik ang original."
    fi
    echo "OK. Naa pa ang original sa $src.old"
}

put_back() {
    local src=$1 dest=$2
    wait_until_closed
    rm "$src" && mv -T "$src.old" "$src" || die "dili mabalik. Naa ang original sa $src.old"
    echo "Gibalik ang original. Naa pa ang copy sa $dest; pwede nimo na i-delete."
}

delete_original() {
    local src=$1 dest=$2 missing
    wait_until_closed
    missing=$(rsync -aHAXni --ignore-existing "$src.old/" "$dest/" | grep '^>f') || true
    if [ -n "$missing" ]; then
        head -n 10 <<< "$missing"
        die "naay files sa original nga wala sa laing drive. Walay gi-delete."
    fi
    # -f: some runner files are read-only, and rm would ask about each of them.
    rm -rf -- "$src.old" || die "wala ma-delete tanan sa $src.old"
    echo "Na-delete na ang original. Free sa main drive karon: $(df -Ph "$HOME" | awk 'NR == 2 { print $4 }')"
}

# Takes one folder through copy, test and clean-up. $1 = app, $2 = folder, $3 = name on the drive, $4 = how to test.
handle() {
    local app=$1 src=$2 dest="$root/$3" test_steps=$4
    step "$app"

    # Stopped between the rename and the link: start over with the original.
    if [ ! -e "$src" ] && [ ! -L "$src" ] && [ -d "$src.old" ]; then
        mv -T "$src.old" "$src" || die "dili mabalik ang $src.old"
    fi

    if [ -L "$src" ]; then
        if [ "$(readlink "$src")" != "$dest" ]; then
            echo "Link na daan ang $src, paingon sa $(readlink "$src"). Gi-skip."
            return
        fi
        [ -d "$src.old" ] || { echo "Human na: naa na sa $dest"; return; }
        [ -d "$dest" ] || die "wala ang $dest. Naka-mount ba ang laing drive?"
        echo "Nabalhin na, pero wala pa nimo na-confirm nga mogana."
    else
        [ -d "$src" ] || { echo "Walay $src. Gi-skip."; return; }
        [ ! -e "$src.old" ] || die "naa nay $src.old. I-check una unsa na."
        echo "$src: $(size_mb "$src") MB"
        ask "Ibalhin ni sa $dest? y = oo, n = i-skip" "y/n"
        [ "$answer" = y ] || return
        wait_until_closed
        move_out "$src" "$dest"
    fi

    printf '\nIMONG BUHATON (ayaw i-close kining terminal):\n%s\n' "$test_steps"
    echo
    echo "  y = mogana tanan: i-delete ang original para mo-luag ang main drive"
    echo "  n = naay dili mogana: ibalik ang original"
    echo "  l = unya na: pabilinon ang duha, i-run balik ang script inig human nimo ug test"
    ask "Mogana ba ang games?" "y/n/l"
    case $answer in
        y) delete_original "$src" "$dest" ;;
        n) put_back "$src" "$dest" ;;
        l) echo "Sige. Dili pa mo-luag ang main drive hangtod mo-tubag ka ug y." ;;
    esac
}

[ "$(id -u)" -ne 0 ] || die "i-run as imong kaugalingong user, walay sudo."
for tool in rsync findmnt pgrep; do
    command -v "$tool" > /dev/null || die "wala ang $tool. I-install una."
done

choose_drive "${1:-}"

handle "Lutris" "$lutris_folder" lutris-runners \
    "  1. Ablihi ang Lutris.
  2. I-run ang usa ka game nga naggamit ug bag-o nga Wine/Proton version.
  3. I-run ang usa ka game nga naggamit ug DAAN nga version.
  4. Siguroha nga makasulod ka sa game mismo ug naa ang imong save."

handle "Steam (GE-Proton)" "$steam_folder" steam-compatibilitytools \
    "  1. Ablihi ang Steam.
  2. Right-click sa usa ka game nga naggamit ug GE-Proton > Properties > Compatibility.
     Siguroha nga naa gihapon sa listahan ang version.
  3. I-run ang game, ug siguroha nga makasulod ka ug naa ang imong save.
  4. Kung naa kay Lutris games nga naggamit ug GE-Proton, i-run pud ang usa."

step "Human"
df -h "$HOME" "$drive"
echo
echo "Ayaw i-delete o i-rename ang $root, kay didto na mokuha ang Lutris ug Steam."
