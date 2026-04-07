#!/usr/bin/env zsh
# CheatMenyoo – interactive CLI menu for Red Alert 2 (OpenRA RA2 mod)
# Detects whether the game is running and provides shortcut cheats.

MOD_DIR="$(cd "$(dirname "$0")" && pwd)"
GAME_SCRIPT="$MOD_DIR/launch-game.sh"
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"

BANNER="
  +-------------------------------------------------+
  |          C H E A T M E N Y O O                  |
  |          Red Alert 2  //  OpenRA RA2             |
  +-------------------------------------------------+"

is_running() {
    pgrep -f "OpenRA.dll.*Game.Mod=ra2" > /dev/null 2>&1
}

show_menu() {
    echo ""
    echo "$BANNER"
    echo ""
    if is_running; then
        echo "  Game status: RUNNING"
    else
        echo "  Game status: not running"
    fi
    echo ""
    echo "  ── Launch ──────────────────────────────────────────"
    echo "  la   Launch Red Alert 2 (with cheats enabled)"
    echo ""
    echo "  ── Cheats (game must be running) ───────────────────"
    echo "  mo   Give \$200,000"
    echo "  up   Toggle Unlimited Power"
    echo "  ic   Toggle Instant Charge (superweapons)"
    echo "  ib   Toggle Instant Build"
    echo "  te   Toggle Build Everything (all tech)"
    echo "  nu   Send Nuclear Bomb to map center"
    echo "  ws   Send Weather Storm to map center"
    echo "  cs   Clear Shroud (reveal map)"
    echo ""
    echo "  ── Other ───────────────────────────────────────────"
    echo "  panel  Reminder: open CheatMenyoo panel in-game"
    echo "  q      Quit"
    echo ""
    printf "  > "
}

send_dev_order() {
    # Sends a developer order by writing a one-shot Lua script to a temp file
    # and passing it via the game's --order flag. This only works if the game
    # supports external order injection — on standard OpenRA it does NOT.
    # Instead we print the in-game shortcut the user should click.
    local label="$1"
    echo ""
    echo "  [CheatMenyoo] '$label' — click this in the in-game CheatMenyoo panel."
    echo "  (Open it with the [Cheats] button in the top-right sidebar.)"
    echo ""
}

do_launch() {
    if is_running; then
        echo ""
        echo "  Game is already running."
        echo ""
        return
    fi
    echo ""
    echo "  Launching Red Alert 2..."
    echo "  Once in-game start a match, then click [Cheats] in the top-right sidebar."
    echo ""
    # Launch in background so this menu stays open
    (exec "$GAME_SCRIPT" &)
}

run_menu() {
    while true; do
        show_menu
        read -r CMD
        case "$CMD" in
            la)     do_launch ;;
            mo)     send_dev_order "Give \$200,000" ;;
            up)     send_dev_order "Unlimited Power" ;;
            ic)     send_dev_order "Instant Charge" ;;
            ib)     send_dev_order "Instant Build" ;;
            te)     send_dev_order "Build Everything" ;;
            nu)     send_dev_order "Send Nuclear Bomb" ;;
            ws)     send_dev_order "Send Weather Storm" ;;
            cs)     send_dev_order "Clear Shroud" ;;
            panel)
                echo ""
                echo "  To open CheatMenyoo in-game:"
                echo "    1. Start a match (vs AI or vs a player)"
                echo "    2. Click the [Cheats] button in the top-right sidebar"
                echo "       (next to the Debug Menu / Options buttons)"
                echo "    3. The CheatMenyoo panel opens — click any cheat instantly"
                echo ""
                echo "  Superweapons (Nuke / Weather Storm) fire at the map center"
                echo "  with no prerequisites — no silo, no power, no charge needed."
                echo ""
                ;;
            q|Q|quit|exit) echo "  Bye."; exit 0 ;;
            "") ;;
            *) echo "  Unknown command: $CMD  (type 'q' to quit)" ;;
        esac
    done
}

run_menu
