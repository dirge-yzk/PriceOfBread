#!/usr/bin/env bash
# (1613) 合流の s2 の記録の読み手（採否に使わない）：s2 の事前登録 §6 の台本（scripts/instruments/c185s2/）と記録の台本を、合わせた木の腕と基線の生に当てる。
#   使い方: bash read_s2_m1613.sh <腕の ins（D:/ か E:/ の形）> <基線の ins> <種の起点> <種の終わり> <出力フォルダ>
#   基線の生：種 1〜10＝E:/PoB_work/keep_1609/base_ins・種 11〜20＝D:/PoB_work/keep_1609/a11。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments; C=$S/c185s2
A=${1:?腕}; B=${2:?基線}; S0=${3:?起点}; S1=${4:?終わり}; O=${5:?出力}
mkdir -p "$O"
Y="1790 1810 1830 1850 1870 1890 1910 1930 1950"
python -X utf8 -I $C/s2_read.py "$B" "$A" $Y > "$O/s2_read.txt" 2>&1; echo "s2_read rc=$?"
python -X utf8 -I $C/r_by_nation.py "$A" $Y > "$O/r_by_nation_arm.txt" 2>&1; echo "r_arm rc=$?"
python -X utf8 -I $C/r_by_nation.py "$B" $Y > "$O/r_by_nation_base.txt" 2>&1; echo "r_base rc=$?"
python -X utf8 -I $C/slot_share.py "$A" $S0 $S1 > "$O/slot_share_arm.txt" 2>&1; echo "slot_arm rc=$?"
python -X utf8 -I $C/slot_share.py "$B" $S0 $S1 > "$O/slot_share_base.txt" 2>&1; echo "slot_base rc=$?"
python -X utf8 -I $S/c183fs/paper_fs.py arm "$A" $S0 $S1 > "$O/paper_arm.txt" 2>&1; echo "paper rc=$?"
python -X utf8 -I $S/m1609/gdpgrow.py arm="$A" base="$B" $S0 $S1 > "$O/gdpgrow.txt" 2>&1; echo "gdpgrow rc=$?"
python -X utf8 -I $S/m1605/foodmet.py arm="$A" base="$B" $S0 $S1 > "$O/foodmet.txt" 2>&1; echo "foodmet rc=$?"
python -X utf8 -I $S/m1605/statefac.py arm="$A" base="$B" $S0 $S1 > "$O/statefac.txt" 2>&1; echo "statefac rc=$?"
seeds=$(seq $S0 $S1)
python -X utf8 -I $C/place_ratio.py --pair "$B" "$A" $seeds > "$O/place_ratio_pair.txt" 2>&1; echo "place rc=$?"
: > "$O/nation_chain.txt"
for s in $seeds; do for n in プロイセン フランス イギリス ロシア 日本 清; do
  echo "#種 $s" >> "$O/nation_chain.txt"
  python -X utf8 -I $C/nation_chain.py "$B" "$A" $s $n 1791 1801 1811 1821 1831 1841 1851 1861 1871 1881 1891 1901 1911 1921 1931 1941 1951 >> "$O/nation_chain.txt" 2>&1
done; done; echo "chain rc=$?"
echo S2READDONE
