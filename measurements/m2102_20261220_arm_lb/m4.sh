# (2102) c314lb 線の腕：盤 4 の m4.sh の写し（W だけ替えた）。使い方：bash m4.sh <腕> <木>  素の 5 種 524 四半期 → 数えの差分（B4Probe）を当てて同じ走り（prodguard_s つき）→ 差分を戻す。
A=$1; T=$2; W=D:/PoB_work/c314lb_work/arm; M=$W/m_$A; mkdir -p $M/probe $M/ins
rm -f $M/done.txt
cd $T
POB_FIDELITY_BASELINE=$M/fb_plain.tsv SEEDS=5 bash measure.sh $M/b5.txt selfplay-batch 5 - 0 1 524 > $M/log_plain.txt 2>&1; r1=$?
python -I -X utf8 $W/probe/apply_probe4.py $T > $M/log_apply.txt 2>&1
POB_FIDELITY_BASELINE=$M/fb_probe.tsv POB_B4PROBE_OUT=$M/probe/b4 POB_INSTRUMENTS=$M/ins POB_INSTRUMENTS_TABLES=prodguard_s SEEDS=5 bash measure.sh $M/b5p.txt selfplay-batch 5 - 0 1 524 > $M/log_probe.txt 2>&1; r2=$?
git checkout -- PriceOfBread.SimCore/EconomyStep.cs PriceOfBread.SimCore/SelfPlay.cs; rm -f PriceOfBread.SimCore/B4Probe.cs
echo "plain=$r1 probe=$r2 $(date '+%T') $(git status --short | wc -l)" > $M/done.txt
