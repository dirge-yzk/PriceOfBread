#!/usr/bin/env bash
# 2026-11-28：batch.sh の SNAP_REUSE の口（BATCH_SNAP_REUSE）の自己試験。偽の measure.sh（受けた環境と引数を書くだけ）で、シミュは回さない。
#   bash batch_snap_selftest.sh   全部通れば 0
#   ⑦注入（編集）の違う 2 本は別の snap になる（同じ注入は同じ snap・使い回す口では snap を消さない）
#   ⑧既定（変数なし）では 注入前の batch.sh（0f019b959） と同じ列（測る命令の環境と引数・snap の消し方）になる
SPD="$(cd "$(dirname "$0")/.." && pwd)"; REPO="$(cd "$SPD/../.." && pwd)"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
export PATH="/usr/bin:/c/Program Files/Git/usr/bin:/c/Program Files/Git/cmd:$PATH" POB_ARMS_DIR="$T/arms" POB_REPO="$REPO"
mkdir -p "$T/sp/tools" "$T/ft/PriceOfBread.Runner"
cp "$SPD/tools/arms.sh" "$T/sp/tools/"; cp "$SPD/batch.sh" "$T/sp/batch_new.sh"; ( cd "$REPO" && git show 0f019b959:scripts/instruments/batch.sh ) > "$T/sp/batch_old.sh"
cat > "$T/ft/measure.sh" <<'EOS'
#!/usr/bin/env bash
echo "measure SNAP_DIR=${SNAP_DIR:-} SNAP_REUSE=${SNAP_REUSE:-} SEEDS=${SEEDS:-} ARGS=${*:2}" >> "$W_FAKELOG"
mkdir -p "$SNAP_DIR"; echo "判定: ok" > "$1"
EOS
printf 'class A{}\n' > "$T/ft/a.cs"
printf 'import sys\n' > "$T/e1.py"; printf 'import sys\nx=2\n' > "$T/e2.py"
sc() { # バッチの台本 作業名 編集 ... ＝ prep と run を 1 回（run の前に snap_a_2 に印を置く）
  local B="$1" W="$T/$2"; shift 2; mkdir -p "$W/snap_a_2"; echo m > "$W/snap_a_2/marker"
  POB_WORK="$W" W_FAKELOG="$W/fake.log" bash "$T/sp/$B" prep a "dir:$T/ft" plain "$@" > "$W/prep.log" 2>&1
  POB_WORK="$W" W_FAKELOG="$W/fake.log" bash "$T/sp/$B" run a 2 > "$W/run.log" 2>&1
  echo "rc=$?" >> "$W/run.log"
}
norm() { sed "s#$T/[a-z0-9_]*/#<W>/#g" "$1"; }
rc=0; ok() { if [ "$2" = 1 ]; then echo "通る：$1"; else echo "赤：$1"; rc=1; fi; }
# ⑧既定
sc batch_old.sh w_old; sc batch_new.sh w_new
D=$(diff <(norm "$T/w_old/fake.log") <(norm "$T/w_new/fake.log") | wc -l)
ok "⑧既定は 注入前の batch.sh（0f019b959） と同じ命令の環境と引数（差 $D 行・$(cat "$T/w_new/fake.log" | cut -c1-90 | sed "s#$T/[a-z0-9_]*/#<W>/#")）" $([ "$D" = 0 ] && [ -s "$T/w_new/fake.log" ] && echo 1 || echo 0)
ok "⑧既定は始めに snap を消す（印が無い＝旧と同じ・旧 $([ -e "$T/w_old/snap_a_2/marker" ] && echo 有 || echo 無)・新 $([ -e "$T/w_new/snap_a_2/marker" ] && echo 有 || echo 無)）" $([ ! -e "$T/w_new/snap_a_2/marker" ] && [ ! -e "$T/w_old/snap_a_2/marker" ] && echo 1 || echo 0)
ok "⑧既定では SNAP_REUSE を立てない" $(grep -q 'SNAP_REUSE= ' "$T/w_new/fake.log" && echo 1 || echo 0)
# ⑦使い回す口
export BATCH_SNAP_REUSE=1
sc batch_new.sh r1 "$T/e1.py"; sc batch_new.sh r2 "$T/e2.py"
S1=$(grep -o 'SNAP_DIR=[^ ]*' "$T/r1/fake.log" | sed "s#$T/r1/##"); S2=$(grep -o 'SNAP_DIR=[^ ]*' "$T/r2/fake.log" | sed "s#$T/r2/##")
ok "⑦注入の違う 2 本は別の snap（$S1 と $S2）" $([ -n "$S1" ] && [ "$S1" != "$S2" ] && echo 1 || echo 0)
cp -r "$T/r1" "$T/r3"; sc batch_new.sh r3 "$T/e1.py"   # 同じ注入をもう 1 回
S3=$(grep -o 'SNAP_DIR=[^ ]*' "$T/r3/fake.log" | tail -1 | sed "s#$T/r3/##")
ok "⑦同じ注入は同じ snap（$S3）" $([ "$S3" = "$S1" ] && echo 1 || echo 0)
D1="${S1#SNAP_DIR=}"
ok "⑦口では SNAP_REUSE=1 を渡し・終わりに snap を消さない（$D1 が残り・始めの印も残る）" $(grep -q 'SNAP_REUSE=1' "$T/r1/fake.log" && [ -d "$T/r1/$D1" ] && [ -e "$T/r1/snap_a_2/marker" ] && echo 1 || echo 0)
[ $rc = 0 ] && echo "batch_snap_selftest：全部通った" || echo "batch_snap_selftest：赤あり"
exit $rc
