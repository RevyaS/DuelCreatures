# Weiss Schwarz freeze: Linux checklist

**Ang problema:** samtang nagdagan ang `WeissSchwarzSession`, inig click sa gawas sa game window (o sa Godot editor),
mopilit ang tibuok screen: dili molihok ang mouse, pero padayon ang audio. Sa YuGiOh, Vanguard ug Hololive sessions
kay wala ni mahitabo.

**Ang tumong:** mahibal-an kung **memory**, **GPU**, o **CPU loop** ang hinungdan, ug makuha ang logs bisan mopilit.

## 0. I-set ang paths (ilisi ni)

I-paste ni sa matag terminal nga imong ablihan:

```bash
GODOT=/media/rev/DATA/Program_Files_Linux/Godot_v4.5.1-stable_mono_linux_x86_64/Godot_v4.5.1-stable_mono_linux.x86_64 # Godot executable (Mono)
PROJECT="/media/rev/DATA/Users/Files/Works/Revya/() H/Duel Maidens/Arc Engine based/DuelCreatures/" # ang folder nga naay project.godot
```

## 1. Sa dili pa i-run: mga monitor

**Terminal A: memory ug CPU**, gi-save kada segundo:

```bash
top -b -d 1 -o %MEM | grep -iE "godot|load average|MiB Mem|MiB Swap" | tee ~/top-weiss.log
```

**Terminal B: GPU** (usa ra, depende sa imong GPU):

```bash
nvidia-smi -l 1 | tee ~/gpu-weiss.log          # NVIDIA
radeontop -d ~/gpu-weiss.log                    # AMD
sudo intel_gpu_top -o ~/gpu-weiss.log           # Intel
```

Kung dili ka sigurado unsa imong GPU:

```bash
lspci | grep -iE "vga|3d"
```

**Terminal C: kernel messages:**

```bash
sudo dmesg -w | tee ~/dmesg-weiss.log
```

## 2. Labing maayo: SSH gikan sa laing device

Kung naa kay laing laptop o phone (Termux), mag-`ssh` sa Linux machine **sa dili pa mopilit**.

```bash
ssh user@ip-sa-linux-machine
```

Kung mopilit ang screen:

- **Molihok pa ang SSH:** buhi pa ang system; ang display/GPU ra ang na-stuck. I-run sa SSH:

  ```bash
  top -o %MEM
  ```

  ```bash
  sudo dmesg | tail -50
  ```

  Dayon i-kill ang Godot para mobalik ang screen nga dili na kinahanglan mag-restart:

  ```bash
  pkill -f godot
  ```

- **Dili na pud molihok ang SSH:** ang tibuok system ang nipilit. Kasagaran: naubos ang memory (nag-swap) o kernel/GPU hang.

## 3. Ang mga test (usa-usa, sa kani nga order)

Sa matag test: i-run, hulata nga mogawas ang board, dayon **i-click ang lain nga window** (pananglitan ang terminal).
Isulat kung **mopilit** o **dili**.

### Test 1: Weiss Schwarz, walay editor (Vulkan)

```bash
"$GODOT" --path "$PROJECT" --verbose res://Games/WeissSchwarz/Board/WeissSchwarzSession.tscn 2>&1 | tee ~/godot-weiss-vulkan.log
```

- Kung **dili mopilit** pero mopilit sa editor: ang editor ang hinungdan (embedding sa game window, o ang editor ug
  game nga dungan sa GPU). Laktawi ang test 2, adto sa test 4.

### Test 2: Weiss Schwarz, walay editor, OpenGL

```bash
"$GODOT" --path "$PROJECT" --verbose --rendering-driver opengl3 res://Games/WeissSchwarz/Board/WeissSchwarzSession.tscn 2>&1 | tee ~/godot-weiss-opengl.log
```

- Kung **dili mopilit** sa OpenGL pero mopilit sa Vulkan (test 1): Vulkan/GPU driver ang hinungdan.

### Test 3: YuGiOh, walay editor (Vulkan), para i-compare

```bash
"$GODOT" --path "$PROJECT" --verbose res://Games/YuGiOh/Board/YuGiOhSession.tscn 2>&1 | tee ~/godot-yugioh-vulkan.log
```

Kung lahi ang path sa YuGiOh session, pangitaa:

```bash
find "$PROJECT/Games/YuGiOh" -name "*Session*.tscn"
```

### Test 4: sa editor, walay embedding

1. Ablihi ang editor: `"$GODOT" --path "$PROJECT" --editor`
2. Sa **Game** tab (sa ibabaw, tupad sa 2D/3D/Script), i-off ang **Embed Game on Next Play**.
3. Ablihi ang `WeissSchwarzSession.tscn`, i-run (F6), dayon i-click ang editor.

## 4. Human sa restart (kung kinahanglan mag-restart)

Ang logs sa **niaging boot**:

```bash
journalctl -b -1 -p warning --no-pager | tail -200 > ~/journal-weiss.log
```

Pangitaa ang mga pulong:

| Pulong | Kahulogan |
|---|---|
| `Out of memory`, `oom-kill` | naubos ang RAM |
| `GPU HANG`, `i915` | Intel GPU hang |
| `amdgpu`, `ring ... timeout` | AMD GPU hang |
| `NVRM: Xid` | NVIDIA GPU error |
| `VK_ERROR_DEVICE_LOST`, `vulkan` | Vulkan device lost |

```bash
grep -iE "oom|out of memory|gpu hang|ring.*timeout|xid|device_lost|vulkan" ~/journal-weiss.log
```

## 5. Ang ipadala kang Claude

- [ ] Unsa nga test ang **mopilit** ug unsa ang **dili** (test 1–4).
- [ ] Ang katapusan nga ~100 lines sa `~/godot-weiss-*.log`:
  ```bash
  tail -100 ~/godot-weiss-vulkan.log
  ```
- [ ] Ang memory sa godot sa `~/top-weiss.log` sa dili pa mopilit: **nagsaka ba** kada segundo?
  ```bash
  tail -40 ~/top-weiss.log
  ```
- [ ] Ang `~/dmesg-weiss.log` o `~/journal-weiss.log` (ang mga linya nga nakit-an sa grep sa section 4).
- [ ] Unsa imong GPU (`lspci | grep -iE "vga|3d"`) ug Godot version (`"$GODOT" --version`).

**Unsaon pagbasa sa resulta:**

- Memory nga nagsaka-saka sa dili pa mopilit → loop sa code nga nagkaon og memory; pangitaon sa Weiss Schwarz code.
- GPU hang sa dmesg/journal, o OpenGL nga dili mopilit → renderer/textures (pananglitan dako kaayo nga sleeve).
- Mopilit ra sa editor → embedding o editor + game sa GPU, dili ang Weiss Schwarz code.
