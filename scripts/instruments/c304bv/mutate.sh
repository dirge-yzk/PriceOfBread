#!/usr/bin/env bash
# (2066) c304bv 突然変異の台本：使い捨ての木 <木> で 1 か所ずつ変えて BuildSeesVacancyTests を回し、試験ごとの合否を 1 行に書く（c186vb/mutate.sh の写し・今の行へ）。
#   bash mutate.sh <木> <出力.txt>
set -u
T="$1"; OUT="$2"; ART=D:/PoB_work/c304bv_mut_art; W=D:/PoB_work/c304bv_work
FE=PriceOfBread.SimCore/FactoryEquipment.cs; ES=PriceOfBread.SimCore/EconomyStep.cs
REP="$T/scripts/instruments/tools/replace1.py"
L2='double lay = 0; var seen = new System.Collections.Generic.HashSet<int>(); foreach (var q in r.Producers) if (Eligible(q) && q.LaborPopIndex >= 0 && q.LaborPopIndex < r.Pops.Count && seen.Add(q.LaborPopIndex)) lay += r.Pops[q.LaborPopIndex].Size; double o = lay > 0 ? sS / lay : 1.0;'
: > "$OUT"
echo "# (2066) c304bv 突然変異（木 $(git -C "$T" rev-parse --short HEAD)・BuildSeesVacancyTests・$(date '+%F %T')）" >> "$OUT"
run() {
  local name="$1"; shift
  while [ $# -ge 3 ]; do
    python -I -X utf8 "$REP" "$T/$1" "$2" "$3" > /dev/null || { echo "$name	置き換え失敗 $1" >> "$OUT"; git -C "$T" checkout -q -- PriceOfBread.SimCore; return; }
    shift 3
  done
  local trx="$W/mut_$name.trx"; rm -f "$trx"
  dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~BuildSeesVacancyTests" --logger "trx;LogFileName=$trx" > "$W/mut_$name.log" 2>&1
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
run μ1 "$ES" 'desiredGrowth *= FactoryEquipment.Occupancy(region, costL);' ';'
run μ2 "$FE" 'double o = sH / sS;' "$L2"
run μ3 "$FE" 'internal static bool SeesVacancy(Coefficients c, Region r) => SlotsActive(c, r);' 'internal static bool SeesVacancy(Coefficients c, Region r) => false;'
run μ4 "$FE" 'if (!(sS > 0)) return 1.0;' 'if (!(sS > 0)) return 0.0;'
echo "# 終わり $(date '+%F %T')" >> "$OUT"
touch "$W/mut.done"
