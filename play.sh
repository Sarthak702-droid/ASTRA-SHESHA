#!/usr/bin/env bash
set -e
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.local/bin:$PATH"
PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
exec godot4 --path "$PROJECT_DIR"
