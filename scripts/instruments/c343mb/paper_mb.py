"""(2222) c343mb 紙の台本：1 州の商人の手形の盤を手の式で回す（エンジンを呼ばない）。使い方：python -I -X utf8 paper_mb.py
月の順＝食べる（min(食, S)）→先月の荷を売る（×倍率）＋ほかの稼ぎ a →清算の頭で返す（min(D, S)）→枠の内で荷を買う→決済。S＝貯金・D＝借り。
形：今（着手前）／新／mu1 貯金を先に払う（枠は新）／mu2 返し残しでも上限なし／mu3 返し残しなら枠 0／mu4 貸す額を荷の 0.99 倍（払えない分は払わない）"""
INF = float('inf')
def run(form, want, mult, S, a, eat=3.0, D=0.0):
    prev = 0.0; H = []; ate = 0.0
    for d, m in zip(want, mult):
        e = min(eat, S); S -= e; ate += e; S += prev * m + a
        sold = (S, D); b = min(D, S); S -= b; D -= b
        frame = INF if D <= 1e-12 or form == 'mu2' else (0.0 if form in ('今', 'mu3') else b)
        buy = min(d, frame)
        if form in ('今', 'mu1'): lend = max(0.0, buy - S)
        else: lend = buy * (0.99 if form == 'mu4' else 1.0)
        S += lend; D += lend; S -= min(buy, S); prev = buy
        H.append(dict(食=e, 売った後=sold, 返し=b, 枠=frame, 荷=buy, S=S, D=D))
    return H, ate / eat / len(want)
FORMS = ('今', '新', 'mu1', 'mu2', 'mu3', 'mu4')
n = lambda x: f'{x:.6g}'
if __name__ == '__main__':
    print('盤 1（食 3・売値 1.4 倍・元手 16・荷 10→20→20。頭の月に 3 食べるので S 19 から始める）')
    for f in FORMS:
        H, _ = run(f, (10, 20, 20), (1.4,) * 3, 19.0, 0.0)
        print(' ', f, ' / '.join(f"食{n(h['食'])} 売った後 S{n(h['売った後'][0])} D{n(h['売った後'][1])} 荷{n(h['荷'])} 決済の後 S{n(h['S'])} D{n(h['D'])}" for h in H))
    print('盤 2（返し残し：S 4・D 10・食 0・欲しい荷は枠より大きい 100。次の月も売上 0・稼ぎ 3）')
    for f in FORMS:
        S, D, out = 4.0, 10.0, []
        for inc in (0.0, 3.0):
            S += inc; b = min(D, S); S -= b; D -= b
            fr = INF if D <= 1e-12 or f == 'mu2' else (0.0 if f in ('今', 'mu3') else b); buy = min(100.0, fr)
            lend = max(0.0, buy - S) if f in ('今', 'mu1') else buy * (0.99 if f == 'mu4' else 1.0)
            S += lend; D += lend; S -= min(buy, S); out.append(f'枠{n(fr)} 荷{n(buy)} S{n(S)} D{n(D)}')
        print(' ', f, ' / '.join(out))
    N = 36
    print('盤 3（36 か月・食 3・元手 5・ほかの稼ぎ 0.5）')
    for name, w, m in (('荷が 4 倍の月に大損（0.3 倍）', [10] * 4 + [40] + [10] * (N - 5), [1.4] * 5 + [.3] + [1.4] * (N - 6)), ('ずっと大損（0.6 倍）', [10] * N, [.6] * N)):
        print(' ', name)
        for f in FORMS:
            H, fill = run(f, w, m, 5.0, .5)
            print('   ', f, f'充足{fill:.4f} 荷の止まった月{sum(h["荷"] < 1e-9 for h in H)} 荷の計{sum(h["荷"] for h in H):.1f} 借りの山{max(h["D"] for h in H):.1f}')
