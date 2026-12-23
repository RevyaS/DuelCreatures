#!/usr/bin/env bash
# Builds the project, runs the component tests in Godot, and writes the failed tests and the totals to
# component-tests-report.txt in the project folder.
#
# Run:            bash Tests/run-component-tests.sh
# Only one class: bash Tests/run-component-tests.sh CardLineTests
#
# Godot's path is GODOT_BIN in Tests/.runsettings. A Godot window opens while the tests run: keep the mouse off it.

set -uo pipefail
export LC_ALL=C.UTF-8 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_CLI_UI_LANGUAGE=en

cd "$(dirname "${BASH_SOURCE[0]}")/.." || exit 1
project="Duel Creatures.csproj"
report="component-tests-report.txt"
filter="${1:-}"
output=$(mktemp)
trap 'rm -f "$output"' EXIT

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
    echo "Component tests${filter:+ ($filter)}, $(git log -1 --format='%h %s')"

    if ! dotnet build "$project" -c Debug -nologo -v quiet -consoleLoggerParameters:ErrorsOnly >"$output" 2>&1 </dev/null; then
        printf '\nTHE BUILD FAILED: no test was run.\n\n'
        grep -E 'error' "$output" | sort -u || cat "$output"
        return 1
    fi

    local command=(dotnet test "$project" --no-build --settings Tests/.runsettings --logger "console;verbosity=normal")
    [ -z "$filter" ] || command+=(--filter "FullyQualifiedName~$filter")
    timeout 900 "${command[@]}" >"$output" 2>&1 </dev/null || result=$?

    results
    echo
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
