#!/usr/bin/env bash
# Builds the project, runs the component tests in Godot, and writes what happened to component-tests-report.txt in the
# project folder. Also reports the VS Code setup and the C# Dev Kit's logs, for when its Testing view shows no tests.
# Installs nothing and changes no settings.
#
# Run:            bash Tests/run-component-tests.sh
# Only one class: bash Tests/run-component-tests.sh CardLineTests
# Only VS Code:   bash Tests/run-component-tests.sh --vscode
#                 No tests: just the settings and logs of VS Code, in vscode-tests-report.txt. First run the tests in
#                 its Testing view, and leave it open.
#
# Godot's path is GODOT_BIN in Tests/.runsettings. A Godot window opens while the tests run: keep the mouse off it.

set -uo pipefail
export LC_ALL=C.UTF-8 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_CLI_UI_LANGUAGE=en

cd "$(dirname "${BASH_SOURCE[0]}")/.." || exit 1
project="Duel Creatures.csproj"
report="component-tests-report.txt"
filter="${1:-}"
log_lines=150
vscode_only=false
if [ "$filter" = --vscode ]; then
    vscode_only=true
    report="vscode-tests-report.txt"
    log_lines=600
fi

section() { printf '\n===== %s =====\n' "$1"; }

# Prints a command, then its output, and its exit code when it fails. Returns that code.
run() {
    local code=0
    printf '\n$ %s\n' "$*"
    "$@" 2>&1 </dev/null || code=$?
    [ "$code" -eq 0 ] || printf '(exit code %s)\n' "$code"
    return "$code"
}

# A path as a pattern for sed -E.
pattern() { printf '%s' "$1" | sed -E 's/[][(){}.*+?^$|\\]/\\&/g'; }

# Leaves out colours, the package vulnerability warnings and what Godot and dotnet print while gdUnit4 prepares the run;
# hides where the project and the home folder are, and email addresses.
clean() {
    local project_folder home_folder
    project_folder=$(pattern "$PWD")
    home_folder=$(pattern "${HOME:-/nonexistent}")
    sed -u -E -e 's/\x1b\[[0-9;]*[A-Za-z]//g' -e 's/%28/(/g; s/%29/)/g; s/%20/ /g' -e '/warning NU190[0-9]/d' \
        -e '/dotnet\/out: /{/ error /!d}' \
        -e '/Godot \/out: .*(YUYV|MJPG|Motion-JPEG|Greyscale|16-bit Depth|is not exposed|Loading resource|in mapping:|,platform:)/d' \
        -e "s|$project_folder|<project>|g" -e "s|$home_folder|~|g" \
        -e 's/[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+\.[A-Za-z][A-Za-z0-9.-]*/<email>/g'
}

# The tests' Godot, from their settings.
find_godot() {
    GODOT_BIN=$(sed -nE 's|.*<GODOT_BIN>(.*)</GODOT_BIN>.*|\1|p' Tests/.runsettings | head -n 1)
}

# The lines about .NET in the user's and the project's settings, not the rest of them.
vscode_settings() {
    local file
    for file in "$HOME/.config/Code/User/settings.json" .vscode/settings.json; do
        printf '\n.NET settings in %s:\n' "$file"
        grep -nE '"(dotnet|csharp|omnisharp|godot|testing)[^"]*" *:' "$file" 2>/dev/null || echo "(none)"
    done
}

vscode_logs() {
    local newest file found=false
    # Only sessions with a window: the code command makes log folders too
    newest=$(ls -d "$HOME"/.config/Code/logs/*/window*/ 2>/dev/null | tail -n 1)
    if [ -z "$newest" ]; then
        printf '\nNo VS Code logs found.\n'
        return
    fi
    printf '\nExtensions with logs in the last session (%s):\n' "$(basename "$(dirname "$newest")")"
    ls "$newest/exthost" 2>/dev/null
    while IFS= read -r file; do
        found=true
        printf '\n--- %s (last %s lines)\n' "${file#"$newest"}" "$log_lines"
        tail -n "$log_lines" "$file"
    done < <(find "$newest" -type f -size +0 \( -ipath '*csdevkit*.log' -o -iname '*C# Dev Kit*.log' -o -iname '*Test Explorer*.log' \) | sort)
    $found || printf '\nNo C# Dev Kit logs in the last VS Code session: the extension may not have started.\n'
}

collect() {
    local result=0 godot_works=false

    section "Setup"
    run date
    run git log -1 --format='%h %s'
    run git status --short
    run dotnet --list-sdks
    find_godot
    echo "GODOT_BIN=${GODOT_BIN:-(not set)}"
    if [ -n "${GODOT_BIN:-}" ]; then run timeout 60 "$GODOT_BIN" --headless --version && godot_works=true; fi

    section "VS Code"
    if command -v code >/dev/null; then
        run code --version
        printf '\nInstalled .NET and Godot extensions:\n'
        code --list-extensions --show-versions 2>/dev/null | grep -iE 'dotnet|csharp|godot'
    else
        printf '\nThe code command was not found.\n'
    fi
    vscode_settings

    if $vscode_only; then
        section "C# Dev Kit logs"
        vscode_logs
        return
    fi

    section "Build"
    if ! run dotnet build "$project" -c Debug -nologo -v quiet -consoleLoggerParameters:ErrorsOnly; then
        section "Result"
        echo "THE BUILD FAILED: no test was run."
        result=1
    else
        section "Tests found"
        run dotnet test "$project" --no-build --list-tests

        section "Test run"
        local command=(dotnet test "$project" --no-build --settings Tests/.runsettings --logger "console;verbosity=normal")
        [ -z "$filter" ] || command+=(--filter "FullyQualifiedName~$filter")
        run timeout 900 "${command[@]}" || result=$?

        section "Result"
        if ! $godot_works; then
            echo "GODOT DID NOT START: set GODOT_BIN in Tests/.runsettings to the Godot .NET executable. No test is known to have passed."
            result=1
        elif [ "$result" -eq 124 ]; then
            echo "STOPPED: the tests took longer than 15 minutes."
        elif [ "$result" -ne 0 ]; then
            echo "SOME TESTS FAILED, or the run broke: see \"Test run\" above."
        else
            echo "ALL TESTS THAT RAN PASSED."
        fi
    fi

    section "C# Dev Kit logs"
    vscode_logs
    return "$result"
}

collect 2>&1 | clean | tee "$report"
result=${PIPESTATUS[0]}
printf '\nWritten to %s\n' "$PWD/$report"
exit "$result"
