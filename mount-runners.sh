#!/usr/bin/env bash
# Linux: mounts runners.img, the file that holds the Wine/Proton versions of Lutris and Steam, on /mnt/runners.
# Keep this script in the same folder as runners.img (create-runners-image.sh puts a copy there).
#
#   bash mount-runners.sh             mount it now
#   bash mount-runners.sh --at-boot   mount it now and at every start of the computer
#   bash mount-runners.sh --unmount   unmount it

set -uo pipefail
export LC_ALL=C PATH="$PATH:/usr/sbin:/sbin"

mount_point=/mnt/runners
fstab=/etc/fstab
image="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/runners.img"

die() { printf '\nMIHUNONG: %s\n' "$1"; exit 1; }
is_mounted() { findmnt -n -M "$mount_point" > /dev/null; }
# fstab separates its columns with spaces, so a space in a path is written as \040.
for_fstab() { printf '%s' "${1// /\\040}"; }

mount_image() {
    if is_mounted; then
        echo "Naka-mount na daan sa $mount_point"
        return
    fi
    [ -f "$image" ] || die "wala ang $image. Dapat tapad sila aning script."

    # Repairs what an unclean shutdown left behind. 0 = fine, 1 = repaired.
    sudo e2fsck -p "$image"
    [ $? -le 1 ] || die "naay problema ang sulod sa $image. I-run: sudo e2fsck -f \"$image\""

    sudo mkdir -p "$mount_point" && sudo mount -o loop,noatime "$image" "$mount_point" ||
        die "dili ma-mount ang $image"
    echo "OK: naka-mount na sa $mount_point. Pwede na nimo ablihan ang Lutris ug Steam."
}

mount_at_boot() {
    if findmnt -s -n -M "$mount_point" > /dev/null; then
        echo "Naa na daan sa $fstab: automatic na siya ma-mount."
        return
    fi
    local drive
    drive=$(findmnt -n -o TARGET -T "$image") || die "dili mabasa asa nga drive ang $image"
    if ! findmnt -s -n -M "$drive" > /dev/null; then
        echo
        echo "Dili pa pwede ang automatic, kay ang drive mismo ($drive) wala pa ma-mount inig boot."
        echo "IMONG BUHATON:"
        echo "  1. Ablihi ang Disks app, pilia ang partition sa $drive"
        echo "  2. Gear icon > Edit Mount Options > i-off ang User Session Defaults"
        echo "  3. I-check ang Mount at system startup, dayon OK, ug i-restart ang computer"
        echo "  4. Sa bag-o nga path sa drive: bash mount-runners.sh --at-boot"
        return 1
    fi

    # nofail: the computer still starts when the drive or the image is missing.
    local line
    line="$(for_fstab "$image") $mount_point ext4 loop,noatime,nofail,x-systemd.requires-mounts-for=$(for_fstab "$drive") 0 0"
    sudo cp -p "$fstab" "$fstab.before-runners" || die "dili ma-backup ang $fstab"
    printf '\n# Wine/Proton versions of Lutris and Steam\n%s\n' "$line" | sudo tee -a "$fstab" > /dev/null ||
        die "dili masulatan ang $fstab. Naa ang backup sa $fstab.before-runners"
    sudo systemctl daemon-reload
    echo "OK: automatic na siya ma-mount inig boot. Backup: $fstab.before-runners"
}

case "${1:-}" in
    "") mount_image ;;
    --at-boot) mount_image && mount_at_boot ;;
    --unmount)
        is_mounted || { echo "Wala siya naka-mount."; exit 0; }
        sudo umount "$mount_point" || die "gigamit pa. I-close una ang mga games, Lutris, ug Steam (Steam > Exit)."
        echo "OK: na-unmount na."
        ;;
    *) die "wala ko kaila sa '$1'. Pwede: walay option, --at-boot, o --unmount" ;;
esac
