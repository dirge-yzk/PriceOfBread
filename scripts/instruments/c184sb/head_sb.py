# (1606) c184sb 頭の読み（腕なし）：fslot_s の生から席の増えを内訳に分け、〈席の傷み〉を入れた時の席÷層を一次で予言する。
# 呼び方：python -I -X utf8 head_sb.py <ins の道> <種の起点> <種の終わり> [B] [月の傷みの率]
# 読む表は fslot_s<種>.tsv だけ。エンジンの関数を呼ばない。全て記録（門にしない）。
#   P＝Σ builtUnits÷B（民間の建った束を席へ）・G＝ΔΣbuiltScale（国営の持分の増え＝完成−払い下げ＋接収ほか）・R＝ΔΣS−P−G（引退・解体・置きの残り）。
#   峰（1/10 の州の数）は 1785 年から数える（1783〜84 年は置きの前の取り分の単位が混ざる）。記録だけ（空洞化の止める線は人口＝an_h2.py）。
#   CF①＝州ごとに民間の席（S−BS の正の部分）の四半期の増えを、前の四半期までの在庫に (1−率)^月 を掛けて積む一次の写し（帰還なし＝産出・建設の量は旗 1 のまま）。
import sys, os, csv, statistics as st
d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
B = float(sys.argv[4]) if len(sys.argv) > 4 else 12.607374
DEP = float(sys.argv[5]) if len(sys.argv) > 5 else 0.003
REF = float(sys.argv[6]) if len(sys.argv) > 6 else 6.19637   # 束の参照の費用×(1＋工賃の率)＝κ×席の年の付加価値÷B（1.5×52.08÷12.607374）
YEARS = list(range(1790, 1950, 10)) + [1950]

def one(seed):
    p = os.path.join(d, 'fslot_s%d.tsv' % seed)
    snap = {}; cum = {}; last = {}; cf = {}; pk = {}; pka = {}
    P = 0.0; P2 = 0.0; last2 = {}; cf2 = {}
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            y = int(row[ix['year']]); reg = row[ix['region']]; nf = int(row[ix['nFactories']])
            sc = float(row[ix['scaleSum']]); bs = float(row[ix['builtScaleSum']]); ly = float(row[ix['factoryLayerSize']])
            bu = float(row[ix['builtUnits']]); mo = int(row[ix['months']])
            pv = max(0.0, sc - bs)
            if bu == bu: P += bu / B
            uc = float(row[ix['bundleCostMean']])
            if bu == bu and uc == uc and bu > 0: P2 += bu * uc / (REF * B)
            if reg in last:
                cf[reg] = cf[reg] * (1.0 - DEP) ** mo + (pv - last[reg])
            else:
                cf[reg] = pv
            last[reg] = pv
            cv = max(cf[reg], 0.0) + bs
            if nf > 0 and y >= 1785: pk[reg] = max(pk.get(reg, 0.0), cv); pka[reg] = max(pka.get(reg, 0.0), sc)
            snap.setdefault(y, {})[reg] = (nf, sc, bs, ly, cv, pk.get(reg, 0.0), pka.get(reg, 0.0))   # 峰はその時点までの峰
            cum[y] = (P, P2)
    out = {}
    for Y in YEARS:
        m = snap.get(Y)
        if not m: continue
        S = sum(v[1] for v in m.values() if v[0] > 0); BS = sum(v[2] for v in m.values() if v[0] > 0)
        L = sum(v[3] for v in m.values() if v[0] > 0); C = sum(v[4] for v in m.values() if v[0] > 0)
        n = sum(1 for v in m.values() if v[0] > 0)
        b = sum(1 for v in m.values() if v[0] > 0 and v[1] < v[3]); bc = sum(1 for v in m.values() if v[0] > 0 and v[4] < v[3])
        lw = sum(v[3] for v in m.values() if v[0] > 0 and v[4] < v[3])
        h10 = sum(1 for v in m.values() if v[0] > 0 and v[5] > 1.0 and v[4] < 0.1 * v[5]); h10L = sum(v[3] for v in m.values() if v[0] > 0 and v[5] > 1.0 and v[4] < 0.1 * v[5]); h10a = sum(1 for v in m.values() if v[0] > 0 and v[6] > 1.0 and v[1] < 0.1 * v[6])
        out[Y] = dict(h10L=h10L / L if L > 0 else float('nan'), h10=h10, h10a=h10a, shcf=BS / C if C > 0 else float('nan'), sh=BS / S if S > 0 else float('nan'), S=S, BS=BS, L=L, C=C, P=cum[Y][0], P2=cum[Y][1], bind=b / n, bindcf=bc / n, a1wcf=lw / L if L > 0 else float('nan'))
    out['_snap'] = snap
    return out

res = {s: one(s) for s in range(s0, s1 + 1)}
# R1（反証役の指摘 2・追記 3）：m1596 の定義＝州×10 年で席の終わり＜初め、工場の層（10 年の終わり）で重み付け。i＝4 で CF①、i＝1 で実の S。
def r1(s, a, z, i):
    A = res[s]['_snap'].get(a, {}); Z = res[s]['_snap'].get(z, {})
    num = 0.0; den = 0.0
    for reg, va in A.items():
        vz = Z.get(reg)
        if va[0] <= 0 or vz is None: continue
        den += vz[3]
        if vz[i] < va[i]: num += vz[3]
    return num / den if den > 0 else float('nan')
def band(v):
    v = [x for x in v if x == x]
    return '%.4g[%.4g〜%.4g]' % (st.median(v), min(v), max(v)) if v else 'nan'
print('# (1606) c184sb head_sb.py 生=%s 種=%d〜%d B=%.6f 傷み=%g/月' % (d, s0, s1, B, DEP))
print('期間\tΔΣS\tP（民間 built÷B）\tG（ΔΣBS 国営）\tR（残り）\tP÷ΔΣS\tΣ層の伸び比\t年末 ΣS÷Σ層\tCF① ΣS÷Σ層\tCF① 縛る州の割合\tCF① a1w\tCF② P2÷P（席＝built×実の束の費用÷(参照×B)）\t国営の席の割合（実）\tCF① 国営の席の割合\t席が峰の1/10未満の州（実）\tCF① 席が峰の1/10未満の州\tCF① その州の層÷Σ層\tR1 CF①（m1596 prereg :21・:35 の定義＝州×10 年で席の終わり＜初め・工場の層〔10 年の終わり〕の重み・初めに工場のある州）\tR1 実（m1605・同じ定義）')
prev = None
for Y in YEARS:
    if prev is not None:
        dS = [res[s][Y]['S'] - res[s][prev]['S'] for s in res]
        Pd = [res[s][Y]['P'] - res[s][prev]['P'] for s in res]
        G = [res[s][Y]['BS'] - res[s][prev]['BS'] for s in res]
        R = [a - b - c for a, b, c in zip(dS, Pd, G)]
        print('%d-%d\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s' % (prev, Y, band(dS), band(Pd), band(G), band(R),
              band([p / a if a else float('nan') for p, a in zip(Pd, dS)]), band([res[s][Y]['L'] / res[s][prev]['L'] for s in res]),
              band([res[s][Y]['S'] / res[s][Y]['L'] for s in res]), band([res[s][Y]['C'] / res[s][Y]['L'] for s in res]),
              band([res[s][Y]['bindcf'] for s in res]), band([res[s][Y]['a1wcf'] for s in res]),
              band([(res[s][Y]['P2'] - res[s][prev]['P2']) / (res[s][Y]['P'] - res[s][prev]['P']) if res[s][Y]['P'] > res[s][prev]['P'] else float('nan') for s in res]),
              band([res[s][Y]['sh'] for s in res]), band([res[s][Y]['shcf'] for s in res]), band([res[s][Y]['h10a'] for s in res]), band([res[s][Y]['h10'] for s in res]), band([res[s][Y]['h10L'] for s in res]), band([r1(s, prev, Y, 4) for s in res]), band([r1(s, prev, Y, 1) for s in res])))
    prev = Y
