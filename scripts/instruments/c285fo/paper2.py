# (1985) c285fo 紙の台本 2（記録だけ・採否に使わない）：腕の前の反証役の指摘（平均と限界）に答える観測量。
# 呼び方：python -I -X utf8 paper2.py <基線の生> <腕の生 または -> <種の起点> <種の終わり>
# 生の prodcap_s<種>.tsv（年に数回の作り手ごとの行）から、埋まり fill＝min(産出÷能力,1) の不足を
#   投入の部分（lastInputFill）と採算の部分（profitFactor）に分けて数える。
# 席の道＝isRgo 0（class F）・器の外＝isRgo 1。重みは能力（capacity）。
# 数える物：
#   A 席の道で lastInputFill＜1 の能力の割合・＜0.9 の割合
#   B 席の道で fill＜1 の不足 −ln(fill) のうち、投入の部分 −ln(lastInputFill) の占める割合（能力の重み）
#   C 器の外で採算が正（profitFactor＞0）の個体のうち lastInputFill＜1 の能力の割合
#   D 席の道の能力で重みを付けた lastInputFill の平均（腕と基線の比べ＝投入に飢えた席へ棟が寄ったかの目安）
import sys, os, math

def read_rows(path):
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t'); ix = {n: i for i, n in enumerate(h)}
    for ln in lines[1:]:
        c = ln.split('\t')
        if len(c) < len(h): continue
        yield c, ix

def fnum(x):
    try:
        v = float(x)
        return v if math.isfinite(v) else None
    except ValueError:
        return None

def count(d, s0, s1):
    acc = dict(capF=0.0, capF_in1=0.0, capF_in09=0.0, defTot=0.0, defIn=0.0, capR=0.0, capR_in1=0.0, inW=0.0, rows=0, seeds=0)
    for s in range(s0, s1 + 1):
        p = os.path.join(d, 'prodcap_s%d.tsv' % s)
        if not os.path.exists(p):
            print('欠け', p); continue
        acc['seeds'] += 1
        for c, ix in read_rows(p):
            cap = fnum(c[ix['capacity']]); out = fnum(c[ix['output']]); lif = fnum(c[ix['lastInputFill']]); pf = fnum(c[ix['profitFactor']])
            if cap is None or out is None or lif is None or pf is None or cap <= 0: continue
            acc['rows'] += 1
            if c[ix['isRgo']] == '0':
                acc['capF'] += cap; acc['inW'] += cap * lif
                if lif < 1: acc['capF_in1'] += cap
                if lif < 0.9: acc['capF_in09'] += cap
                fill = min(out / cap, 1.0)
                if 0 < fill < 1:
                    dt = -math.log(fill); di = -math.log(min(max(lif, 1e-12), 1.0))
                    acc['defTot'] += cap * dt; acc['defIn'] += cap * min(di, dt)
            else:
                if pf > 0:
                    acc['capR'] += cap
                    if lif < 1: acc['capR_in1'] += cap
    return acc

def show(tag, a):
    f = lambda x, y: (x / y) if y > 0 else float('nan')
    print('%s 種 %d・行 %d' % (tag, a['seeds'], a['rows']))
    print('  A 席の道 lastInputFill<1 の能力の割合 %.3f・<0.9 の割合 %.3f' % (f(a['capF_in1'], a['capF']), f(a['capF_in09'], a['capF'])))
    print('  B 席の道 埋まりの不足のうち投入の部分の割合（-ln の能力の重み）%.3f' % f(a['defIn'], a['defTot']))
    print('  C 器の外（採算が正）lastInputFill<1 の能力の割合 %.3f' % f(a['capR_in1'], a['capR']))
    print('  D 席の道 lastInputFill の能力の重みの平均 %.4f' % f(a['inW'], a['capF']))
    return a

if __name__ == '__main__':
    base, arm, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    b = show('基線 ' + base, count(base, s0, s1))
    if arm != '-':
        a = show('腕 ' + arm, count(arm, s0, s1))
        if b['capF'] > 0 and a['capF'] > 0:
            print('  D の腕÷基線 %.4f' % ((a['inW'] / a['capF']) / (b['inW'] / b['capF'])))
