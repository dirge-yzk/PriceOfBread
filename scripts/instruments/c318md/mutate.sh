#!/usr/bin/env bash
# (2119) c318md（(2113) c317md の写し） 突然変異の台本：使い捨ての木（git worktree --detach）に μ0〜μ4 を 1 つずつ当て、門の試験を回し、trx から試験ごとの合否を表に書いて戻す。
# 呼び方：bash scripts/instruments/c318md/mutate.sh <使い捨ての木> <作業フォルダ> <出力の表>
set -u
T="$1"; W="$2"; OUT="$3"
F="FullyQualifiedName~MedicineHerbalRecipeTests|FullyQualifiedName~SulfuricAcidSodaAshTests.使い手の表_硫酸とソーダ灰とその両方"
printf 'mutation\ttest\toutcome\n' > "$OUT"
for m in none μ0 μ1 μ2 μ3 μ4; do
  python -I -X utf8 "$(dirname "$0")/mutate.py" "$T" reset
  [ "$m" != none ] && python -I -X utf8 "$(dirname "$0")/mutate.py" "$T" "$m"
  rm -rf "$W/trx_$m"
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$W/mut_art" --filter "$F" --logger trx --results-directory "$W/trx_$m" > "$W/mut_$m.log" 2>&1
  python -I -X utf8 -c "
import sys,glob,re
for p in glob.glob(sys.argv[1]+'/*.trx'):
    s=open(p,encoding='utf-8').read()
    for mm in re.finditer(r'<UnitTestResult [^>]*testName=\"([^\"]+)\"[^>]*outcome=\"(\w+)\"', s):
        n=mm.group(1).split('.')[-1]; sys.stdout.buffer.write(f'{sys.argv[2]}\t{n}\t{mm.group(2)}\n'.encode())
" "$W/trx_$m" "$m" >> "$OUT"
done
python -I -X utf8 "$(dirname "$0")/mutate.py" "$T" reset
