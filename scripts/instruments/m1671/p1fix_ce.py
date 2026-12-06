# (1671) 合流：線 c199ce の紙 paper_ce.py の P1 の読み直し（反証役 v2 の中〈P1 は新しく崩壊の項で終わる戦争の最後の行も数える〉への合流の読み・記録）。
#   呼び方：python -X utf8 -I p1fix_ce.py <生> <種 1-10 か 11-20>
#   戦争の同定は paper_ce.wexit_wars をそのまま使う（線の台本の字は変えない）。
#   P1′＝崩壊の側がいて旧の規則では終わらない行のうち、同じ戦争に次の行がある物（k < n−1）＝旗 1 の腕の予言 0。
#   E＝最後の行が〈崩壊の側がいて旧の規則では終わらない〉戦争（＝旗 1 で新しく崩壊の項で終わった戦争）の本数・そのうち内戦の本数。
#   内戦の内訳は wexit_s の oldCollapseAFlag・oldCollapseBFlag（どちらの側が崩壊していたか）を最後の行の seq で引く。
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c199ce'))
import paper_ce as P

def main():
    d = sys.argv[1]; seeds = P.seeds_of(sys.argv[2])
    p1 = p1raw = e = ec = 0; ca = cb = cab = 0; per = []
    for sd in seeds:
        wars, _ = P.wexit_wars(d, sd)
        s1 = s1raw = se = 0
        for w in wars:
            rs = w['rows']; n = len(rs)
            for k, r in enumerate(rs):
                if r['col'] and not r['old']:
                    s1raw += 1
                    if k < n - 1: s1 += 1
        per.append((sd, s1, s1raw))
        p1 += s1; p1raw += s1raw
    # 新しく終わった戦争と内戦の内訳（最後の行が続いて無い物＝走りの終わりまで続いた戦争は除く）
    for sd in seeds:
        wars, maxm = P.wexit_wars(d, sd)
        h, rows = P.read_tsv(os.path.join(d, f'wexit_s{sd}.tsv')); ix = {x: i for i, x in enumerate(h)}
        byk = {}
        for r in rows:
            byk.setdefault((r[ix['powerIdA']], r[ix['powerIdB']], int(r[ix['month']])), r)
        for w in wars:
            last = w['rows'][-1]
            if not (last['col'] and not last['old']): continue
            if w['m'][-1] >= maxm: continue   # 走りの終わりの月まで続いた＝終わったとは読めない
            e += 1
            if w['civil']:
                ec += 1
                r = byk[(w['key'][0], w['key'][1], w['m'][-1])]
                a = r[ix['oldCollapseAFlag']] == '1'; b = r[ix['oldCollapseBFlag']] == '1'
                if a and b: cab += 1
                elif a: ca += 1
                else: cb += 1
    print(f'# p1fix_ce d={d} seeds={sys.argv[2]}')
    print(f'P1（線の台本の数え＝最後の行も含む） {p1raw}')
    print(f"P1′（次の行がある物だけ・旗 1 の予言 0） {p1}：" + ('合う' if p1 == 0 else '外れ'))
    print(f'E 新しく崩壊の項で終わった戦争（最後の行が崩壊・旧では終わらない） {e}・内戦 {ec}（A 側だけ崩壊 {ca}・B 側だけ崩壊 {cb}・両側 {cab}）')
    print('種ごと（P1′／P1）：' + ' '.join(f's{a}={b}/{c}' for a, b, c in per))

if __name__ == '__main__':
    main()
