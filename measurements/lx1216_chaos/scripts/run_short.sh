#!/bin/bash
for s in 1 2 3; do for a in base pas ffs ies; do echo "${a}_short $s 12"; done; done | xargs -P 1 -L 1 /home/user/ch/job.sh
echo ALLDONE > /home/user/ch/run_short.done
