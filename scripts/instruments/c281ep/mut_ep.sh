#!/usr/bin/env bash
# (1965) 線 c281ep の突然変異：使い捨ての木（git worktree・HEAD から）で 1 行を置き換え、対象の試験だけを回す。
# 使い方: bash mut_ep.sh <リポジトリ> <使い捨ての木の道> <作業フォルダ> <出力の表>
# m1＝内の輪の感染源を生の値で読む・m2＝写しを i の巡回ごとに取り直す。表は 変異・試験・結果（合格/失敗）。
set -u
REPO=$1; TREE=$2; WORK=$3; OUT=$4
F=PriceOfBread.SimCore/MultiNationSim.cs
FILTER="FullyQualifiedName~EpidemicTransmissionOrderTests|FullyQualifiedName~EpidemicByUrbanContactTests"
git -C "$REPO" worktree add --detach "$TREE" HEAD > /dev/null 2>&1 || exit 2
: > "$OUT"
echo "head	$(git -C "$TREE" rev-parse --short HEAD)" >> "$OUT"
for m in m1 m2; do
  git -C "$TREE" checkout -q -- "$F"
  case $m in
    m1) OLD='                if (!src[j]) continue;   // 年の頭の感染源でない'
        NEW='                if (m.EpidemicActiveYears <= 0) continue;   // 年の頭の感染源でない' ;;
    m2) OLD='            var w = Nations[i].World;
            if (src[i]) continue;'
        NEW='            for (int k = 0; k < n; k++) src[k] = Nations[k].World.EpidemicActiveYears > 0; var w = Nations[i].World;
            if (src[i]) continue;' ;;
  esac
  python -I -X utf8 - "$TREE/$F" "$OLD" "$NEW" <<'PY' || { echo "$m	置き換え失敗" >> "$OUT"; continue; }
import sys
p, a, c = sys.argv[1], sys.argv[2].encode(), sys.argv[3].encode()
b = open(p, 'rb').read()
assert b.count(a) == 1, 'count'
open(p, 'wb').write(b.replace(a, c))
PY
  echo "$m	diff_lines	$(git -C "$TREE" diff --numstat -- "$F" | awk '{print $1"+"$2"-"}')" >> "$OUT"
  ( cd "$TREE" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$WORK/art_mut" --filter "$FILTER" --logger "trx;LogFileName=$m.trx" --results-directory "$WORK/mut_$m" > "$WORK/mut_$m.log" 2>&1 )
  python -I -X utf8 - "$WORK/mut_$m/$m.trx" "$m" >> "$OUT" <<'PY'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
for name, res in re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', t):
    print(f"{sys.argv[2]}\t{name.split('.')[-1]}\t{res}")
PY
done
git -C "$TREE" checkout -q -- "$F"
git -C "$REPO" worktree remove --force "$TREE"
echo end >> "$OUT"
