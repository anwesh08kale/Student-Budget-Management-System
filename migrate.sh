#!/bin/bash
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
cd "$(dirname "$0")"
dotnet ef database update "$@"
