#!/bin/bash
for s in 1 2 3; do for code in base g831 g1040 g1965; do for cf in 0 ffs pas; do echo "$code $cf $s 40"; done; done; done | xargs -P 3 -L 1 /home/user/ch2/scripts/job2.sh
echo ALLDONE > /home/user/ch2/run_all.done
