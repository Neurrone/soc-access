#!/bin/sh
# macOS twin of wait-game.ps1: block until the game reaches a state, so a test script can say what
# it is waiting for.
#
#   ./wait-game.sh <menu|loading|ingame|combat|dialog|lobby> [timeout seconds]
#
# The state comes from DevProbe.State(), which reads the mod's own screen stack. A dead game is
# reported as such rather than waited out, after a 20 s grace in which the process may not exist
# yet. Exit 0 the state was reached, 1 timed out (the current state is printed), 2 the game is gone.
set -u

state="${1:-}"
timeout="${2:-120}"
case "$state" in
    menu|loading|ingame|combat|dialog|lobby) ;;
    *) echo "usage: $0 <menu|loading|ingame|combat|dialog|lobby> [timeout seconds]" >&2; exit 1 ;;
esac

dev_url='http://127.0.0.1:8772'
started=$(date +%s)
current=''
while :; do
    elapsed=$(( $(date +%s) - started ))
    if [ "$elapsed" -gt 20 ] && ! pgrep -x SongsOfConquest >/dev/null 2>&1; then
        echo "game process is gone"
        exit 2
    fi

    # ?speech=0 so eval answers on the frame it runs instead of waiting out a settle window.
    raw="$(curl -s --connect-timeout 2 -X POST --data-raw 'SongsOfConquestAccess.Dev.DevProbe.State()' "$dev_url/eval?speech=0" 2>/dev/null || true)"
    current="$(printf '%s' "$raw" | python3 -c '
import json, sys
try:
    answer = json.load(sys.stdin)
    result = answer.get("result")
    print(json.loads(result).get("state", "") if result else "")
except Exception:
    print("")
' 2>/dev/null || true)"
    if [ "$current" = "$state" ]; then
        echo "$state ready after ${elapsed}s"
        exit 0
    fi

    if [ "$elapsed" -ge "$timeout" ]; then
        reported="${current:-unreachable (the dev server is not answering)}"
        echo "timed out after ${elapsed}s waiting for '$state'; the game is '$reported'"
        exit 1
    fi

    sleep 0.3
done
