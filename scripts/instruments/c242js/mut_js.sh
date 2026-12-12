#!/usr/bin/env bash
# (1814) c242js 突然変異 μ1〜μ5 を使い捨ての木で回し、JointStockNeedTests の門 G1〜G5 の赤と緑を表にする（(1810) c241js の台本を写して形 F に合わせた）。
# 呼び方: bash scripts/instruments/c242js/mut_js.sh <リポジトリ> <木のコミット> <作業フォルダ> <表の出力フォルダ>
#   作業フォルダに git archive で SimCore・Display・Runner・Tests を取り出し、突然変異ごとに Discovery.cs を旧（029b56d98＝今までの形）か置き換えにして
#   隔離ビルド（<作業フォルダ>/art）→ dotnet test --filter JointStockNeedTests --logger trx → <表>/mut_table_<木>.tsv。生（trx・ログ）は <作業フォルダ>/out。終わりに <表>/mut_<木>.done。
#   μ1＝形 E（Σ州 資本家の席の値打ち÷資本家の持ち金の正の和）・μ2＝今までの形（全ての席の値打ち÷年の所得＝旗 0 の盤面）・μ3＝分子と分母を入れ替える・
#   μ4＝分母に資本家の席の値打ちを足す・μ5＝Saturate の +∞ の極限の行を外す。
set -u
REPO="$1"; TREE="$2"; WORK="$3"; OUT="$4"; OLD=029b56d98
mkdir -p "$WORK" "$OUT" "$WORK/out"
rm -rf "$WORK/t"; mkdir -p "$WORK/t"
git -C "$REPO" archive "$TREE" PriceOfBread.SimCore PriceOfBread.Display PriceOfBread.Runner PriceOfBread.Tests .editorconfig | tar -x -C "$WORK/t"
F=PriceOfBread.SimCore/Discovery.cs
TAB="$OUT/mut_table_$TREE.tsv"
printf 'mut\tgate\tresult\n' > "$TAB"
rep() { python -I -X utf8 -c "
import sys; p=sys.argv[1]; b=open(p,'rb').read(); o=sys.argv[2].encode(); n=sys.argv[3].encode()
assert b.count(o)==1, 'not found'; open(p,'wb').write(b.replace(o,n))" "$WORK/t/$F" "$1" "$2"; }
for m in base mu1 mu2 mu3 mu4 mu5; do
  git -C "$REPO" show "$TREE:$F" > "$WORK/t/$F"
  ok=1
  case $m in
    base) ;;
    mu1) rep 'if (seats > 0) { seatCostSum += seats * EconomyStep.BundleCost(r, c); seatSum += seats; }' 'seatCostSum += Meritocracy.CapitalistSeatWorth(r, c); seatSum += seats;' || ok=0
         rep 'return capitalistSavings > 0 ? price / (capitalistSavings / capitalistSize) : double.PositiveInfinity;' 'return capitalistSavings > 0 ? seatCostSum / capitalistSavings : double.PositiveInfinity;' || ok=0 ;;
    mu2) git -C "$REPO" show "$OLD:$F" > "$WORK/t/$F" ;;
    mu3) rep 'price / (capitalistSavings / capitalistSize)' '(capitalistSavings / capitalistSize) / price' || ok=0 ;;
    mu4) rep 'if (cp.Savings.Value > 0) capSavings += cp.Savings.Value;' 'if (cp.Savings.Value > 0) capSavings += cp.Savings.Value; capSavings += Meritocracy.CapitalistSeatWorth(r, c);' || ok=0 ;;
    mu5) rep '(double.IsPositiveInfinity(s) ? TermMax : TermMax * s / (s + half))' 'TermMax * s / (s + half)' || ok=0 ;;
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
