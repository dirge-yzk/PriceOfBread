#!/usr/bin/env bash
# (1614) c186vb 突然変異の台本：使い捨ての木 <木> で 1 か所ずつ変えて BuildSeesVacancyTests を回し、試験ごとの合否を 1 行に書く。
#   bash mutate.sh <木> <出力.txt>   （木は git worktree の detached の写し・終わりに各ファイルを git checkout で戻す）
set -u
T="$1"; OUT="$2"; ART=D:/PoB_work/c186vb_mut_art; R="$(cd "$(dirname "$0")" && pwd)"
FE=PriceOfBread.SimCore/FactoryEquipment.cs; SP=PriceOfBread.SimCore/SelfPlay.cs; CO=PriceOfBread.SimCore/Coefficients.p04_trade.cs
REP="$T/scripts/instruments/tools/replace1.py"
L2='double lay = 0; var seen = new System.Collections.Generic.HashSet<int>(); foreach (var q in r.Producers) if (Eligible(q) && q.LaborPopIndex >= 0 && q.LaborPopIndex < r.Pops.Count && seen.Add(q.LaborPopIndex)) lay += r.Pops[q.LaborPopIndex].Size; double o = lay > 0 ? sS / lay : 1.0;'
: > "$OUT"
echo "# (1614) c186vb 突然変異（木 $(git -C "$T" rev-parse --short HEAD)・BuildSeesVacancyTests・$(date '+%F %T')）" >> "$OUT"
run() {   # $1＝名 $2..＝置き換え（ファイル 旧 新）の組
  local name="$1"; shift
  while [ $# -ge 3 ]; do
    python -I -X utf8 "$REP" "$T/$1" "$2" "$3" > /dev/null || { echo "$name	置き換え失敗 $1" >> "$OUT"; git -C "$T" checkout -q -- PriceOfBread.SimCore; return; }
    shift 3
  done
  local trx="D:/PoB_work/c186vb_work/mut_$name.trx"; rm -f "$trx"
  dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~BuildSeesVacancyTests" --logger "trx;LogFileName=$trx" > "D:/PoB_work/c186vb_work/mut_$name.log" 2>&1
  python -I -X utf8 - "$trx" "$name" >> "$OUT" <<'PY'
import sys, re
p, name = sys.argv[1], sys.argv[2]
try: s = open(p, encoding='utf-8').read()
except OSError: print(f'{name}\tビルドか走りの失敗（trx なし）'); sys.exit()
res = sorted((re.sub(r'^.*BuildSeesVacancyTests\.', '', t).split('_')[0], o) for t, o in re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', s))
print(name + '\t' + '\t'.join(f'{t}={"緑" if o == "Passed" else "赤"}' for t, o in res))
PY
  git -C "$T" checkout -q -- PriceOfBread.SimCore
}
run μ0
run μ1 "$FE" 'double o = sH / sS;' 'double o = 1.0;'
run μ2 "$FE" 'double o = sH / sS;' "$L2"
run μ3 "$SP" ') score *= FactoryEquipment.FillOf(pr);' ') score *= 1.0;'
run μ4 "$FE" 'if (vac) w *= FillOf(s);' 'if (vac) w *= 1.0;'
run μ5 "$CO" 'public double BuildSeesVacancy = 1;' 'public double BuildSeesVacancy = 0;'
run μ6 "$FE" 'if (!(sc > 0)) return 1.0;' 'if (!(sc > 0)) return 0.0;'
run μ7 "$SP" 'if (vac && !ReferenceEquals(World.FindFactory(rg, pr.GoodId), pr)) continue;' 'if (vac && pr.GoodId < -1) continue;'
run μ8 "$SP" 'if (vac && FactoryEquipment.Eligible(upstream)) us *= FactoryEquipment.FillOf(upstream);' 'if (vac && FactoryEquipment.Eligible(upstream)) us *= 1.0;'
echo "# 終わり $(date '+%F %T')" >> "$OUT"
