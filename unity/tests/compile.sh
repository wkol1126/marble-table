#!/bin/bash
# 不需要 Unity：從 NuGet 下載 Unity 2022.3 的參考組件（放在 /tmp/unity-ref，不進版控），確認所有 C# 能編譯
set -e; cd "$(dirname "$0")"; C=/tmp/unity-ref; mkdir -p "$C/out"
get(){ [ -d "$C/$1" ] || { curl -sfL -o "$C/$1.zip" "https://api.nuget.org/v3-flatcontainer/$1/$2/$1.$2.nupkg"; unzip -q -o "$C/$1.zip" -d "$C/$1"; }; }
get rocketmodfix.unityengine.redist 2022.3.62.3; get unity3d.sdk 2021.1.14.1
check(){ # 名稱 定義；一般版和測試版（MARBLE_TEST）各編一次
  if DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 dotnet build UnityCompile.csproj -o "$C/out/$2/bin" -v q -p:BaseIntermediateOutputPath="$C/out/$2/obj/" -p:DefineConstants="$2" -p:RefDir="$C/rocketmodfix.unityengine.redist/lib/netstandard2.1" -p:EditorDir="$C/unity3d.sdk/lib" > "$C/out/$2.log" 2>&1; then echo "✓ Unity 端 C# 編譯通過（$1）"; else grep -E "error|warning CS" "$C/out/$2.log" | sed 's/\[.*//' | sort -u | head -30; echo "✗ 編譯失敗（$1）"; return 1; fi; }
check 一般 MARBLE_NORMAL & a=$!; check 測試版 MARBLE_TEST & b=$!; check 編輯器 UNITY_EDITOR & c=$!; r=0; wait $a || r=1; wait $b || r=1; wait $c || r=1; exit $r
