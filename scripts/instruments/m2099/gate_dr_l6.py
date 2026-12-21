# (2099) 合流が c312dr/gate_dr.py を写して 3 か所だけ替えた物（L6 の行・pcmax・jumps）。止める線の段 dr_gate_l6。ほかは元のまま（S2b の〈止める〉の字も同じ）。
# (2098) c312dr 塵の根の線の紙の台本（止める線の読み・合流が M にそのまま掛ける）。事前登録 measurements/m2098_20261220_prereg_dr.txt の 4.。
#   呼び方：python -I -X utf8 gate_dr.py <基線の生> <腕の生> <種の起点 1|11> [種の数 既定 10]
#   読む表：cpop_s<種>.tsv（POP×四半期の popK・savingsStart・savings）だけ。エンジンの関数は呼ばない。
#   止める線（設計 root1220_dust.md 2-4・結果を見る前に固定）：
#     S0 非有限：腕の savings（四半期の終わり）が数でない値か無限大の行が 1 つでもある（savingsStart の nan は計器が州の登録し直しの四半期に書く物＝0 と読む）。
#     S1 世界の和 1e10 倍：種ごとに四半期の POP の貯蓄の和 W_q。|W_{q-1}|>0 かつ |W_q| >= 1e10*|W_{q-1}|。
#     S2 ひとりあたり 1e10 倍：POP の鍵（国・州・添字）ごとに pc_q＝savings/popK。popK が前と今の四半期とも 1e-9 を越え、pc_{q-1}≠0 かつ |pc_q| >= 1e10*|pc_{q-1}|。
#        帯の層（頭数 1e-12 より上・1e-9 以下）は外す（設計 2-4）。前の四半期の |pc| が 1e-9 以下（塵の桁のひとりあたり）の行は外す
#        ＝腕の前に基線の生だけを見て足した床（基線どうしで床なしの数え 2632 件＝塵から常の桁へ戻る POP で、桁の暴走ではない）。床なしの数えは記録として並べる。
#        止めるのは前と今の四半期とも頭数 1e-6 を越える層だけ（腕の前に基線の生だけを見て分けた：床 1e-9 の後も基線で 135 件・全て頭数 1e-9〜1e-6 の
#        ほとんど空の層〔多くは商人の添字 9〕が州の売上を受けた四半期＝帯の直上の層＝分けた後も頭数 1e-6 超えで基線に 23 件〔10 種の和〕残る。
#        頭数 1e-9〜1e-6 の層の数えは記録として並べる）。
#        追記3（12-20 後半・腕の前・反証役の高を受けて・基線の生だけを見て直した）：〈腕の数＞基線の数〉で止める形はやめた（軌道を変える腕では別の引き＝
#        偶然で半々ほど鳴る・ヌル腕の幅を門にする形）。上の数えは全て記録へ下げる。止めるのは絶対の桁の線 S2b だけ：
#        S2b 跳ね（頭数が前と今の四半期とも 1e-9 を越え・pc_{q-1}≠0・|pc_q|>=1e10*|pc_{q-1}|＝設計 2-4 の文のまま）の後のひとりあたり |pc_q| が、
#        同じ種の基線の全ての行（頭数 1e-9 超え・全ての四半期）のひとりあたりの最大の 10 倍を越えた行が 1 つでもあれば止める（史実の桁の線と同じ 10 倍）。
#        基線どうしでは定義により 0（跳ねの後の値は基線の最大以下）。
#     S3 基線に無い負の残高：savings < -1e-12*max(1,|savingsStart|) の行（月の初めの値は表に無いので四半期の初めで代える）。
#        腕で当たった POP の鍵（種・国・州・添字）のうち、基線で 1 度も当たっていない鍵が 1 つでもあれば止める。
#   S1・S2 は基線の同じ数えも並べる（基線で既に当たるなら、腕の数が基線を越えた時だけを〈線が原因〉と読む＝事前登録 4. の ㉗）。
#   記録（止めない）：R6 帯の層の貯蓄の和÷世界の POP の貯蓄の和の、腕−基線（同じ種・同じ四半期）。1e-9 以上の四半期の数（設計 (n6) と同じ切り）。
import sys, math, os
L6 = 1e-6   # (2099) 合流の写し：S2b の跳ねと基線の最大を、前と今の四半期とも頭数 1e-6 を越える層だけで取る（反証役 v2 の中・事前登録 75 行目の止める層にそろえた・腕の前に基線だけを見て置いた）

def read(path):
    W = {}; band = {}; pc = {}; jumps = []; pcmax = 0.0; s2 = 0; s2raw = 0; s2near = 0; s0 = 0; neg = set(); nneg = 0; s2rows = []
    prevq = None
    with open(path, 'r', encoding='utf-8', newline='') as f:
        hdr = f.readline().rstrip('\r\n').split('\t')
        iq, ina, ir, ip, ik, iss, isv = (hdr.index(c) for c in ('quarter', 'nation', 'region', 'popIndex', 'popK', 'savingsStart', 'savings'))
        for line in f:
            c = line.rstrip('\r\n').split('\t')
            try:
                q = int(c[iq]); k = float(c[ik]); s0v = float(c[iss]); sv = float(c[isv])
            except (ValueError, IndexError):
                continue
            if not math.isfinite(sv):
                s0 += 1; continue
            if not math.isfinite(s0v): s0v = 0.0   # 四半期の途中で州が登録し直された行は savingsStart が nan（計器の書き方・基線にも 1 種あたり約 370 行）
            W[q] = W.get(q, 0.0) + sv
            if 1e-12 < k <= 1e-9: band[q] = band.get(q, 0.0) + sv
            key = (c[ina], c[ir], c[ip])
            if sv < -1e-12 * max(1.0, abs(s0v)):
                neg.add(key); nneg += 1
            if k > 1e-9:
                p = sv / k
                if k > L6 and abs(p) > pcmax: pcmax = abs(p)
                old = pc.get(key)
                if old is not None and old[0] == q - 1 and old[1] != 0 and abs(p) >= 1e10 * abs(old[1]):
                    s2raw += 1
                    if k > L6 and old[2] > L6: jumps.append((q, key, old[1], p))
                if old is not None and old[0] == q - 1 and abs(old[1]) > 1e-9 and abs(p) >= 1e10 * abs(old[1]):
                    if k > 1e-6 and old[2] > 1e-6:
                        s2 += 1
                        if len(s2rows) < 5: s2rows.append((q, key, old[1], p))
                    else: s2near += 1
                pc[key] = (q, p, k)
            else:
                pc.pop(key, None)
    s1 = 0; s1rows = []
    for q in sorted(W):
        if q - 1 in W and W[q - 1] != 0 and abs(W[q]) >= 1e10 * abs(W[q - 1]):
            s1 += 1; s1rows.append((q, W[q - 1], W[q]))
    share = {q: (band.get(q, 0.0) / W[q] if W[q] != 0 else 0.0) for q in W}
    return dict(s0=s0, s1=s1, s1rows=s1rows, s2=s2, s2raw=s2raw, s2near=s2near, s2rows=s2rows, jumps=jumps, pcmax=pcmax, neg=neg, nneg=nneg, share=share)

def main():
    sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    stop = []; tot = dict(s2bx=0, s0=0, s1a=0, s1b=0, s2a=0, s2b=0, nega=0, negb=0, newneg=0, r6=0, seeds=0)
    for s in range(sb, sb + n):
        pa, pb = os.path.join(arm, f'cpop_s{s}.tsv'), os.path.join(base, f'cpop_s{s}.tsv')
        if not (os.path.exists(pa) and os.path.exists(pb)):
            print(f'種 {s}: 表が無い（腕 {os.path.exists(pa)}・基線 {os.path.exists(pb)}）'); stop.append(f'種 {s} の表が無い'); continue
        A = read(pa); B = A if os.path.abspath(pa) == os.path.abspath(pb) else read(pb)
        newneg = A['neg'] - B['neg']
        over = [j for j in A['jumps'] if abs(j[3]) > 10 * B['pcmax']]
        r6 = sum(1 for q in A['share'] if q in B['share'] and A['share'][q] - B['share'][q] >= 1e-9)
        r6max = max([A['share'][q] - B['share'][q] for q in A['share'] if q in B['share']] or [0.0])
        print(f"種 {s}: S0 {A['s0']} / S1 腕 {A['s1']} 基線 {B['s1']} / S2 腕 {A['s2']} 基線 {B['s2']}（記録：頭数 1e-9〜1e-6 の層 腕 {A['s2near']} 基線 {B['s2near']}・前の値の床なし 腕 {A['s2raw']} 基線 {B['s2raw']}）/ S3 負の行 腕 {A['nneg']} 基線 {B['nneg']} 基線に無い鍵 {len(newneg)} / R6 差≥1e-9 の四半期 {r6} 差の最大 {r6max:.3e}")
        print(f"   S2b（止める線）跳ねの後に基線の最大の 10 倍を越えた行 {len(over)}（跳ね 腕 {len(A['jumps'])}・基線のひとりあたりの最大 {B['pcmax']:.6g}・腕の跳ねの後の最大 {max([abs(j[3]) for j in A['jumps']] or [0.0]):.6g}）")
        for j in over[:3]: print(f'   S2b 腕 q{j[0]} {j[1]} {j[2]:.6g} -> {j[3]:.6g}')
        tot['s2bx'] += len(over)
        for row in A['s1rows'][:3]: print(f'   S1 腕 q{row[0]} {row[1]:.6g} -> {row[2]:.6g}')
        for row in A['s2rows'][:3]: print(f'   S2（記録）腕 q{row[0]} {row[1]} {row[2]:.6g} -> {row[3]:.6g}')
        for key in sorted(newneg)[:3]: print(f'   S3 基線に無い鍵 {key}')
        tot['seeds'] += 1; tot['s0'] += A['s0']; tot['s1a'] += A['s1']; tot['s1b'] += B['s1']; tot['s2a'] += A['s2']; tot['s2b'] += B['s2']
        tot['nega'] += A['nneg']; tot['negb'] += B['nneg']; tot['newneg'] += len(newneg); tot['r6'] += r6
    if tot['s0'] > 0: stop.append('S0 非有限')
    if tot['s1a'] > tot['s1b']: stop.append('S1 世界の和 1e10 倍（腕＞基線）')
    if tot['s2bx'] > 0: stop.append('S2b ひとりあたりの跳ねが基線の最大の 10 倍を越えた')
    if tot['newneg'] > 0: stop.append('S3 基線に無い負の残高')
    print(f"和（{tot['seeds']} 種）: S0 {tot['s0']} / S1 腕 {tot['s1a']} 基線 {tot['s1b']} / S2b 越えた行 {tot['s2bx']}（記録：S2 腕 {tot['s2a']} 基線 {tot['s2b']}）/ S3 腕 {tot['nega']} 基線 {tot['negb']} 基線に無い鍵 {tot['newneg']} / R6（記録）{tot['r6']}")
    print('判定: ' + ('止める ' + '・'.join(stop) if stop else '止める線に当たらない'))
    print('記録: R6 が 1 以上なら作者へ返す（設計 5. の 1・止めない）')

if __name__ == '__main__':
    main()
