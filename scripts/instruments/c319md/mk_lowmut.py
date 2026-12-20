# (2124) c319md 使い捨て：紙の突然変異 μ6・μ7 を基線の生から作る（事前登録 §14 の門 (a) の桁の線を確かめる）。
# 止まった医薬品の既定の作り手を全て届いた比 1・output 0 にし（P1＝0・作った量は変えない）、sinkgood の医薬品の止まった行を外し（P2＝0）、能力の行は残す（(b)＝1）。
# そのうえで医薬品の output を倍率 k 倍にする（μ6 k＝0.05＝桁の線で赤の予言・μ7 k＝0.5＝主の道で緑・帯の道の ≥0.7 だけなら赤）。
# 呼び方：python -I -X utf8 mk_lowmut.py <基線の生> <出力> <k>
import sys, os
src, dst, k = sys.argv[1], sys.argv[2], float(sys.argv[3])
os.makedirs(dst, exist_ok=True)
for s in range(1, 11):
    with open(os.path.join(src, f'prodcap_s{s}.tsv'), 'rb') as f, open(os.path.join(dst, f'prodcap_s{s}.tsv'), 'wb') as g:
        h = f.readline(); g.write(h); hd = h.decode().rstrip('\n').split('\t'); ix = {n: i for i, n in enumerate(hd)}
        for ln in f:
            if '医薬品'.encode() in ln:
                c = ln.decode('utf-8').rstrip('\n').split('\t')
                if c[ix['good']] == '医薬品':
                    if c[ix['recipe']] == '(既定)' and float(c[ix['capacity']]) > 0 and float(c[ix['lastInputFill']]) < 0.05: c[ix['lastInputFill']] = '1'; c[ix['output']] = '0'   # 作った量は元のまま 0 に保つ＝作った量の比がちょうど k
                    c[ix['output']] = repr(float(c[ix['output']]) * k)
                    ln = ('\t'.join(c) + '\n').encode('utf-8')
            g.write(ln)
for s in range(1, 4):
    with open(os.path.join(src, f'sinkgood_s{s}.tsv'), 'rb') as f, open(os.path.join(dst, f'sinkgood_s{s}.tsv'), 'wb') as g:
        h = f.readline(); g.write(h); hd = h.decode().rstrip('\n').split('\t'); ix = {n: i for i, n in enumerate(hd)}
        for ln in f:
            if '医薬品'.encode() in ln:
                c = ln.decode('utf-8').rstrip('\n').split('\t')
                if c[ix['good']] == '医薬品' and float(c[ix['lastInputFill']]) < 0.05: continue
            g.write(ln)
