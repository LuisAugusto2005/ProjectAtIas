#!/usr/bin/env bash
# Run the project's tests through the Unity CLI and print one honest line of result.
#
# Why this exists: the status payload is not one shape. `unity command test_status` answers with
# "Summary" capitalised, while Temp/pipeline_test_status.json is pretty-printed with lowercase keys
# and a space after the colon ("status": "completed"). Three waits in one session spun forever
# because a grep guessed one shape and got the other. So this normalises the JSON before looking at
# it, and never greps a raw payload.
#
#   Tools/unity-tests.sh editmode
#   Tools/unity-tests.sh playmode
#   Tools/unity-tests.sh both
#
# Needs the Editor open: with it closed, use the batch-mode command in CLAUDE.md instead.
set -u

readonly STATUS_FILE="Temp/pipeline_test_status.json"
readonly POLL_SECONDS=10
readonly MAX_POLLS=90   # 15 minutes

# Collapses whitespace so one grep works on any of the payload shapes.
flat() { tr -d ' \t\r\n' < "$1" 2>/dev/null; }

count_status() {
    local payload="$1" status="$2"
    grep -o "\"Status\":\"${status}\"" <<< "$payload" | wc -l | tr -d ' '
}

print_failures() {
    local payload="$1"
    grep -oE '"FullName":"[^"]*","Status":"Failed","Duration":[0-9.e-]*,"Message":"[^"]{0,400}' \
        <<< "$payload" | sed 's/^/  /'
}

run_editmode() {
    local out
    out="$(mktemp)"
    unity command run_tests --mode EditMode --timeout 900 > "$out" 2>&1
    local payload
    payload="$(flat "$out")"
    local passed failed
    passed="$(count_status "$payload" Passed)"
    failed="$(count_status "$payload" Failed)"
    echo "EditMode: ${passed} passaram, ${failed} falharam"
    [ "$failed" -gt 0 ] && print_failures "$payload"
    rm -f "$out"
    [ "$failed" -eq 0 ]
}

# A second run started on top of a live one kills the first: the test framework reports
# "Playmode tests were aborted because the player was stopped" and leaves test_status stuck on
# "running", so a waiter sits there for a payload that will never be written. Refuse instead.
assert_idle() {
    local reported
    reported="$(unity command test_status 2>&1 | tr -d ' \t\r\n')"
    if grep -qE '"status":"running"' <<< "$reported"; then
        echo "Já há uma rodada em andamento (ou uma abortada presa em 'running')." >&2
        echo "Espere ela terminar, ou reinicie o Editor se estiver presa." >&2
        return 1
    fi
    return 0
}

run_playmode() {
    assert_idle || return 1
    rm -f "$STATUS_FILE"
    unity command run_tests --mode PlayMode --async_tests true > /dev/null 2>&1

    local i
    for ((i = 0; i < MAX_POLLS; i++)); do
        if [ -f "$STATUS_FILE" ] && \
           flat "$STATUS_FILE" | grep -qE '"status":"(completed|failed|error)"'; then
            break
        fi
        sleep "$POLL_SECONDS"
    done

    if [ ! -f "$STATUS_FILE" ]; then
        echo "PlayMode: o arquivo de status nunca apareceu. O Editor está aberto?"
        return 1
    fi

    local payload
    payload="$(flat "$STATUS_FILE")"
    if ! grep -qE '"status":"(completed|failed|error)"' <<< "$payload"; then
        echo "PlayMode: ainda rodando depois de $((MAX_POLLS * POLL_SECONDS))s. Desisti de esperar."
        return 1
    fi

    local summary passed failed
    summary="$(grep -oE '"summary":\{[^}]*\}' <<< "$payload")"
    passed="$(grep -oE '"passed":[0-9]+' <<< "$summary" | head -1 | cut -d: -f2)"
    failed="$(grep -oE '"failed":[0-9]+' <<< "$summary" | head -1 | cut -d: -f2)"
    echo "PlayMode: ${passed:-?} passaram, ${failed:-?} falharam"
    [ "${failed:-1}" -gt 0 ] && print_failures "$payload"
    [ "${failed:-1}" -eq 0 ]
}

case "${1:-both}" in
    editmode) run_editmode ;;
    playmode) run_playmode ;;
    both)     run_editmode; a=$?; run_playmode; b=$?; exit $(( a | b )) ;;
    *)        echo "uso: $0 [editmode|playmode|both]" >&2; exit 2 ;;
esac
