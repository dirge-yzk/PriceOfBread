#!/usr/bin/env bash
# 2026-11-28：measure.sh の snap の錠の自己試験。小さい偽の木と偽の dotnet（ビルドに数秒かかる）で、本物のシミュは回さない（全体で 1 分ほど）。
#   bash snaplock_selftest.sh [measure.sh のパス]   全部通れば 0
#   HOOKPATCH=1＝M（4f60b815f の版）に確かめ用の止め所 gate・afterready を差し込んだ写しで回す（直す前の版で赤になることを見せる用）
#   ④違う木の 2 本を同じ SNAP_DIR で同時に起こす→2 本目が拒む（黙って消さない・1 本目のビルドは 1 回）
#   ⑤同じ木の 2 本→2 本目が待って使い回す（ビルドは 1 回）　⑥死んだ PID の古い錠→片づけて進む（片づけた旨の行が出る）
M="${1:-$(cd "$(dirname "$0")/../../.." && pwd)/measure.sh}"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
if [ "${HOOKPATCH:-0}" = "1" ]; then   # 4f60b815f（止め所 afterready・gate を持たない版）に、その 2 つの止め所だけを差し込んだ写し
  python -I -X utf8 - "$M" "$T/m_patched.sh" <<'EOP'
import sys
s=open(sys.argv[1],encoding='utf-8',newline='').read()
s=s.replace('SNAP_GATE_HELD=1; return 0; fi','SNAP_GATE_HELD=1; snap_hook gate; return 0; fi',1)
k='      if ! kill -0 "$(cat "$lock/owner" 2>/dev/null)" 2>/dev/null; then'
assert k in s
s=s.replace(k,'      snap_hook afterready\n'+k,1)
assert s.count('snap_hook gate')==1 and s.count('snap_hook afterready')==1
open(sys.argv[2],'w',encoding='utf-8',newline='').write(s)
EOP
  M="$T/m_patched.sh"
fi
export SNAP_LOCK_POLL_S=1 FAKE_LOG="$T/fake.log"
cat > "$T/fakedotnet" <<'EOS'
#!/usr/bin/env bash
case "$1" in
  build) echo "build" >> "$FAKE_LOG"; powershell.exe -NoProfile -Command "Start-Sleep -Seconds 5" > /dev/null 2>&1
         d="$(dirname "$2")/bin/Release/net10.0"; mkdir -p "$d"; echo x > "$d/PriceOfBread.Runner.dll" ;;
  *.dll) echo "run" >> "$FAKE_LOG"; echo "判定: ok" ;;
esac
exit 0
EOS
chmod +x "$T/fakedotnet"
mk() { mkdir -p "$T/$1/PriceOfBread.Runner"; cp "$M" "$T/$1/measure.sh"; printf '<Project/>\n' > "$T/$1/PriceOfBread.Runner/PriceOfBread.Runner.csproj"; printf 'class %s{}\n' "$2" > "$T/$1/a.cs"; }
mk A A; mk B B
run() { # 木 ログ名 [止め所]
  POB_SNAP_HOOK="${3:-}" DOTNET="$T/fakedotnet" SNAP_DIR="$T/snap" bash "$T/$1/measure.sh" "$T/out_$2.txt" fakecmd > "$T/log_$2.txt" 2>&1; echo $? > "$T/rc_$2.txt"; }
export -f run; export T M
nb() { grep -c '^build' "$FAKE_LOG" 2>/dev/null || echo 0; }
rc=0
ok() { if [ "$2" = 1 ]; then echo "通る：$1"; else echo "赤：$1"; rc=1; fi; }
reset() { rm -rf "$T/snap" "$T/snap.lock" "$T"/rc_*.txt "$T"/log_*.txt; : > "$FAKE_LOG"; }

reset   # ④違う木
printf '%s\n' "A x1" "B x2" | xargs -P 2 -L 1 bash -c 'if [ "$0" = B ]; then powershell.exe -NoProfile -Command "Start-Sleep -Seconds 2" > /dev/null 2>&1; fi; run "$0" "$1"'
ok "④違う木の 2 本目が拒まれる（rc=$(cat "$T/rc_x2.txt")）" $([ "$(cat "$T/rc_x2.txt")" = 1 ] && grep -q '別の木で使用中＝拒む' "$T/log_x2.txt" && echo 1 || echo 0)
ok "④1 本目は完走し（rc=$(cat "$T/rc_x1.txt")）ビルドは 1 回（$(nb)）・錠は終わりに消える" $([ "$(cat "$T/rc_x1.txt")" = 0 ] && [ "$(nb)" = 1 ] && [ ! -d "$T/snap.lock" ] && echo 1 || echo 0)

reset   # ⑤同じ木
printf '%s\n' "A y1" "A y2" | xargs -P 2 -L 1 bash -c 'if [ "$1" = y2 ]; then powershell.exe -NoProfile -Command "Start-Sleep -Seconds 2" > /dev/null 2>&1; fi; run "$0" "$1"'
ok "⑤同じ木の 2 本目が待って使い回す（rc=$(cat "$T/rc_y1.txt")・$(cat "$T/rc_y2.txt")・ビルド $(nb) 回）" $([ "$(cat "$T/rc_y1.txt")$(cat "$T/rc_y2.txt")" = 00 ] && [ "$(nb)" = 1 ] && grep -q '使い回す' "$T/log_y2.txt" && echo 1 || echo 0)
ok "⑤2 本とも走った（run 2 回）" $([ "$(grep -c '^run' "$FAKE_LOG")" = 2 ] && echo 1 || echo 0)

reset   # ⑥古い錠
DEADPID=$(bash -c 'echo $$'); mkdir -p "$T/snap.lock/users"; echo ffffffffffffffff > "$T/snap.lock/hash"; echo "$DEADPID" > "$T/snap.lock/owner"; echo "$DEADPID" > "$T/snap.lock/users/$DEADPID"
mkdir -p "$T/snap"; echo old > "$T/snap/.built_hash"
run A z1
ok "⑥死んだ PID の古い錠を片づけて進む（rc=$(cat "$T/rc_z1.txt")・ビルド $(nb) 回）" $([ "$(cat "$T/rc_z1.txt")" = 0 ] && grep -q '古い錠を片づけた' "$T/log_z1.txt" && [ "$(nb)" = 1 ] && echo 1 || echo 0)

reset   # ⑥b 古い錠の片づけの窓：P1 は〈古い錠を見た〉所で 3 秒止まり、その間に P2 が片づけて錠を作る
DEADPID=$(bash -c 'echo $$'); mkdir -p "$T/snap.lock/users"; echo ffffffffffffffff > "$T/snap.lock/hash"; echo "$DEADPID" > "$T/snap.lock/owner"; echo "$DEADPID" > "$T/snap.lock/users/$DEADPID"
printf '%s
' "A c1 cleanup" "A c2 none" | xargs -P 2 -L 1 bash -c 'if [ "$1" = c2 ]; then powershell.exe -NoProfile -Command "Start-Sleep -Seconds 1" > /dev/null 2>&1; fi; run "$0" "$1" "$2"'
ok "⑥b 片づけの窓：2 本とも完走（rc=$(cat "$T/rc_c1.txt")・$(cat "$T/rc_c2.txt")）・ビルドは 1 回（$(nb)）" $([ "$(cat "$T/rc_c1.txt")$(cat "$T/rc_c2.txt")" = 00 ] && [ "$(nb)" = 1 ] && echo 1 || echo 0)

reset   # ⑦ 登録と解放の窓：W は〈同じ指紋の生きた錠を見た〉所で 5 秒止まり、その間に作り手 C が終わって解放する
printf '%s
' "A d1 none" "A d2 register" | xargs -P 2 -L 1 bash -c 'if [ "$1" = d2 ]; then powershell.exe -NoProfile -Command "Start-Sleep -Seconds 2" > /dev/null 2>&1; fi; export POB_SNAP_HOOK_S=5; run "$0" "$1" "$2"'
ok "⑦ 登録の窓：待ち手が作り終わった写しを使い回す（rc=$(cat "$T/rc_d1.txt")・$(cat "$T/rc_d2.txt")・ビルド $(nb) 回＝1 のはず）" $([ "$(cat "$T/rc_d1.txt")$(cat "$T/rc_d2.txt")" = 00 ] && [ "$(nb)" = 1 ] && echo 1 || echo 0)

reset   # ⑧ ready の直後の作り直し：待ち手 W は〈ready 無し〉を見た後に止まり、その間に作り手 C が ready を置いて終わる。W は役を取っても写しを消さず使い回す
printf '%s
' "A e1 none" "A e2 afterready" | xargs -P 2 -L 1 bash -c 'if [ "$1" = e2 ]; then powershell.exe -NoProfile -Command "Start-Sleep -Seconds 1" > /dev/null 2>&1; fi; export POB_SNAP_HOOK_S=8; run "$0" "$1" "$2"'
ok "⑧ ready 直後に作り直さない（rc=$(cat "$T/rc_e1.txt")・$(cat "$T/rc_e2.txt")・ビルド $(nb) 回＝1 のはず）" $([ "$(cat "$T/rc_e1.txt")$(cat "$T/rc_e2.txt")" = 00 ] && [ "$(nb)" = 1 ] && echo 1 || echo 0)

reset   # ⑨ 他人の門を消さない：A は門の中で 3 秒止まる（止め所 gate）。その間に門の持ち主が別の生きた走り（この台本）に替わった体にし、A が門を出た後も門が残る
export TESTPID=$$
watch9() { powershell.exe -NoProfile -Command "Start-Sleep -Seconds 1" > /dev/null 2>&1; echo "$TESTPID" > "$T/snap.gate/pid"
  powershell.exe -NoProfile -Command "Start-Sleep -Milliseconds 4500" > /dev/null 2>&1
  if [ -d "$T/snap.gate" ]; then echo 残った > "$T/gate_after.txt"; else echo 消えた > "$T/gate_after.txt"; fi; rm -rf "$T/snap.gate"; }
export -f watch9
printf '%s
' "A f1 gate" "W w none" | xargs -P 2 -L 1 bash -c 'if [ "$0" = W ]; then watch9; else run "$0" "$1" "$2"; fi'
ok "⑨ 他人の門を消さない（A が門を出た後の門＝$(cat "$T/gate_after.txt" 2>/dev/null)・A の rc=$(cat "$T/rc_f1.txt" 2>/dev/null)）" $([ "$(cat "$T/gate_after.txt" 2>/dev/null)" = 残った ] && echo 1 || echo 0)

reset   # ⑩ 門の待ちの上限：生きた持ち主が門を持ち続ける＝上限（3 秒）で持ち主と PID を出して rc≠0 で止まる
mkdir -p "$T/snap.gate"; echo "$$" > "$T/snap.gate/pid"
SNAP_GATE_WAIT_S=3 timeout 40 bash -c 'run A g1' || echo $? > "$T/rc_g1.txt"; rm -rf "$T/snap.gate"
ok "⑩ 門の待ちに上限（rc=$(cat "$T/rc_g1.txt")・報告の行＝$(grep -c '門が 3 秒開かない' "$T/log_g1.txt") 行）" $([ "$(cat "$T/rc_g1.txt")" != 0 ] && grep -q "持ち主 PID $$" "$T/log_g1.txt" && echo 1 || echo 0)

reset   # ⑪ 空の pid は死んだと見ない：書きかけの門（pid がまだ無い）を 2 秒後に生きた PID が書く。それまでに片づけない
mkdir -p "$T/snap.gate"
printf '%s
' "A h1" "W w" | xargs -P 2 -L 1 bash -c 'if [ "$0" = W ]; then powershell.exe -NoProfile -Command "Start-Sleep -Seconds 2" > /dev/null 2>&1; echo "$TESTPID" > "$T/snap.gate/pid"; powershell.exe -NoProfile -Command "Start-Sleep -Seconds 3" > /dev/null 2>&1; rm -rf "$T/snap.gate"; else run "$0" "$1"; fi'
ok "⑪ 空の pid の門を死んだと見ない（rc=$(cat "$T/rc_h1.txt")・古い門を片づけた行＝$(grep -c '古い門を片づけた' "$T/log_h1.txt") 行＝0 のはず）" $([ "$(cat "$T/rc_h1.txt")" = 0 ] && ! grep -q '古い門を片づけた' "$T/log_h1.txt" && echo 1 || echo 0)
[ $rc = 0 ] && echo "snaplock_selftest：全部通った" || echo "snaplock_selftest：赤あり"
exit $rc
