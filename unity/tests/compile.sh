#!/bin/bash
# 不需要 Unity：從 NuGet 下載 Unity 2022.3 的參考組件（放在 /tmp/unity-ref，不進版控），確認所有 C# 能編譯
set -e; cd "$(dirname "$0")"; C=/tmp/unity-ref; mkdir -p "$C/out"
get(){ [ -d "$C/$1" ] || { curl -sfL -o "$C/$1.zip" "https://api.nuget.org/v3-flatcontainer/$1/$2/$1.$2.nupkg"; unzip -q -o "$C/$1.zip" -d "$C/$1"; }; }
get rocketmodfix.unityengine.redist 2022.3.62.3; get unity3d.sdk 2021.1.14.1
DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 dotnet build UnityCompile.csproj -o "$C/out/bin" -v q -p:BaseIntermediateOutputPath="$C/out/obj/" -p:RefDir="$C/rocketmodfix.unityengine.redist/lib/netstandard2.1" -p:EditorDir="$C/unity3d.sdk/lib" > "$C/out/log" 2>&1 && ok=1 || ok=0
grep -E "error|warning CS" "$C/out/log" | sed 's/\[.*//' | sort -u | head -30 || true
[ $ok = 1 ] && echo "✓ Unity 端 C# 編譯通過" || { echo "✗ 編譯失敗"; exit 1; }
