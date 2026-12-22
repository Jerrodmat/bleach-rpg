#!/usr/bin/env zsh
set -euo pipefail

export PATH="/opt/homebrew/opt/dotnet@10/bin:$PATH"
export DOTNET_ROOT="/opt/homebrew/opt/dotnet@10/libexec"

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
GAME_DIR="$REPO_ROOT/game"

echo "Building Bleach Action-RPG (.NET 10 / Godot 4.8)..."
dotnet build "$REPO_ROOT/BleachRpg.sln" --nologo

if [[ -d "/Applications/Godot_mono.app" ]]; then
  echo "Launching Godot 4.8 (.NET) Editor..."
  open -a "/Applications/Godot_mono.app" --args --path "$GAME_DIR"
elif [[ -d "/Applications/Godot.app" ]]; then
  echo "Launching Godot.app..."
  open -a "/Applications/Godot.app" --args --path "$GAME_DIR"
else
  echo "Godot 4.8 (.NET) not found in /Applications."
  echo "Download macOS (.NET) build from: https://godotengine.org/download/macos/"
  echo "Drag Godot_mono.app into /Applications, then re-run: ./scripts/launch_godot.sh"
  exit 1
fi
