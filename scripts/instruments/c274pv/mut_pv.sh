#!/usr/bin/env bash
# (1940) c274pv 突然変異の台本：使い捨ての木 <木> の Meritocracy.cs に突然変異を 1 つずつ入れ、隔離ビルドで MiddleTwoWayTests を回し、赤と緑を表に書く。
# 使い方：bash mut_pv.sh <使い捨ての木> <隔離ビルドの道> <出力の表>
# 終わると <出力の表>.done に rc を書く。
set -u
T="$1"; ART="$2"; OUT="$3"
F="$T/PriceOfBread.SimCore/Meritocracy.cs"
cp "$F" "$F.orig"
: > "$OUT.tmp"
mut() {   # $1 名 $2 古い字 $3 新しい字
  cp "$F.orig" "$F"
  python -I -X utf8 -c "
import sys
p,o,n=sys.argv[1],sys.argv[2],sys.argv[3]
s=open(p,'rb').read().decode('utf-8')
if s.count(o)!=1: sys.exit('突然変異の字が 1 か所でない：'+o)
open(p,'wb').write(s.replace(o,n).encode('utf-8'))" "$F" "$2" "$3" || { printf '%s\t置けない\n' "$1" >> "$OUT.tmp"; return; }
  if ! dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" > "$OUT.$1.build.txt" 2>&1; then printf '%s\tビルド失敗\n' "$1" >> "$OUT.tmp"; return; fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~MiddleTwoWayTests" > "$OUT.$1.test.txt" 2>&1
  red=$(grep -oE "MiddleTwoWayTests\.T[0-9]" "$OUT.$1.test.txt" | grep -v "^$" | sort -u | sed 's/.*\.//' | tr '\n' ' ')
  sum=$(grep -E "失敗:|Failed:" "$OUT.$1.test.txt" | tail -1)
  printf '%s\t赤＝%s\t%s\n' "$1" "${red:-なし}" "$sum" >> "$OUT.tmp"
}
mut mu0_none 'internal static double AttractRatio(' 'internal static double AttractRatio('
mut mu1_entry_cap 'from.Size * (attract - 1.0) * minorityF' 'from.Size * Math.Min(attract - 1.0, 1.0) * minorityF'
mut mu2_old_threshold 'if (t.Size <= Eps || !(x < 1.0)) continue;' 'if (t.Size <= Eps || !(x < 1.0) || AssetPerCap(t) >= 0.4 * avgPerCap) continue;'
mut mu3_rate_x2 'c.MiddleExitRatePerQuarter.Value * (1.0 - x) * t.Size' '2.0 * c.MiddleExitRatePerQuarter.Value * (1.0 - x) * t.Size'
mut mu4_no_zero_rule 'if (own <= Eps && point <= Eps) return 1.0;' ''
mut mu5_no_merchant_artisan 'if (t.Size <= Eps || !(x < 1.0)) continue;' 'if (t.Size <= Eps || !(x < 1.0) || i >= tn) continue;'   # (1940 後半) 州の頭の x のループと字が重なるので出のループの門で外す
mut mu6_no_exit 'c.MiddleExitRatePerQuarter.Value * (1.0 - x) * t.Size' '0.0 * t.Size'
mut mu7_live_x 'double x = xs[i];' 'double x = AttractRatio(t, fromIncome, c);'   # (1940 後半) 出が人を動かした後の x を読む（腕の前の反証の中）
cp "$F.orig" "$F"; rm -f "$F.orig"
mv "$OUT.tmp" "$OUT"
echo "rc=0" > "$OUT.done"
