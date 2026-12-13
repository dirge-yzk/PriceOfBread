#!/bin/bash
# 突然変異：M1 UnequalTreatyInForce の 1 行を戻す／M3 運河の門を常に真／M4 Megaprojects の名を注へ戻す。使い方：mut_bx.sh <出力>
cd D:/PoB_work/wt_c251bx || exit 1
OUT=$1; : > $OUT
run() { # 名 ファイル 前 後 filter
  python -I -X utf8 - "$2" "$3" "$4" <<'PY'
import sys
p,a,b=sys.argv[1:4]; s=open(p,'rb').read().decode('utf-8'); assert s.count(a)==1,a; open(p,'wb').write(s.replace(a,b).encode('utf-8'))
PY
  echo "== $1" >> $OUT
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c251bx_art --filter "$5" 2>&1 | grep -E "成功!|失敗!|error CS" | head -3 >> $OUT
  git checkout -q -- "$2"
}
run M1 PriceOfBread.SimCore/World.cs "    // 〔履歴 World.cs#4〕" "    internal bool UnequalTreatyInForce => false;
    // 〔履歴 World.cs#4〕" "FullyQualifiedName~RetiredNameRosterTests"
run M3 PriceOfBread.SimCore/CanalGate.cs "return r < 0 || Discovery.Known(w.Discovered, r);" "return true;" "FullyQualifiedName~TechLevelRemovalTests"
run M4 PriceOfBread.SimCore/CanalGate.cs "public static class CanalGate" "// Megaprojects
public static class CanalGate" "FullyQualifiedName~RetiredNameRosterTests"
echo done >> $OUT
