#!/usr/bin/env bash
# (1550) 合流の腕 Z（m1533/identz.sh の型・ident 段 2〔ry が計器の表 36 を消し、zp が migration_s・xmig_s の routeKm を書き換える＝全ての表〕・PRUNE は既定）。
#   木＝恒等と道具の線だけ（ry・zn・zj・zp と数の番人の取り直し）を合わせた使い捨ての木 D:/PoB_work/wt_m1550z（挙動の線 pd・lk・un は入っていない）。
#   判定は main（abace704e）の ident_check と ident.cfg＝ident.sh を D:/PoB_work/wt_m1550id（abace704e の detached の写し）から回す。
#   宣言：--tests-delta -127（ry -127・zn +1・zj +3・zp -4）・--removed-tables（ry の 36 表）・--rewritten-tables（zp の 2 表）・--saveleak・--ng。--grown-ok・--added-tables・--cost-allow は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1550_work/identz.mark bash scripts/instruments/m1550/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1550_work
export TEMP=D:/PoB_work/m1550z_tmp TMP=D:/PoB_work/m1550z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1550id || exit 2
RT=inpb_s,inpf_s,house_s,lawgate2_s,ivf_s,ed_s,cwmult_s,modsig_s,basisx_s,cornint_s,corncf_s,lordstat_s,landbase_s,landbasereg_s,landfix_s,prds_s,prdf_s,chem_s,chemgood_s,fb_s,wp_s,silverpar_s,poppref_s,dsc2_s,cpwd_s,cpworld_s,cpwdft_s,pfix_s,pjump_s,opium_s,site_s,metal_s,metalnat_s,burblock_s,pay_s,svc_s,svcbuy_s
WT=migration_s@scripts/instruments/c173zp/check_routekm.py,xmig_s@scripts/instruments/c173zp/check_routekm.py
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git -C D:/PoB_work/wt_m1550z rev-parse --short=9 HEAD) judge=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1550z $(date '+%F %T')" > D:/PoB_work/heavy_m1550z.run
bash scripts/instruments/ident/ident.sh run m1550z --tree D:/PoB_work/wt_m1550z --work D:/PoB_work/ident_m1550z --saveleak --ng --save 20261202 --stage2 --removed-tables "$RT" --rewritten-tables "$WT" --tests-delta ${TD:--127}
RC=$?
rm -f D:/PoB_work/heavy_m1550z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
