#!/usr/bin/env bash
# 2026-11-28：measure.sh の snap の錠の自己試験。小さい偽の木と偽の dotnet（ビルドに数秒かかる）で、本物のシミュは回さない（全体で 1 分ほど）。
#   bash snaplock_selftest.sh [measure.sh のパス]   全部通れば 0
#   HOOKPATCH=1＝M に確かめ用の止め所（snap_hook）を差し込んだ写しで回す（止め所を持たない古い版 9df8f62de で窓が開くことを見せる用）
#   ④違う木の 2 本を同じ SNAP_DIR で同時に起こす→2 本目が拒む（黙って消さない・1 本目のビルドは 1 回）
#   ⑤同じ木の 2 本→2 本目が待って使い回す（ビルドは 1 回）　⑥死んだ PID の古い錠→片づけて進む（片づけた旨の行が出る）
M="${1:-$(cd "$(dirname "$0")/../../.." && pwd)/measure.sh}"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
if [ "${HOOKPATCH:-0}" = "1" ]; then
  python -I -X utf8 - "$M" "$T/m_patched.sh" <<'EOP'
import sys
s=open(sys.argv[1],encoding='utf-8',newline='').read()
s=s.replace('snap_lock_live_users() {','snap_hook() { if [ "${POB_SNAP_HOOK:-}" = "$1" ]; then snap_pause "${POB_SNAP_HOOK_S:-3}"; fi; }\nsnap_lock_live_users() {',1)
s=s.replace('      echo "[snap 錠] 古い錠を片づけた','      snap_hook cleanup\n      echo "[snap 錠] 古い錠を片づけた',1)
s=s.replace('    mkdir -p "$lock/users" 2>/dev/null; echo "$$"','    snap_hook register\n    mkdir -p "$lock/users" 2>/dev/null; echo "$$"',1)
assert s.count('snap_hook')==3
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
[ $rc = 0 ] && echo "snaplock_selftest：全部通った" || echo "snaplock_selftest：赤あり"
exit $rc
