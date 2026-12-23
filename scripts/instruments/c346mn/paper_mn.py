"""(2237) c346mn 紙の台本：門 G11 の手の数（エンジンを呼ばない）。使い方：python -I -X utf8 paper_mn.py
G1〜G3 の盤の手の数は scripts/instruments/c343mb/paper_mb.py（形〈新〉・着手前の木の形〈今〉）と同じ。ここは足した 2 つの盤だけ。
(a) 商人が増えて 1 人の稼ぎが薄まる盤：四半期の出＝0.03×人数×max(0, 1−x)・x＝商人の 1 人の稼ぎ÷(労働者の 1 人の稼ぎ×1.5)。労働者は 1 人 1。今月の売り上げは 400・先月の手取りの和は 20。
(b) 36 か月・荷 10・月の売りは前の荷の 0.8 倍（偶数の番号）と 1.6 倍（奇数の番号・0 から数える）＋0.5・元手 5。食の必要 n を先に食べる（min(n, S)）→売る→頭の返し min(D, S)→枠の内で買う。
   返し残した月＝頭の返しの後に借りが残る月。形：新／今（着手前）／枠 0（返し残せば 0）／上限なし（返し残しても）"""
INF = float('inf')
def exit_(earned, n, worker=1.0): return .03 * n * max(0.0, 1 - max(0.0, earned) / n / (1.5 * worker))
def months(form, need, N=36):
    S, D, prev, ate, load, left = 5.0, 0.0, 0.0, 0.0, 0.0, 0
    for i in range(N):
        e = min(need, max(0.0, S)); S -= e; ate += e; S += prev * (1.6 if i % 2 else .8) + .5
        back = min(D, max(0.0, S)); S -= back; D -= back; stuck = D > 1e-9; left += stuck
        frame = INF if not stuck or form == '上限なし' else {'新': back, '枠 0': 0.0, '今': S}[form]
        prev = min(10.0, frame); load += prev
        lend = (max(0.0, prev - S) if not stuck else 0.0) if form == '今' else prev   # 今：足りない分だけ借りる
        D += lend; S += lend - prev
    return ate / need / N, load, left
if __name__ == '__main__':
    print('(a) 四半期の出（人）')
    for n in (10, 20): print(f'  商人 {n} 人：新（先月の手取り 20）{exit_(20, n):.4f}・今の式（今月の売り上げ 400）{exit_(400, n):.4f}')
    print('(b) 充足・荷の計・返し残した月')
    for need in (3, 6):
        for f in ('新', '今', '枠 0', '上限なし'): a, b, c = months(f, need); print(f'  食の必要 {need}・{f}：{a:.4f}・{b:.1f}・{c}')
