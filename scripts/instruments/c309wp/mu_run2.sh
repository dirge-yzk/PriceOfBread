# (2087) c309wp 追記2 の後の突然変異（盤 Q と組の名簿を足した形）。使い捨ての木＝c309wp の頭を detached で取った D:/PoB_work/c309wp_work/mainT2。
# 呼び方：bash scripts/instruments/c309wp/mu_run2.sh <コミット>  → D:/PoB_work/c309wp_work/t_m2*.{log,trx,done}・mu2.done
C=${1:?コミット}
W=D:/PoB_work/c309wp_work
S=D:/PoB_work/wt_c309wp/scripts/instruments/c309wp
M=$W/mainT2
rm -f $W/mu2.done
cd D:/PoB_work/wt_c309wp && git worktree add -q --detach $M $C
for mu in mu1 mu2 mu3 mu4; do
  cd $M && git checkout -q -- .
  python -I -X utf8 $S/mutate_wp.py $M $mu >> $W/mu2.log 2>&1
  bash $S/t.sh $M m2$mu
done
cd D:/PoB_work/wt_c309wp && git worktree remove --force $M
echo "done $(date +%T)" > $W/mu2.done
