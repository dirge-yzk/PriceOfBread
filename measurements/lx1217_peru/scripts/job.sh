#!/bin/bash
# job.sh TREE SEED QUARTERS [NATIONS]  … TREE＝/home/user/wt/<木> の組み上げで回す
tree=$1; s=$2; q=$3; nat=${4:-スペイン,ポルトガル}; d=/home/user/pe/runs/$tree/s$s
rm -rf $d; mkdir -p $d
export POB_PERU_PROBE=$d/probe.tsv POB_INSTRUMENTS=$d/ins POB_INSTRUMENTS_NATIONS=$nat
cd /home/user/wt/$tree/PriceOfBread.Runner
t0=$(date +%s)
dotnet run -c Release --no-build -- selfplay-batch 1 - 0 $s $q > $d/rep.txt 2> $d/err.txt
echo "exit=$? sec=$(( $(date +%s)-t0 ))" > $d/done.txt
