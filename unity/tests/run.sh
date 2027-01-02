#!/bin/bash
# 遊戲核心和網頁版比對。需要 Node 與 .NET 8 SDK，不需要 Unity。用法：unity/tests/run.sh [回數，預設 150]
set -e; cd "$(dirname "$0")"; N=${1:-150}; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
python3 ../build_lang.py
node reference.js "$N" > "$T/ref.txt" &
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 dotnet build CoreTests.csproj -c Release -o "$T/bin" -v q -p:BaseIntermediateOutputPath="$T/obj/" | grep -E "error|warn" | sort -u | head -20 || true
wait; dotnet "$T/bin/CoreTests.dll" "$T/ref.txt" "$N" ../Assets/Resources/lang.txt "$2"
