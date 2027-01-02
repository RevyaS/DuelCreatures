#!/usr/bin/env bash
# Builds the project, runs the component tests in Godot, and writes the failed tests and the totals to
# component-tests-report.txt in the project folder.
#
# Only what a change affects: bash Tests/run-component-tests.sh --changed          (what isn't committed)
#                             bash Tests/run-component-tests.sh --changed main     (everything since main)
# Some sections:              bash Tests/run-component-tests.sh Hololive Board
# One class, or one test:     bash Tests/run-component-tests.sh CardLineTests
# Every test:                 bash Tests/run-component-tests.sh
# With --show first, it only says what it would run and how many tests that is.
#
# A section is a folder of Tests/Components (its namespace is ComponentTests.<folder>), or a test category: Shared (what
# every game does with the shared code) and SharedInput (prompts and gestures in a real game).
# "Component tests" in docs/New-Game-Board-Guide.md says which to run for which change; sections_of below is the same.
#
# Godot's path is GODOT_BIN in Tests/local.runsettings if there is one (this machine's own), else in Tests/.runsettings.
# A Godot window may open while the tests run: keep the mouse off it.

set -uo pipefail
export LC_ALL=C.UTF-8 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_CLI_UI_LANGUAGE=en

cd "$(dirname "${BASH_SOURCE[0]}")/.." || exit 1
project="Duel Creatures.csproj"
report="component-tests-report.txt"
tests="Tests/Components"
categories=(Shared SharedInput)
settings="Tests/.runsettings"
[ -f Tests/local.runsettings ] && settings="Tests/local.runsettings"

# The sections a changed file affects: one line each, "all" for every test, nothing when no test covers it, "?" when
# nobody said.
sections_of() {
    case "$1" in
        *.uid|*.import|*.md|*.txt|docs/*|.claude/*|.vscode/*|.git*|Tests/*.sh|Tests/*runsettings) ;;

        # The tests themselves
        "$tests"/GameTestBase.cs|"$tests"/CardBubbleTestBase.cs) echo Shared ;;
        "$tests"/CardSlotTestBase.cs) printf '%s\n' Board Shared ;;
        "$tests"/*/*) local section="${1#"$tests"/}"; echo "${section%%/*}" ;;
        "$tests"/*) [ ! -e "$1" ] || echo all ;;

        # Shared code: its own tests, and the games' that go through it
        Games/Shared/Input/*) echo SharedInput ;;
        Games/Shared/HUD/Prompts/*) printf '%s\n' Hud Cards Shared SharedInput ;;
        Games/Shared/HUD/CardList*) printf '%s\n' Hud Cards Shared ;;
        Games/Shared/HUD/*|Games/Shared/Components/*) printf '%s\n' Hud Shared ;;
        Games/Shared/Board/InputProvider*) printf '%s\n' Board Shared SharedInput ;;
        Games/Shared/Board/*|Games/Shared/Zones/*) printf '%s\n' Board Shared ;;
        Games/Shared/Cards/*|Games/Shared/Sleeves/*|Data/Resources/*) printf '%s\n' Cards Shared ;;
        Games/Shared/Presentation/*|Games/Shared/Audio/*|Games/Shared/Vfx/*) printf '%s\n' Presentation Shared ;;
        Games/Shared/*) echo Shared ;;

        # A game
        Games/LuckAndLogic/*|Games/NivelArena/*) echo Decks ;;
        Games/*/Setup/*) printf '%s\n' "$(cut -d/ -f2 <<<"$1")" Decks ;;
        Games/*/*Presentation.cs) printf '%s\n' "$(cut -d/ -f2 <<<"$1")" Presentation ;;
        # These sections also go through every game's cards and zone scenes
        Games/*/Cards/*) printf '%s\n' "$(cut -d/ -f2 <<<"$1")" Cards ;;
        Games/*/Board/Zones/*) printf '%s\n' "$(cut -d/ -f2 <<<"$1")" Board ;;
        Games/*/*) cut -d/ -f2 <<<"$1" ;;
        Games/*) printf '%s\n' Shared SharedInput ;;
        DebugBoardRunner/Vanguard*|Assets/Vanguard/*|Assets/Cards/Vanguard/*) echo Vanguard ;;
        DebugBoardRunner/YuGiOh*|Assets/YuGiOh/*|Assets/Cards/YuGiOh/*) echo YuGiOh ;;
        DebugBoardRunner/Hololive*|Assets/Hololive/*|Assets/Cards/Hololive/*) echo Hololive ;;
        DebugBoardRunner/WeissSchwarz*|Assets/WeissSchwarz/*|Assets/Cards/WeissSchwarz/*) echo WeissSchwarz ;;
        DebugBoardRunner/OnePiece*|Assets/OnePiece/*|Assets/Cards/OnePiece/*) echo OnePiece ;;

        # Screens and profiles
        DebugBoardRunner/Gacha*|Gacha/*|Data/GachaSets/*|Screens/Gacha/*|Autoloads/Data/PlayerGacha.cs|Data/MessagePackObjects/Gacha*) echo Gacha ;;
        DebugBoardRunner/DeckBuilder*|Screens/DeckBuilder/*|Cards/*) echo Decks ;;
        DebugBoardRunner/Animation*|DebugBoardRunner/Sandbox*|DebugBoardRunner/StageZone.cs) printf '%s\n' Presentation Shared ;;
        DebugBoardRunner/BotSessionScreen.cs) echo Shared ;;
        DebugBoardRunner/*) ;;
        Screens/*|DataGenerators/*|Constants/Rewards.cs) echo Profiles ;;
        Autoloads/Data/PlayerDecks.cs|Autoloads/Data/CardPools.cs|Data/MessagePackObjects/*|Data/GameData/*|Data/InitialData/*) printf '%s\n' Decks Gacha Profiles ;;
        Autoloads/Data/*) echo Profiles ;;
        Autoloads/*|Constants/*|addons/*|*.csproj|project.godot) echo all ;;
        Scripts/VanguardAI/*) echo Vanguard ;;
        Resources/Themes/*) printf '%s\n' Hud Shared ;;
        Assets/SkillTags/*) echo Hud ;;
        Assets/Sfx/*) printf '%s\n' Presentation Vanguard YuGiOh ;;
        Assets/*|*.sh|*.sln|.editorconfig|export_presets.cfg|icon.svg) ;;
        *) echo '?' ;;
    esac
}

# Every test as "ComponentTests.<section>.<class>.<test> <categories>", read from the code: --list-tests ignores a filter.
tests_in_code() {
    find "$tests" -mindepth 2 -name '*.cs' -exec cat {} + | tr -d '\r' | awk '
        /^namespace / { section = $2; sub(/;$/, "", section); onclass = " " }
        /^\[TestCategory\("/ { split($0, part, "\""); onclass = onclass part[2] " " }
        /^(public|internal).* class / { name = $0; sub(/.* class /, "", name); sub(/[^A-Za-z0-9_].*/, "", name) }
        /^ +\[TestCase[\](]/ { cases++ }
        /^ +\[TestCategory\("/ { split($0, part, "\""); onmethod = onmethod part[2] " " }
        cases && /^ +public .*\(/ {
            method = $0; sub(/\(.*/, "", method); sub(/.* /, "", method)
            for(; cases > 0; cases--) print section "." name "." method " " onclass onmethod
            onmethod = ""
        }'
}

show=""
if [ "${1:-}" = --show ]; then show=yes; shift; fi
if [ "${1:-}" = --changed ]; then
    if ! changed=$(git diff --name-only --no-renames "${2:-HEAD}" -- && git ls-files --others --exclude-standard); then exit 2; fi
    chosen=()
    while IFS= read -r file; do
        [ -n "$file" ] || continue
        for section in $(sections_of "$file"); do
            if [ "$section" = '?' ]; then echo "No section is given for $file: choose its tests yourself, or add it to sections_of." >&2
            else chosen+=("$section"); fi
        done
    done <<<"$changed"
    if [ ${#chosen[@]} -eq 0 ]; then echo "No component test covers what changed."; exit 0; fi
    mapfile -t chosen < <(printf '%s\n' "${chosen[@]}" | sort -u)
    case " ${chosen[*]} " in *" all "*) chosen=() ;; esac
else
    chosen=("$@")
fi

filter="" pattern=""
for each in "${chosen[@]}"; do
    case " ${categories[*]} " in
        *" $each "*) part="TestCategory=$each"; match=" $each " ;;
        *)
            if [[ ! "$each" =~ ^[A-Za-z0-9_.]+$ ]]; then
                echo "Unknown option $each: give sections or test classes, --changed, or nothing to run every test." >&2
                exit 2
            elif [ -d "$tests/$each" ]; then part="FullyQualifiedName~ComponentTests.$each."; match="ComponentTests.$each."
            else part="FullyQualifiedName~$each"; match="$each"; fi ;;
    esac
    filter+="${filter:+|}$part"
    pattern+="${pattern:+$'\n'}$match"
done
# How many tests must run: when Godot doesn't answer, gdUnit4 leaves out the tests that need it and still says "Passed"
expected=$(tests_in_code | { if [ -n "$pattern" ]; then grep -cF -- "$pattern"; else grep -c .; fi; })
if [ "$expected" -eq 0 ]; then
    echo "No test matches ${chosen[*]}. Sections: $(ls -d "$tests"/*/ | xargs -n1 basename | tr '\n' ' ')${categories[*]}" >&2
    exit 2
fi
if [ -n "$show" ]; then echo "${chosen[*]:-Every section}: $expected tests"; exit 0; fi

output=$(mktemp)
trap 'rm -f "$output"' EXIT

# Uses a .NET with an SDK that builds the project (10 or newer) and the runtime the tests run on (9). A machine can have
# several, and the first one in PATH (e.g. in the terminal of VS Code) may lack one of them.
choose_dotnet() {
    local dotnet
    for dotnet in "$(command -v dotnet)" "$HOME/.dotnet/dotnet" /usr/lib/dotnet/dotnet /usr/share/dotnet/dotnet; do
        [ -x "$dotnet" ] || continue
        "$dotnet" --list-runtimes 2>/dev/null | grep -q '^Microsoft\.NETCore\.App 9\.' || continue
        "$dotnet" --list-sdks 2>/dev/null | grep -qE '^[1-9][0-9]\.' || continue
        dotnet=$(readlink -f "$dotnet")
        # Also for what dotnet and Godot start themselves
        export DOTNET_ROOT="${dotnet%/*}" PATH="${dotnet%/*}:$PATH"
        unset DOTNET_ROOT_X64 DOTNET_HOST_PATH
        return 0
    done
    return 1
}

# Whether this project's tests already run, from another terminal: two runs talk through the same pipe, and both go wrong.
already_running() {
    if command -v tasklist >/dev/null 2>&1; then
        powershell.exe -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"name='testhost.exe'\" | ForEach-Object CommandLine" 2>/dev/null
    else
        pgrep -af testhost
    fi | grep -q 'Duel Creatures'
}

# Each failed test with its message and where in the tests it failed, then the totals. Leaves out what Godot and gdUnit4 print.
results() {
    awk '
        /^\[GdUnit4\]/ || /^Warning:/ || /orphan nodes/ { next }
        /^ +Failed [^ ]/ { failed = 1; print ""; print; next }
        /^ +(Passed|Skipped) [^ ]/ { failed = 0; next }
        /^(Total tests|Test Run|Results File|Passed!|Failed!)/ { failed = 0 }
        /^(Total tests:|Passed!|Failed!)/ { print ""; print; totals = 1; next }
        totals && /^ +(Passed|Failed|Skipped): / { print; next }
        failed && /^ +at / { if (/Tests[\\\/]Components[\\\/]/ && !/ComponentTestBase/) print; next }
        failed && NF { print }
    ' "$output"
}

run_tests() {
    local result=0
    echo "Component tests (${chosen[*]:-all}, $expected tests), $(git log -1 --format='%h %s')"

    if ! choose_dotnet; then
        printf '\nNO TEST WAS RUN: no .NET here has both an SDK 10 or newer and the .NET 9 runtime.\n'
        return 1
    fi

    if already_running; then
        printf '\nNO TEST WAS RUN: the component tests already run from somewhere else. Try again once they end.\n'
        return 1
    fi

    if ! dotnet build "$project" -c Debug -nologo -v quiet -consoleLoggerParameters:ErrorsOnly >"$output" 2>&1 </dev/null; then
        printf '\nTHE BUILD FAILED: no test was run.\n\n'
        grep -E 'error' "$output" | sort -u || cat "$output"
        return 1
    fi

    local command=(dotnet test "$project" --no-build --settings "$settings" --logger "console;verbosity=normal")
    [ -z "$filter" ] || command+=(--filter "$filter")
    timeout 900 "${command[@]}" >"$output" 2>&1 </dev/null || result=$?

    results
    echo
    local ran
    ran=$(sed -n 's/^Total tests: *\([0-9]*\).*/\1/p' "$output" | tail -n 1)
    if [ "$result" -eq 124 ]; then
        echo "STOPPED: the tests took longer than 15 minutes."
    elif ! grep -qE '^ +(Passed|Failed) [^ ]' "$output"; then
        # The run itself broke (e.g. a wrong GODOT_BIN): its last lines say why
        echo "NO TEST WAS RUN:"
        tail -n 30 "$output"
        result=1
    elif [ "$result" -ne 0 ] && ! grep -qE '^ +Failed [^ ]' "$output"; then
        echo "THE RUN STOPPED before every test ran:"
        tail -n 30 "$output"
    elif [ "$result" -ne 0 ]; then
        echo "SOME TESTS FAILED."
    elif [ "${ran:-0}" -ne "$expected" ]; then
        echo "ONLY ${ran:-0} OF $expected TESTS RAN, though they say they passed: Godot didn't answer, or another run took its place."
        result=1
    else
        echo "ALL PASSED."
    fi
    return "$result"
}

# Without colours, and without where the project and the home folder are
run_tests | sed -E -e 's/\x1b\[[0-9;]*[A-Za-z]//g' -e "s|$PWD|<project>|g" -e "s|${HOME:-/nonexistent}|~|g" | tee "$report"
result=${PIPESTATUS[0]}
printf '\nWritten to %s\n' "$PWD/$report"
exit "$result"
