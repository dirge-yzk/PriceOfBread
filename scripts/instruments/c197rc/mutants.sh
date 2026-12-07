#!/usr/bin/env bash
# (1690) c204fj 注：旗 ConscriptTargetByEnvelope は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1658) c197rc 突然変異の回し（使い捨ての木・1 本ずつ当てて機構の試験を回し、試験ごとの合否を書く）。
# 使い方：bash scripts/instruments/c197rc/mutants.sh <使い捨ての木（git worktree・元のコミットに戻せる物）> <出力の表> [μ の名...]
# 木は git checkout -- . で元に戻してから当てる。ビルドは木ごとの --artifacts-path（<木>_art）。
set -u
TREE=$1; OUT=$2; shift 2
MS=${*:-none m0 m1 m2 m3 m4 m5}
HERE=$(cd "$(dirname "$0")" && pwd)
FILTER="FullyQualifiedName~ConscriptTargetByEnvelopeTests"
echo -e "mutant\ttest\toutcome" > "$OUT"
for m in $MS; do
  git -C "$TREE" checkout -q -- .
  if ! python -I -X utf8 "$HERE/mutants.py" "$TREE" "$m"; then echo -e "$m\t*\tAPPLY_FAILED" >> "$OUT"; continue; fi
  rm -rf "${TREE}_trx_$m"
  ( cd "$TREE" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "${TREE}_art" --filter "$FILTER" --logger "trx;LogFileName=t.trx" --results-directory "${TREE}_trx_$m" > "${TREE}_log_$m.txt" 2>&1 )
  trx=$(ls "${TREE}_trx_$m"/*.trx 2>/dev/null | head -1)
  if [ -z "$trx" ]; then echo -e "$m\t*\tBUILD_FAILED" >> "$OUT"; continue; fi
  python -I -X utf8 - "$trx" "$m" >> "$OUT" <<'PY'
import sys, re
sys.stdout.reconfigure(newline='\n')
t = open(sys.argv[1], encoding='utf-8').read()
for name, oc in re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', t):
    print(f'{sys.argv[2]}\t{name.split(".")[-1]}\t{oc}')
PY
done
git -C "$TREE" checkout -q -- .
echo "done" >> "$OUT.done"
