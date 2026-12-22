#!/bin/bash
# (2185) tf 突然変異の台本。使い捨て＝Fiscal.cs を書き換えて試験→git checkout で戻す。
cd D:/PoB_work/wt_c335tf
OUT=measurements/m2185_20261222_mut_tf.txt
echo "m2185 突然変異 tf  署名: Claude Sonnet 5.5" > $OUT
F=PriceOfBread.SimCore/Fiscal.cs
run() { # 名 旧 新 filter
  python -I -X utf8 - "$F" "$2" "$3" <<'PY'
import sys
p,o,n=sys.argv[1:4]
b=open(p,'rb').read().decode('utf-8'); assert b.count(o)==1,(b.count(o),o)
open(p,'wb').write(b.replace(o,n).encode('utf-8'))
PY
  echo "$1" >> $OUT
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c335tf_art --filter "$4" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | head -6 >> $OUT
  git checkout -- $F
}
FIL="FullyQualifiedName~FiscalClaimSingleSourceTests|FullyQualifiedName~EngineReadIdentityTests"
run "M1 届き m を掛け忘れる（tax＝full）" "double tax = full * m, cut = 0;" "double tax = full, cut = 0;" "$FIL"
run "M3 所得の内訳だけ払える率を掛けない（Step の paidInc）" "paidInc += kInc * f;" "paidInc += kInc * ruleMul[pi];" "$FIL"
run "M4 ForecastTax に PayRate の呼びを 1 か所足す" "double f = scan.RuleMul[pi] * pc.Rp;" "double f = scan.RuleMul[pi] * PayRate(p, pc.Claims);" "$FIL"
run "M5 元ごとに別の rp（国庫の税だけ rp を 2 度掛ける）" "tax *= rp; cut *= rp; tithe *= rp;" "tax *= rp * rp; cut *= rp; tithe *= rp;" "$FIL"
echo finished >> $OUT
echo done > D:/PoB_work/c335tf_mutdone
