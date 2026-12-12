#!/usr/bin/env bash
# (1810) c241js 突然変異 μ1〜μ4 を使い捨ての木で回し、JointStockNeedTests の門 G1〜G4 の赤と緑を表にする。
# 呼び方: bash scripts/instruments/c241js/mut_js.sh <リポジトリ> <木のコミット> <作業フォルダ> <表の出力フォルダ>
#   作業フォルダに git archive で SimCore・Display・Runner・Tests を取り出し、突然変異ごとに Discovery.cs を旧（890dcce5f＝sw の形）か 1 か所の置き換えにして
#   隔離ビルド（<作業フォルダ>/art）→ dotnet test --filter JointStockNeedTests --logger trx → <表>/mut_table_<木>.tsv。生（trx・ログ）は <作業フォルダ>/out。終わりに <表>/mut_<木>.done。
#   μ1＝sw の形（Eligible の Scale の和×P÷年の所得）・μ2＝絞りを外す（Eligible・持ち主と民間の絞りなし）・μ3＝分子と分母を入れ替える・μ4＝Saturate の +∞ の極限の行を外す。
#   （腕の前の追記）μ5＝持ち主の絞りだけを外す・μ6＝民間の席の代わりに Scale を足す（G5 の分）。
set -u
REPO="$1"; TREE="$2"; WORK="$3"; OUT="$4"; OLD=890dcce5f
mkdir -p "$WORK" "$OUT" "$WORK/out"
rm -rf "$WORK/t"; mkdir -p "$WORK/t"
git -C "$REPO" archive "$TREE" PriceOfBread.SimCore PriceOfBread.Display PriceOfBread.Runner PriceOfBread.Tests .editorconfig | tar -x -C "$WORK/t"
F=PriceOfBread.SimCore/Discovery.cs
TAB="$OUT/mut_table_$TREE.tsv"
printf 'mut\tgate\tresult\n' > "$TAB"
rep() { python -I -X utf8 -c "
import sys; p=sys.argv[1]; b=open(p,'rb').read(); o=sys.argv[2].encode(); n=sys.argv[3].encode()
assert b.count(o)==1, 'not found'; open(p,'wb').write(b.replace(o,n))" "$WORK/t/$F" "$1" "$2"; }
for m in base mu1 mu2 mu3 mu4 mu5 mu6; do
  git -C "$REPO" show "$TREE:$F" > "$WORK/t/$F"
  ok=1
  case $m in
    base) ;;
    mu1) git -C "$REPO" show "$OLD:$F" > "$WORK/t/$F" ;;
    mu2) rep 'if (fp.OwnerPopIndex != ci || !FactoryEquipment.SignalCounts(fp, c, r.SlotsPlaced)) continue;' 'if (!FactoryEquipment.Eligible(fp)) continue;' || ok=0
         rep 'double ps = FactoryEquipment.Holdings(fp).PrivateSeats;' 'double ps = fp.Scale;' || ok=0 ;;
    mu3) rep '=> capSeatWorth > 0 ? capSeatWorth / capSavings : 0;' '=> capSavings > 0 ? capSavings / capSeatWorth : 0;' || ok=0 ;;
    mu4) rep '(double.IsPositiveInfinity(s) ? TermMax : TermMax * s / (s + half))' 'TermMax * s / (s + half)' || ok=0 ;;
    mu5) rep 'if (fp.OwnerPopIndex != ci || !FactoryEquipment.SignalCounts(fp, c, r.SlotsPlaced)) continue;' 'if (!FactoryEquipment.SignalCounts(fp, c, r.SlotsPlaced)) continue;' || ok=0 ;;
    mu6) rep 'double ps = FactoryEquipment.Holdings(fp).PrivateSeats;' 'double ps = fp.Scale;' || ok=0 ;;
  esac
  if [ $ok = 0 ]; then printf '%s\tall\tPATCH_FAILED\n' "$m" >> "$TAB"; continue; fi
  if dotnet build "$WORK/t/PriceOfBread.Tests" -c Release --artifacts-path "$WORK/art" > "$WORK/out/build_$m.log" 2>&1; then
    dotnet test "$WORK/t/PriceOfBread.Tests" -c Release --artifacts-path "$WORK/art" --no-build --filter "FullyQualifiedName~JointStockNeedTests" --logger "trx;LogFileName=$WORK/out/$m.trx" > "$WORK/out/test_$m.log" 2>&1
    python -I -X utf8 -c "
import sys,re
s=open(sys.argv[1],encoding='utf-8-sig').read()
for n,o in re.findall(r'testName=\"[^\"]*JointStockNeedTests\.(G\d)[^\"]*\"[^>]*outcome=\"(\w+)\"',s): print(sys.argv[2]+'\t'+n+'\t'+o)" "$WORK/out/$m.trx" "$m" | sort >> "$TAB"
  else
    printf '%s\tall\tBUILD_FAILED\n' "$m" >> "$TAB"
  fi
done
python -I -X utf8 -c "
import sys; p=sys.argv[1]; b=open(p,'rb').read(); open(p,'wb').write(b.replace(b'\r\n',b'\n'))" "$TAB"
echo "rc=0 $(date +%H:%M)" > "$OUT/mut_$TREE.done"
