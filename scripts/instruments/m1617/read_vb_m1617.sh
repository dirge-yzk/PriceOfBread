#!/usr/bin/env bash
# (1617) 合流の c186vb の記録の読み手（採否に使わない）：vb の事前登録 7 節の紙の台本（scripts/instruments/c186vb/head_read.py）と、
#   (1613) の記録の台本（gdpgrow・foodmet・statefac・s2 の鎖の能力÷産出）と、反証役 v2 の高・中の読み（m1617/aib_rgo.py・m1617/vb_extra.py）を、合わせた木の腕と基線の生に当てる。
#   使い方: bash read_vb_m1617.sh <腕の ins（D:/ か E:/ の形）> <基線の ins> <種の起点> <種の終わり> <出力フォルダ>
#   基線の生：種 1〜10＝D:/PoB_work/keep_1613/base_ins・種 11〜20＝E:/PoB_work/keep_1613/a11。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments; C=$S/c185s2
A=${1:?腕}; B=${2:?基線}; S0=${3:?起点}; S1=${4:?終わり}; O=${5:?出力}
mkdir -p "$O"
python -X utf8 -I $S/c186vb/head_read.py base="$B" arm="$A" $S0 $S1 > "$O/head_read.txt" 2>&1; echo "head_read rc=$?"
python -X utf8 -I $S/m1609/gdpgrow.py arm="$A" base="$B" $S0 $S1 > "$O/gdpgrow.txt" 2>&1; echo "gdpgrow rc=$?"
python -X utf8 -I $S/m1605/foodmet.py arm="$A" base="$B" $S0 $S1 > "$O/foodmet.txt" 2>&1; echo "foodmet rc=$?"
python -X utf8 -I $S/m1605/statefac.py arm="$A" base="$B" $S0 $S1 > "$O/statefac.txt" 2>&1; echo "statefac rc=$?"
python -X utf8 -I $S/m1617/aib_rgo.py base="$B" arm="$A" $S0 $S1 > "$O/aib_rgo.txt" 2>&1; echo "aib_rgo rc=$?"
python -X utf8 -I $S/m1617/vb_extra.py base="$B" arm="$A" $S0 $S1 > "$O/vb_extra.txt" 2>&1; echo "vb_extra rc=$?"
: > "$O/nation_chain.txt"
for s in $(seq $S0 $S1); do for n in プロイセン フランス イギリス ロシア 日本 清; do
  echo "#種 $s" >> "$O/nation_chain.txt"
  python -X utf8 -I $C/nation_chain.py "$B" "$A" $s $n 1791 1801 1811 1821 1831 1841 1851 1861 1871 1881 1891 1901 1911 1921 1931 1941 1951 >> "$O/nation_chain.txt" 2>&1
done; done; echo "chain rc=$?"
python -X utf8 -I $S/m1613/chain_sum.py "$O/nation_chain.txt" > "$O/chain_sum.txt" 2>&1; echo "chain_sum rc=$?"
echo VBREADDONE
