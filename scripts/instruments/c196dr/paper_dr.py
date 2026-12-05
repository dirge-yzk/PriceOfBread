# (1654) c196dr 紙の台本：割譲・併合・返還・植民の直後に州の解禁の表（Region.Discovered）を受け手の配列へ向け直す線の読み手。
# 使い方：python -I -X utf8 scripts/instruments/c196dr/paper_dr.py <基線の生 ins> <腕の生 ins> <種の起点> <種の数>
#   M  ：<基線>＝D:/PoB_work/keep_1653/base_ins・種 1 10
#   S11：<基線>＝E:/PoB_work/keep_1653/a11・種 11 10
# 読む表：discstale_s（この線の計器・発見の判定の段の頭で数える）・cederule_s（州の移り＝how 列）・disc_s（E 行＝解禁の出来事）。
# 判定 [W]（狙いどおり働いたか・事前登録 [8]）：腕の全ての種で discstale_s があり（Q 行が 1 本以上）、
#   Q 行の staleNations の延べが 0 かつ staleRegions の和が 0 かつ nullRegions の延べが 0 なら〈通る〉（nullRegions は追記 [19] で門に足した＝植民の口の世界での確かめ）。
#   表の無い種が 1 つでもあれば〈判定できない＝通らない〉。
# 記録だけ：deadRegions（返還は判定の段の後に走り月の決算が先に向け直す＝旗 0 でも 0・弁別しない）・州の移りの件数（上界）・解禁の出来事の件数。
import csv, os, sys


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, 'r', encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        head = next(rd, None)
        if head is None:
            return []
        return [dict(zip(head, r)) for r in rd]


def num(x):
    try:
        return float(x)
    except (TypeError, ValueError):
        return float('nan')


def stale(dirp, s):
    rs = rows(os.path.join(dirp, f'discstale_s{s}.tsv'))
    if rs is None:
        return None
    q = [r for r in rs if r.get('kind') == 'Q']
    sn = [num(r.get('staleNations')) for r in q]
    sr = [num(r.get('staleRegions')) for r in q]
    dr = [num(r.get('deadRegions')) for r in q]
    nr = [num(r.get('nullRegions')) for r in q]
    yrs = [int(num(r.get('year'))) for r in q if num(r.get('staleNations')) > 0]
    return dict(calls=len(q), nationsSum=sum(sn), quartersMarked=sum(1 for v in sn if v > 0), maxNations=max(sn) if sn else 0,
                regionsSum=sum(sr), deadSum=sum(dr), nullSum=sum(nr), nullCalls=sum(1 for v in nr if v > 0), nullLast=nr[-1] if nr else float('nan'),
                years=(min(yrs), max(yrs)) if yrs else None, rRows=sum(1 for r in rs if r.get('kind') == 'R'))


def moves(dirp, s):
    rs = rows(os.path.join(dirp, f'cederule_s{s}.tsv'))
    if rs is None:
        return None
    c = {}
    for r in rs:
        c[r.get('how', '?')] = c.get(r.get('how', '?'), 0) + 1
    return c


def discE(dirp, s):
    rs = rows(os.path.join(dirp, f'disc_s{s}.tsv'))
    if rs is None:
        return None
    return sum(1 for r in rs if r.get('kind') == 'E')


def main():
    sys.stdout.reconfigure(newline='\n')   # 出力を LF で書く（Windows の文字モードの CRLF にしない）
    if len(sys.argv) < 5:
        print(__doc__ or 'paper_dr.py <基線> <腕> <種の起点> <種の数>')
        sys.exit(2)
    base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    seeds = list(range(s0, s0 + n))
    print(f'paper_dr 基線={base} 腕={arm} 種={s0}..{s0 + n - 1}')
    print('[1] 州の移り（cederule_s の how）＝向け直しの口を通る件数の上界（Ceded と Returned は Territory.Adopt・Seceded は建国の向け）')
    for tag, d in (('基線', base), ('腕', arm)):
        tot = {}
        miss = 0
        for s in seeds:
            m = moves(d, s)
            if m is None:
                miss += 1
                continue
            for k, v in m.items():
                tot[k] = tot.get(k, 0) + v
        print(f'  {tag}: ' + '・'.join(f'{k} {tot[k]}' for k in sorted(tot)) + (f'（表の無い種 {miss}）' if miss else ''))
    print('[2] discstale_s（発見の判定の段の頭・Q 行）＝種ごとの 印の国の延べ・印のあった呼び・1 呼びの最大・他国の配列を指す州の延べ・消えた国の配列を指す州の延べ・R 行・印の年')
    res = {}
    for tag, d in (('基線', base), ('腕', arm)):
        res[tag] = []
        for s in seeds:
            st = stale(d, s)
            res[tag].append(st)
            if st is None:
                print(f'  {tag} 種{s}: 表なし')
            else:
                yr = f"{st['years'][0]}〜{st['years'][1]}" if st['years'] else '-'
                print(f"  {tag} 種{s}: 呼び {st['calls']}・延べ {st['nationsSum']:.0f}・印の呼び {st['quartersMarked']}・最大 {st['maxNations']:.0f}・州 {st['regionsSum']:.0f}・消えた国 {st['deadSum']:.0f}・null {st['nullSum']:.0f}（呼び {st['nullCalls']}）・R {st['rRows']}・年 {yr}")
    print('[3] 解禁の出来事（disc_s の E 行）の件数＝記録')
    for tag, d in (('基線', base), ('腕', arm)):
        v = [discE(d, s) for s in seeds]
        print(f'  {tag}: ' + ' '.join('-' if x is None else str(x) for x in v) + f'（和 {sum(x for x in v if x is not None)}）')
    a = res['腕']
    if any(x is None or x['calls'] == 0 for x in a):
        verdict = '判定できない（腕に discstale_s の Q 行が無い種がある）＝通らない'
    else:
        ns = sum(x['nationsSum'] for x in a)
        rg = sum(x['regionsSum'] for x in a)
        nl = sum(x['nullSum'] for x in a)
        verdict = ('通る' if ns == 0 and rg == 0 and nl == 0 else '通らない') + f'（印の国の延べ {ns:.0f}・他国の配列を指す州の延べ {rg:.0f}・表が null の州の延べ {nl:.0f}）'
    print(f'[W 判定] 腕の印 0：{verdict}')


if __name__ == '__main__':
    main()
