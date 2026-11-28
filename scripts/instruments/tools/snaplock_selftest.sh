#!/usr/bin/env bash
# 2026-11-28：measure.sh の snap の錠の自己試験。小さい偽の木と偽の dotnet（ビルドに数秒かかる）で、本物のシミュは回さない（全体で 1 分ほど）。
#   bash snaplock_selftest.sh [measure.sh のパス]   全部通れば 0
#   ④違う木の 2 本を同じ SNAP_DIR で同時に起こす→2 本目が拒む（黙って消さない・1 本目のビルドは 1 回）
#   ⑤同じ木の 2 本→2 本目が待って使い回す（ビルドは 1 回）　⑥死んだ PID の古い錠→片づけて進む（片づけた旨の行が出る）
M="${1:-$(cd "$(dirname "$0")/../../.." && pwd)/measure.sh}"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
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
run() { # 木 ログ名
  DOTNET="$T/fakedotnet" SNAP_DIR="$T/snap" bash "$T/$1/measure.sh" "$T/out_$2.txt" fakecmd > "$T/log_$2.txt" 2>&1; echo $? > "$T/rc_$2.txt"; }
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
[ $rc = 0 ] && echo "snaplock_selftest：全部通った" || echo "snaplock_selftest：赤あり"
exit $rc
