#!/usr/bin/env bash
# (1443) c155ha2 突然変異（c154ha/mut.sh の写しから）：使い捨ての木で Territory.cs・MultiNationSim.cs を 1 か所ずつ壊し、ReceiveCapRoomTests の赤と緑を数える。
#   bash mut.sh <使い捨ての木（D:/…）> <出力の表（D:/…）>
T=${1:?木}; OUT=${2:?出力}; A=D:/PoB_work/c155ha2_mutart
cd "$T" || exit 1
mkdir -p "$(dirname "$OUT")"; : > "$OUT"
export TEMP=D:/PoB_work/c155ha2_work/tmp TMP=D:/PoB_work/c155ha2_work/tmp
run() {
  local name="$1" f="$2" a="$3" b="$4"
  git checkout -q -- PriceOfBread.SimCore/Territory.cs PriceOfBread.SimCore/MultiNationSim.cs
  python -X utf8 -c "import sys;p=sys.argv[1];s=open(p,'rb').read();a=sys.argv[2].encode();b=sys.argv[3].encode();assert s.count(a)==1,('not unique',a);open(p,'wb').write(s.replace(a,b))" "$f" "$a" "$b" || { echo "$name 置き換え失敗" >> "$OUT"; return; }
  dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path $A --filter "FullyQualifiedName~ReceiveCapRoomTests" --logger "trx;LogFileName=$name.trx" --results-directory "$(dirname "$OUT")/mut_trx" > "$(dirname "$OUT")/mut_$name.log" 2>&1
  local red=$(grep -oE "失敗 [A-Za-z_.]*ReceiveCapRoomTests\.[^ ]*" "$(dirname "$OUT")/mut_$name.log" | grep -oE "T[0-9a-z]+_" | tr -d '_' | sort -u | tr '\n' ' ')
  echo "$name 赤: ${red:-なし} | $(grep -E "合計" "$(dirname "$OUT")/mut_$name.log" | tail -1)" >> "$OUT"
}
TE=PriceOfBread.SimCore/Territory.cs; MN=PriceOfBread.SimCore/MultiNationSim.cs
run M0 $TE "if (c.JobRoomSaturating > 0)" "if (c.JobRoomSaturating > 0)"
run M1 $TE "return heads * shortage / (output + shortage);" "return heads * shortage / output;"
run M2 $MN "capRate * Territory.ReceiveRoom(r, _coef) * lawCap" "capRate * r.SumPopulation() * lawCap"
run M3 $TE "if (c.JobRoomSaturating > 0)" "if (c.JobRoomSaturating > 99)"
run M4 $MN "lawCap * Territory.AbsorbFoodHousing(r, _coef)" "lawCap * Territory.AbsorbCap(r, _coef)"
git checkout -q -- $TE $MN
echo MUTDONE >> "$OUT"
