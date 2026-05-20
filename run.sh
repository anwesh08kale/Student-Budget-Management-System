#!/bin/bash
# Use .NET 10 SDK (installed via ~/.dotnet) for this net10.0 project
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
cd "$(dirname "$0")"
dotnet run --launch-profile http "$@"
