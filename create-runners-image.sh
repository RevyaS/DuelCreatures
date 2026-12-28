#!/usr/bin/env bash
# Linux: makes runners.img, one big file with an ext4 filesystem inside, on a drive that can't be formatted.
# Wine and Proton need a Linux filesystem; the drive's own files are not touched.
# Puts mount-runners.sh and README-runners.txt beside it, and mounts it on /mnt/runners.
#
# Run: bash create-runners-image.sh /folder/on/the/other/drive [size in GB, 40 when left out]

set -uo pipefail
export LC_ALL=C PATH="$PATH:/usr/sbin:/sbin"

spare_mb=1024
smallest_gb=5

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
folder=${1:-}
size_gb=${2:-40}

step() { printf '\n===== %s =====\n' "$1"; }
die() { printf '\nMIHUNONG: %s\n' "$1"; exit 1; }

ask() {
    while true; do
        printf '\n%s [y/n] ' "$1"
        read -r answer < /dev/tty || die "walay tubag."
        case ${answer,,} in y) return 0 ;; n) return 1 ;; esac
    done
}

write_readme() {
    cat > "$folder/README-runners.txt" <<EOF
UNSA NI?
runners.img: usa ka file nga murag drive (ext4, $size_gb GB). Naa sa sulod ang Wine/Proton versions sa Lutris
ug Steam sa Linux. AYAW I-DELETE, I-RENAME, O IBALHIN, kay dili na mogana ang mga games nga naggamit ani.

MGA FILE DIRI
  runners.img          ang sulod
  mount-runners.sh     ang script nga mo-mount sa runners.img
  README-runners.txt   kini

UNSAON PAG-MOUNT (sa Linux, before ablihan ang Lutris o Steam)
  1. Ablihi ang terminal diri nga folder
  2. bash mount-runners.sh
  Makita ang sulod sa /mnt/runners

AUTOMATIC INIG BOOT (kausa ra buhaton)
  bash mount-runners.sh --at-boot

I-UNMOUNT (i-close una ang mga games, Lutris, ug Steam)
  bash mount-runners.sh --unmount

IBALHIN ANG RUNNERS PADULONG DIRI (kausa ra buhaton, naa sa DuelCreatures repo ang script)
  bash move-game-runners.sh /mnt/runners

KUNG DILI MAKITA SA LUTRIS O STEAM ANG VERSIONS
  Siguro wala naka-mount. I-close sila, i-run ang mount-runners.sh, dayon ablihi balik.

KUNG NAKA-DUAL BOOT SA WINDOWS
  I-off ang Fast Startup sa Windows, kay basin ma-read-only ang drive sa Linux.
EOF
}

step "1. Check"
[ "$(id -u)" -ne 0 ] || die "i-run as imong kaugalingong user, walay sudo."
[ -n "$folder" ] || die "ihatag ang folder: bash create-runners-image.sh /path/sa/folder [GB]"
[[ "$folder" == /* && -d "$folder" ]] || die "walay folder nga '$folder'. Kinahanglan full path, ug naka-mount ang drive."
folder=${folder%/}
[[ "$size_gb" =~ ^[0-9]{1,4}$ && "$((10#$size_gb))" -ge "$smallest_gb" ]] || die "ang size kay whole number in GB, $smallest_gb pataas."
size_gb=$((10#$size_gb))
[ -f "$here/mount-runners.sh" ] || die "wala ang mount-runners.sh tapad aning script."
for tool in findmnt mkfs.ext4 e2fsck; do
    command -v "$tool" > /dev/null || die "wala ang $tool."
done

image="$folder/runners.img"
[ ! -e "$image" ] || die "naa nay $image. Dili nako siya i-overwrite. Para i-mount: bash \"$folder/mount-runners.sh\""
[ -w "$folder" ] || die "wala kay permission mosuwat sa $folder"

type=$(findmnt -n -o FSTYPE -T "$folder") || die "dili mabasa ang drive sa $folder"
case $type in
    cifs | smb* | nfs* | fuse.sshfs) die "network drive ($type) ang $folder. Local drive ang kinahanglan, kay maguba ang image kung maputol ang network." ;;
    vfat) die "FAT32 ang $folder: hangtod 4 GB ra ang usa ka file didto." ;;
esac
[ "$(stat -c %d "$folder")" != "$(stat -c %d "$HOME")" ] || die "parehas ra nga drive ang $folder ug ang imong /home, so walay ma-save nga space."

free_mb=$(df -Pm "$folder" | awk 'NR == 2 { print $4 }')
needed_mb=$((size_gb * 1024 + spare_mb))
[ "$free_mb" -ge "$needed_mb" ] || die "kulang ang space: $((free_mb / 1024)) GB ang free, $((needed_mb / 1024)) GB ang kinahanglan."
echo "OK: $folder ($type), $((free_mb / 1024)) GB ang free"

ask "Maghimo ug $size_gb GB nga file sa $image?" || exit 0

step "2. Himuon ang runners.img"
# Built under another name, so a half-made image is never taken for a finished one.
partial="$image.partial"
[ ! -e "$partial" ] || die "naay nabilin nga $partial gikan sa naputol nga run. I-delete una na."
trap 'rm -f "$partial"' EXIT
trap 'exit 130' INT TERM
# Takes the whole size now, so the drive can't run full under the image later.
if ! fallocate -l "${size_gb}G" "$partial" 2>/dev/null; then
    echo "Isulat ang tibuok $size_gb GB, so basin dugay ni..."
    dd if=/dev/zero of="$partial" bs=1M count=$((size_gb * 1024)) conv=fsync status=progress ||
        die "dili mahimo ang file."
fi
mkfs.ext4 -q -F -m 0 -L runners -E "root_owner=$(id -u):$(id -g)" "$partial" || die "dili mahimo ang ext4 sa sulod."
mv "$partial" "$image" || die "dili ma-rename ang $partial"
echo "OK: $image"

step "3. Ibutang ang mount script ug README"
cp "$here/mount-runners.sh" "$folder/mount-runners.sh" && write_readme || die "dili masulatan ang $folder"
echo "OK: mount-runners.sh, README-runners.txt"

step "4. I-mount"
bash "$folder/mount-runners.sh" || exit 1
if ask "I-mount siya automatic inig boot?"; then
    bash "$folder/mount-runners.sh" --at-boot
fi

step "Human"
echo "SUNOD NGA BUHATON:"
echo "  bash move-game-runners.sh /mnt/runners"
echo "Kung wala nimo gi-automatic, i-run ni matag boot before ablihan ang Lutris o Steam:"
printf '  bash "%s/mount-runners.sh"\n' "$folder"
