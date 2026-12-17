#!/usr/bin/env python3
"""探り針の月の行（POB_PERU_PROBE）から、開幕の後の 3 か月ごとの行と主な列だけを抜く。使い方：probe_cut.py <probe.tsv>"""
import csv, sys
K = ['year', 'tick', 'nation', 'flDemand', 'flProduced', 'flPrice', 'flRation', 'flInputNeed', 'flTrickle', 'lbDemand', 'lbRation',
     'agOutput', 'agDesired', 'agInputFill', 'agOwnerClass', 'agOwnerSize', 'agOwnerRemBudget', 'agOwnerSavings', 'agReigOrder', 'agTrickleFillRate',
     'peasantK', 'workerK', 'bourgeoisK', 'engineerK', 'extOn', 'extAll']
rows = list(csv.DictReader(open(sys.argv[1], encoding='utf-8'), delimiter='\t'))
print('row\t' + '\t'.join(K))
for i, r in enumerate(rows):
    if i < 60 and i % 12: continue          # 開幕の前（暖機の 60 か月）は 12 か月ごと
    if i >= 60 and (i - 60) % 3: continue   # 開幕の後は 3 か月ごと
    print(str(i) + '\t' + '\t'.join(r[k] for k in K))
