# (1704) c208mr 予言 P4 の読み手（腕の前の反証役の中②を受けて足した）。
# 使い方：python -I -X utf8 p4_cmp.py <基線の生> <腕の生>
#   基線＝mr を含まない木（この回は tp と fn を入れた木）の計器つきの生。腕 Z が〈判定: 恒等〉なら m1703 の keep_1703/base_ins でよい
#   （腕 Z が恒等でなければ、m1703 では P4 は読めない＝tp・fn の差と mr の差を分けられない＝記録の先頭にそう書く）。
# 比べ方：基線の全てのファイルを腕のファイルとバイトで比べる。facfloor2_s*.tsv だけは行ごとに、基線の列の数まで（腕の末の 3 列を落として）比べる。
#   facMergeZero・facMergeNew は基線に無い＝この台本では比べない（旗 0 の mr の腕が無いので読めない＝記録）。
import os
import sys


def lines(b):
    return b.split(b'\n')


def cut_row(row, k):
    cr = row.endswith(b'\r')
    body = row[:-1] if cr else row
    return b'\t'.join(body.split(b'\t')[:k]) + (b'\r' if cr else b'')


def main():
    base, arm = sys.argv[1], sys.argv[2]
    names = sorted(os.listdir(base))
    same, diff, miss, fac_rows = 0, [], [], 0
    for nm in names:
        pb, pa = os.path.join(base, nm), os.path.join(arm, nm)
        if not os.path.isfile(pb):
            continue
        if not os.path.isfile(pa):
            miss.append(nm)
            continue
        with open(pb, 'rb') as f:
            bb = f.read()
        with open(pa, 'rb') as f:
            ab = f.read()
        if nm.startswith('facfloor2_s') and nm.endswith('.tsv'):
            lb, la = lines(bb), lines(ab)
            ok = len(lb) == len(la)
            if ok:
                for rb, ra in zip(lb, la):
                    k = len((rb[:-1] if rb.endswith(b'\r') else rb).split(b'\t'))
                    if rb != cut_row(ra, k):
                        ok = False
                        break
                    fac_rows += 1
            (diff.append(nm) if not ok else None)
            same += ok
        elif bb == ab:
            same += 1
        else:
            diff.append(nm)
    extra = sorted(set(os.listdir(arm)) - set(names))
    print(f'(1704) P4 基線 {base}  腕 {arm}')
    print(f'  ファイル {len(names)}  一致 {same}  違い {len(diff)}  腕に無い {len(miss)}  腕だけに有る {len(extra)}  facfloor2_s の比べた行 {fac_rows:,}')
    for nm in diff[:20]:
        print(f'  違い: {nm}')
    for nm in miss[:20]:
        print(f'  腕に無い: {nm}')
    print('  P4 ' + ('当たり（全ての表の全ての行で一致・facfloor2_s は基線の列まで）' if not diff and not miss else '外れ（記録の先頭に書いて読む）'))


if __name__ == '__main__':
    main()
