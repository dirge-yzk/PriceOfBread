#!/usr/bin/env bash
# (1442) c155ri 突然変異の腕：bash mut.sh <木の sha> <出力の txt（D:/…）> <クラス（| 区切りの FullyQualifiedName~ の組）> M0 M1 ...
#   使い捨ての worktree D:/PoB_work/wt_c155ri_mut を <木> から作り、突然変異ごとに書き換え→ビルド→試験→trx の結果を 1 行ずつ書き、最後に worktree を外す。
T=${1:?木}; OUT=${2:?出力}; FILT=${3:?クラス}; shift 3
R=D:/PoB_work/wt_c155ri; W=D:/PoB_work/wt_c155ri_mut; WK=D:/PoB_work/c155ri_work/mut; mkdir -p $WK/tmp
export TEMP=$WK/tmp TMP=$WK/tmp PYTHONUTF8=1 PYTHONIOENCODING=utf-8
: > "$OUT"
for M in "$@"; do
  git -C $R worktree remove --force $W > /dev/null 2>&1
  git -C $R worktree add --detach $W $T > $WK/wt_$M.txt 2>&1 || { echo "$M WTFAIL" >> "$OUT"; continue; }
  python $R/scripts/instruments/c155ri/muts.py $W $M >> $WK/wt_$M.txt 2>&1 || { echo "$M PATCHFAIL" >> "$OUT"; continue; }
  (cd $W && dotnet build PriceOfBread.Tests -c Release --artifacts-path $WK/art -v q -nologo > $WK/build_$M.txt 2>&1) || { echo "$M BUILDFAIL" >> "$OUT"; continue; }
  (cd $W && dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/art --no-build --filter "$FILT" --logger "trx;LogFileName=$M.trx" --results-directory $WK/trx > $WK/t_$M.txt 2>&1)
  python - "$WK/trx/$M.trx" "$M" >> "$OUT" <<'EOF'
import sys, re
s = open(sys.argv[1], encoding='utf-8').read()
r = re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', s)
print(sys.argv[2] + '\t' + '\t'.join(f"{n.split('.')[-1]}={'緑' if o == 'Passed' else '赤'}" for n, o in sorted(r)))
EOF
done
git -C $R worktree remove --force $W > /dev/null 2>&1
echo MUTDONE >> "$OUT"
