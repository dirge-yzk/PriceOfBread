#!/usr/bin/env bash
# (1975) c283ns 突然変異の台本（(1971) の物を写した）：bash mutate.sh <基のコミット> <作業フォルダ> <出力の表>
# 使い捨ての木 <作業フォルダ>/mut に基のコミットを出し、m1〜m10（MUTS で絞れる）を 1 つずつ当ててビルドし、N1〜N7・H1・S1〜S5・0 の 131 の結果（合格／失敗）を表に書く。
set -u
base="$1"; work="$2"; out="$3"
here="$(cd "$(dirname "$0")" && pwd)"
repo="$(git -C "$here" rev-parse --show-toplevel)"
filt="FullyQualifiedName~StateBuildMarginalTests|FullyQualifiedName~StateBuildSignalTests|FullyQualifiedName~SteelMarketAiTests.世界の値段が門を開け儲けの率が正なら建つ"
: > "$out"
printf 'mutant\ttest\toutcome\n' >> "$out"
for m in ${MUTS:-m0 m1 m2 m3 m4 m5 m6 m7 m8 m9 m10}; do
  git -C "$repo" worktree remove --force "$work/mut" >/dev/null 2>&1
  git -C "$repo" worktree add --detach "$work/mut" "$base" >/dev/null 2>&1 || { echo "worktree failed $m" >> "$out"; continue; }
  if [ "$m" != m0 ]; then python -I -X utf8 "$here/mut.py" "$work/mut" "$m" >> "$work/mutate.log" 2>&1 || { printf '%s\tAPPLY\tfailed\n' "$m" >> "$out"; continue; }; fi
  rm -rf "$work/mut_res_$m"
  dotnet test "$work/mut/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$work/mut_art" --filter "$filt" \
      --logger "trx;LogFileName=r.trx" --results-directory "$work/mut_res_$m" > "$work/mut_$m.log" 2>&1
  python -I -X utf8 - "$work/mut_res_$m" "$m" >> "$out" <<'PY'
import glob, sys
import xml.etree.ElementTree as ET
fs = glob.glob(sys.argv[1] + '/*.trx')
if not fs:
    print('%s\tBUILD\tfailed' % sys.argv[2]); sys.exit(0)
N = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
for r in sorted(ET.parse(fs[0]).getroot().iter(N + 'UnitTestResult'), key=lambda r: r.get('testName')):
    print('%s\t%s\t%s' % (sys.argv[2], r.get('testName').split('.')[-1], r.get('outcome')))
PY
done
git -C "$repo" worktree remove --force "$work/mut" >/dev/null 2>&1
echo done > "$work/mutate.done"
