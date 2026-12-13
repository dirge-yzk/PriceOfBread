#!/bin/bash
cd D:/PoB_work/wt_c249pt
out=D:/PoB_work/c249pt_work/mut_out.txt; : > $out
run(){ # name file anchor insert
  python -I -X utf8 - "$2" "$3" "$4" <<'PY'
import sys
p,anchor,ins=sys.argv[1:4]
s=open(p,'rb').read().decode('utf-8'); assert anchor in s
s=s.replace(anchor,anchor+ins,1); open(p,'wb').write(s.encode('utf-8'))
PY
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c249pt_art_m --filter "FullyQualifiedName~PatentTechCalcRemoved|FullyQualifiedName~RetiredNameRosterTests|FullyQualifiedName~TechLevelRemovalTests" > D:/PoB_work/c249pt_work/mut_$1.log 2>&1
  echo "== $1: $(grep -E '合格:|エラー|error CS' D:/PoB_work/c249pt_work/mut_$1.log | head -3 | tr '\n' ' ')" >> $out
  grep -E "^\s*失敗 " D:/PoB_work/c249pt_work/mut_$1.log | cut -c1-120 >> $out
  git checkout -- "$2"
}
run M1_World_TechLevel_back PriceOfBread.SimCore/World.cs "    public double Freedom { get; internal set; }
" "    public double TechLevel { get; internal set; }
"
run M2_Coef_PatentInnovationBonus_back PriceOfBread.SimCore/Coefficients.cs "    public double EliteForFullTech = 0.5;" "
    public double PatentInnovationBonus = 1.5;"
run M3_Catalog_patent_row_back PriceOfBread.SimCore/Catalog.cs '        new("加硫ゴム", RubberId, "", DiscoveryField.Product, 1830, Replaces: LeatherId),
' '        new("特許", NoGood, "", DiscoveryField.Institution, 1780),
'
echo MUTDONE >> $out
