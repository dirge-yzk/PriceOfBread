# (1463) c158fe μ3 の読み：formation2_s<種>.tsv を基準の生とバイトで比べ、行の数と、腕にだけ在る行の国×規則を数える。
#   python cmp_mu3.py <腕の ins> <基準の ins> <種の数>
import sys, collections
A, B, N = sys.argv[1], sys.argv[2], int(sys.argv[3])
for s in range(1, N + 1):
    a = open(f'{A}/formation2_s{s}.tsv', 'rb').read(); b = open(f'{B}/formation2_s{s}.tsv', 'rb').read()
    la, lb = a.split(b'\n'), b.split(b'\n')
    hdr = la[0].decode('utf-8-sig').split('\t')
    extra = collections.Counter(la) - collections.Counter(lb); lost = collections.Counter(lb) - collections.Counter(la)
    def key(l):
        f = l.decode('utf-8').split('\t'); d = dict(zip(hdr, f)); return (d.get('nation', f[1] if len(f) > 1 else ''), d.get('rule', f[2] if len(f) > 2 else ''))
    ek = collections.Counter(key(l) for l in extra.elements() if l)
    print(f'種 {s}\t一致 {a == b}\t腕 {len(la)} 行・基準 {len(lb)} 行\t腕だけ {sum(extra.values())}・基準だけ {sum(lost.values())}\t' + '・'.join(f'{n}×{r} {c}' for (n, r), c in ek.most_common(4)))
print('列：' + ','.join(hdr[:8]))
