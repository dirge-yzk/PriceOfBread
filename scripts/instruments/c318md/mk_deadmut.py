# 使い捨て：倒産の突然変異（止まった医薬品の既定の作り手を能力 0＝倒産にして sinkgood から外す）を基線の生から作る
import sys, os
src, dst = sys.argv[1], sys.argv[2]
for s in range(1, 11):
    with open(os.path.join(src, f'prodcap_s{s}.tsv'), 'rb') as f, open(os.path.join(dst, f'prodcap_s{s}.tsv'), 'wb') as g:
        h = f.readline(); g.write(h); hd = h.decode().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(hd)}
        for ln in f:
            c = ln.decode('utf-8').rstrip('\n').split('\t')
            if c[ix['good']] == '医薬品' and c[ix['recipe']] == '(既定)' and float(c[ix['capacity']]) > 0 and float(c[ix['lastInputFill']]) < 0.05:
                c[ix['capacity']] = '0'; ln = ('\t'.join(c) + '\n').encode('utf-8')
            g.write(ln)
for s in range(1, 4):
    with open(os.path.join(src, f'sinkgood_s{s}.tsv'), 'rb') as f, open(os.path.join(dst, f'sinkgood_s{s}.tsv'), 'wb') as g:
        h = f.readline(); g.write(h); hd = h.decode().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(hd)}
        for ln in f:
            if '医薬品'.encode() in ln:
                c = ln.decode('utf-8').rstrip('\n').split('\t')
                if c[ix['good']] == '医薬品' and float(c[ix['lastInputFill']]) < 0.05: continue
            g.write(ln)
