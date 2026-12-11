#!/usr/bin/env bash
# (1803) c239sw 突然変異 μ1〜μ6（μ6＝反証の中 1 の後に足した〈RGO 以外の全ての作り手を削る〉前半の形）を使い捨ての木で回し、SeatWearOnlyTests の門ごとの赤と緑を表にする。
# 呼び方: bash scripts/instruments/c239sw/mut_sw.sh <リポジトリ> <木のコミット> <作業フォルダ> <出力フォルダ>
#   作業フォルダに git archive で SimCore・Display・Runner（試験が 1 本取り込む）・Tests を取り出し、突然変異ごとに旧の規則のファイル（d81eedefb）か 1 行の削除を当てて、
#   隔離ビルド（<作業フォルダ>/art）→ dotnet test --filter SeatWearOnlyTests --logger trx → 門ごとの結果を <出力>/mut_table.tsv に書く。終わりに <出力>/mut.done。
set -u
REPO="$1"; TREE="$2"; WORK="$3"; OUT="$4"; OLD=d81eedefb
mkdir -p "$WORK" "$OUT"
rm -rf "$WORK/t"; mkdir -p "$WORK/t"
git -C "$REPO" archive "$TREE" PriceOfBread.SimCore PriceOfBread.Display PriceOfBread.Runner PriceOfBread.Tests .editorconfig | tar -x -C "$WORK/t"
restore() { for f in "$@"; do git -C "$REPO" show "$TREE:$f" > "$WORK/t/$f"; done; }
old() { for f in "$@"; do git -C "$REPO" show "$OLD:$f" > "$WORK/t/$f"; done; }
ALL="PriceOfBread.SimCore/EconomyStep.cs PriceOfBread.SimCore/Simulation.cs PriceOfBread.SimCore/Diplomacy.cs PriceOfBread.SimCore/Discovery.cs PriceOfBread.SimCore/Instruments/Instruments.cs PriceOfBread.SimCore/Coefficients.p04_trade.cs PriceOfBread.SimCore/Coefficients.p08_audit_soldiers.cs PriceOfBread.SimCore/Coefficients.p10_ai_silver_overrides.cs"
printf 'mut\tgate\tresult\n' > "$OUT/mut_table.tsv"
for m in base mu1 mu2 mu3 mu4 mu5 mu6; do
  restore $ALL
  case $m in
    base) ;;
    mu1) old PriceOfBread.SimCore/EconomyStep.cs PriceOfBread.SimCore/Instruments/Instruments.cs PriceOfBread.SimCore/Coefficients.p04_trade.cs PriceOfBread.SimCore/Coefficients.p08_audit_soldiers.cs PriceOfBread.SimCore/Coefficients.p10_ai_silver_overrides.cs ;;
    mu2) old PriceOfBread.SimCore/Simulation.cs PriceOfBread.SimCore/Coefficients.p04_trade.cs ;;
    mu3) old PriceOfBread.SimCore/Diplomacy.cs ;;
    mu4) python -I -X utf8 -c "
import sys; p=sys.argv[1]; b=open(p,'rb').read()
o=b'                            FactoryEquipment.WearSlots(rz, wear, Cost);\r\n'
assert b.count(o)==1; open(p,'wb').write(b.replace(o,b''))" "$WORK/t/PriceOfBread.SimCore/Diplomacy.cs" ;;
    mu6) python -I -X utf8 -c "
import sys; p=sys.argv[1]; b=open(p,'rb').read()
o=b'                            FactoryEquipment.WearSlots(rz, wear, Cost);\r\n'
n=b'                            foreach (var fz in rz.Producers) if (!fz.IsRgo) { fz.Scale *= 1.0 - wear; fz.BuiltScale *= 1.0 - wear; }\r\n'
assert b.count(o)==1; open(p,'wb').write(b.replace(o,n))" "$WORK/t/PriceOfBread.SimCore/Diplomacy.cs" ;;
    mu5) old PriceOfBread.SimCore/Discovery.cs ;;
  esac
  if dotnet build "$WORK/t/PriceOfBread.Tests" -c Release --artifacts-path "$WORK/art" > "$OUT/build_$m.log" 2>&1; then
    dotnet test "$WORK/t/PriceOfBread.Tests" -c Release --artifacts-path "$WORK/art" --no-build --filter "FullyQualifiedName~SeatWearOnlyTests" --logger "trx;LogFileName=$OUT/$m.trx" > "$OUT/test_$m.log" 2>&1
    python -I -X utf8 -c "
import sys,re
s=open(sys.argv[1],encoding='utf-8-sig').read()
for n,o in re.findall(r'testName=\"[^\"]*SeatWearOnlyTests\.(G\d)[^\"]*\"[^>]*outcome=\"(\w+)\"',s): print(sys.argv[2]+'\t'+n+'\t'+o)" "$OUT/$m.trx" "$m" | sort >> "$OUT/mut_table.tsv"
  else
    printf '%s\tall\tBUILD_FAILED\n' "$m" >> "$OUT/mut_table.tsv"
  fi
done
echo "rc=0 mut $TREE" > "$OUT/mut.done"
