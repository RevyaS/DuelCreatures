#!/usr/bin/env bash
# Weiss Schwarz freeze test (see Weiss-Freeze-Linux-Checklist.md).
#
#   ./weiss-freeze-test.sh 1        Weiss Schwarz, walay editor, Vulkan
#   ./weiss-freeze-test.sh 2        Weiss Schwarz, walay editor, OpenGL
#   ./weiss-freeze-test.sh 3        YuGiOh, walay editor, Vulkan (para i-compare)
#   ./weiss-freeze-test.sh 4        Ablihi ang editor (i-off ang Embed Game, dayon F6 sa WeissSchwarzSession)
#   ./weiss-freeze-test.sh after    Human sa restart: kuhaa ang logs sa niaging boot
#   ./weiss-freeze-test.sh report   I-pack ang tanang logs sa usa ka file para ipadala
#
# Ang matag test kay mosugod og monitors (memory/CPU, GPU, dmesg) sa background, ug ang tanan kay ma-save sa $LOGS.
# Inig mogawas ang board, i-click ang lain nga window. Kung mopilit ug molihok pa ang SSH: pkill -f godot

# ==== ILISI NI ====
GODOT=/path/to/godot              # ang Godot executable (Mono/.NET version)
PROJECT=/path/to/DuelCreatures    # ang folder nga naay project.godot
# ==================

LOGS="$HOME/weiss-freeze-logs"
WEISS_SCENE="res://Games/WeissSchwarz/Board/WeissSchwarzSession.tscn"

set -u
mkdir -p "$LOGS"

fail() { echo "ERROR: $*" >&2; exit 1; }

check_paths() {
    [ -x "$GODOT" ] || fail "Walay Godot sa GODOT=$GODOT (ilisi sa ibabaw sa script)"
    [ -f "$PROJECT/project.godot" ] || fail "Walay project.godot sa PROJECT=$PROJECT (ilisi sa ibabaw sa script)"
}

# The YuGiOh session scene, found in the project
yugioh_scene() {
    local file
    file=$(find "$PROJECT/Games/YuGiOh" -name "*Session*.tscn" | head -1)
    [ -n "$file" ] || fail "Walay YuGiOh session scene sa $PROJECT/Games/YuGiOh"
    echo "res://${file#"$PROJECT"/}"
}

MONITOR_PIDS=()

start_monitors() {
    local tag=$1
    echo "== Monitors: $LOGS/*-$tag.log"

    # Memory and CPU every second, with a timestamp
    ( while true; do
        echo "--- $(date +%T)"
        free -m | head -3
        ps -eo pid,rss,%mem,%cpu,comm --sort=-rss | grep -iE "godot|PID" | head -5
        sleep 1
      done ) > "$LOGS/mem-$tag.log" 2>&1 &
    MONITOR_PIDS+=($!)

    # GPU, whichever tool this machine has
    if command -v nvidia-smi >/dev/null; then
        nvidia-smi --query-gpu=timestamp,utilization.gpu,memory.used,memory.total,temperature.gpu --format=csv -l 1 > "$LOGS/gpu-$tag.log" 2>&1 &
        MONITOR_PIDS+=($!)
    elif command -v radeontop >/dev/null; then
        radeontop -d "$LOGS/gpu-$tag.log" > /dev/null 2>&1 &
        MONITOR_PIDS+=($!)
    elif command -v intel_gpu_top >/dev/null; then
        sudo -n true 2>/dev/null && { sudo intel_gpu_top -o "$LOGS/gpu-$tag.log" > /dev/null 2>&1 & MONITOR_PIDS+=($!); } \
            || echo "   (intel_gpu_top kinahanglan og sudo: i-run una ang 'sudo -v')"
    else
        echo "   (walay GPU monitor: nvidia-smi, radeontop o intel_gpu_top)"
    fi

    # Kernel messages (GPU hangs, OOM)
    if sudo -n true 2>/dev/null; then
        sudo dmesg -w > "$LOGS/dmesg-$tag.log" 2>&1 &
        MONITOR_PIDS+=($!)
    else
        echo "   (dmesg kinahanglan og sudo: i-run una ang 'sudo -v', o tan-awa ang 'after' human sa restart)"
    fi

    lspci | grep -iE "vga|3d" > "$LOGS/gpu-info.txt" 2>&1
    "$GODOT" --version > "$LOGS/godot-version.txt" 2>&1
}

stop_monitors() {
    for pid in "${MONITOR_PIDS[@]}"; do kill "$pid" 2>/dev/null; done
    sudo -n pkill -f "dmesg -w" 2>/dev/null
}

run_game() {
    local tag=$1; shift
    check_paths
    start_monitors "$tag"
    trap stop_monitors EXIT
    echo "== Test $tag: inig mogawas ang board, i-click ang lain nga window."
    echo "== Godot log: $LOGS/godot-$tag.log"
    "$GODOT" --path "$PROJECT" --verbose "$@" 2>&1 | tee "$LOGS/godot-$tag.log"
    echo "== Nahuman ang test $tag. Wala ba nipilit? Isulat sa $LOGS/notes.txt"
}

case "${1:-}" in
    1) run_game "1-weiss-vulkan" "$WEISS_SCENE" ;;
    2) run_game "2-weiss-opengl" --rendering-driver opengl3 "$WEISS_SCENE" ;;
    3) check_paths; run_game "3-yugioh-vulkan" "$(yugioh_scene)" ;;
    4)
        echo "== Sa Game tab (ibabaw, tupad sa 2D/3D/Script), i-off ang 'Embed Game on Next Play'."
        echo "== Dayon ablihi ang WeissSchwarzSession.tscn, F6, ug i-click ang editor."
        run_game "4-editor" --editor
        ;;
    after)
        journalctl -b -1 -p warning --no-pager | tail -300 > "$LOGS/journal-previous-boot.log"
        echo "== $LOGS/journal-previous-boot.log"
        echo "== Mga suspicious nga linya:"
        grep -iE "oom|out of memory|gpu hang|ring.*timeout|xid|device_lost|vulkan|i915|amdgpu|nvrm" "$LOGS/journal-previous-boot.log" \
            || echo "   (walay nakit-an)"
        ;;
    report)
        out="$HOME/weiss-freeze-report-$(date +%Y%m%d-%H%M).tar.gz"
        tar -czf "$out" -C "$(dirname "$LOGS")" "$(basename "$LOGS")"
        echo "== Ipadala ni: $out"
        ;;
    *)
        sed -n '2,13p' "$0"
        exit 1
        ;;
esac
