#!/usr/bin/env bash
# (1838) c249hl 突然変異の台本：使い捨ての木 <木> で μ1〜μ7 を 1 本ずつ当て、StapleLambdaFlowTests を名指しで回して門ごとの赤と緑を書く。
# 呼び方: bash scripts/instruments/c249hl/mut_hl.sh <使い捨ての木> <出力のフォルダ> <ビルドの置き場>
# 出力: <出力>/mut_<μ>_<木のコミット>.txt（dotnet test の門ごとの行）・<出力>/mut_<μ>.diff（当てた差分）・<出力>/table.tsv（μ×門）
set -u
T="${1:?木}"; O="${2:?出力}"; A="${3:?ビルドの置き場}"
mkdir -p "$O"
F=PriceOfBread.SimCore/EconomyStep.cs
C=$(git -C "$T" rev-parse --short=9 HEAD)
[ -f "$O/table.tsv" ] || printf 'mu\tcommit\tG1a\tG1b\tG1c\tG1d\tG2\tG3\n' > "$O/table.tsv"   # MUS で一部だけ回す時は表に足す
for MU in ${MUS:-mu1 mu2 mu3 mu4 mu5 mu6 mu7}; do
  git -C "$T" checkout -q -- "$F"
  python -I -X utf8 "$(dirname "$0")/mut_apply.py" "$T/$F" "$MU" || { echo "適用に失敗 $MU"; exit 2; }
  git -C "$T" diff -- "$F" > "$O/mut_$MU.diff"
  R="$O/mut_${MU}_$C.txt"
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$A" --filter "FullyQualifiedName~StapleLambdaFlowTests" --logger "trx;LogFileName=mut_$MU.trx" --results-directory "$A/trx" > "$R" 2>&1
  python -I -X utf8 "$(dirname "$0")/trx_outcome.py" "$A/trx/mut_$MU.trx" >> "$R"
  python -I -X utf8 -c "import sys;p=sys.argv[1];b=open(p,'rb').read();open(p,'wb').write(b.replace(b'\r\n',b'\n'))" "$R"   # measurements/ は LF
  row="$MU	$C"
  for G in G1a G1b G1c G1d G2 G3; do
    if grep -q "^OUTCOME Failed .*StapleLambdaFlowTests.${G}_" "$R"; then row="$row	赤";
    elif grep -q "^OUTCOME Passed .*StapleLambdaFlowTests.${G}_" "$R"; then row="$row	緑";
    else row="$row	不明"; fi
  done
  printf '%s\n' "$row" >> "$O/table.tsv"
done
git -C "$T" checkout -q -- "$F"
echo "rc=0 mut" > "$O/mut.done"
