#!/bin/bash
while [ ! -f /home/user/ch/run_full.done ]; do sleep 15; done
TB=nation_s,stock_s,pxgoods_s,wars_s,warentry_s,warpair_s,lawstep_s,coupgate_s,cwend_s,cpeace_s,formation2_s,unifwar_s,popclose_s,cess_s,invade_s,rule_s,wexit_s,peaceva_s,rulepeace_s,warpolity_s
for s in 1 2 3; do for a in exb dis; do echo "$a $s 672 $TB"; done; done | xargs -P 3 -L 1 /home/user/ch/job.sh
echo ALLDONE > /home/user/ch/run_full2.done
