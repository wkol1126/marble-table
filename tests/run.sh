#!/bin/bash
# 執行測試，只印出失敗的項目。用法：tests/run.sh 全部；tests/run.sh board lang 只跑指定的
# 需要 Node 的 playwright 和 Chromium。截圖留在最後一行印出的暫存資料夾
export ROOT=$(cd "$(dirname "$0")/.." && pwd); W=$(mktemp -d); cp "$ROOT"/tests/*.js "$W"; python3 "$ROOT/tests/hook.py" "$ROOT" "$W" || exit 1
cd "$W"; T=("$@"); [ $# = 0 ] && T=(ceremony podium board avatar unlock tutorial lang start pwa result fail retry music); bad=0
one(){ timeout 75 node "$1.js" >"$1.out" 2>&1; echo $? >"$1.code"; }
for((i=0;i<${#T[@]};i+=3));do for t in "${T[@]:i:3}";do one "$t" & done; wait; done
for t in "${T[@]}";do f=$(grep -vE '^[0-9x靜]+ ✓|^減少動態 出現 false' "$t.out" | grep -E '✗|ERR|FAIL|Error:|缺翻譯|殘留|\bfalse\b' | cut -c1-240); c=$(cat "$t.code"); n=$(grep -cE '✓|true' "$t.out")
 if [ -n "$f" ] || [ "$c" != 0 ] || [ "$n" = 0 ];then bad=1; echo "✗ $t（結束碼 $c）"; echo "$f" | head -12; else echo "✓ $t $n"; fi; done
echo "$W"; exit $bad
