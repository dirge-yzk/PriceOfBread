"""(2209) c340cs 待ちの試験（PlayHarnessTests）の直しの確かめ。使い方：python -I -X utf8 mut_wait.py <線の木> <着手前の木> <使い捨ての木> <隔離ビルドの道> <出力の表>
直した試験を着手前の木と線の木で回し（どちらも緑）、線の木では突然変異 2 つで赤になる事を見る。"""
import re, subprocess, sys, os
SRC, OLD, MUT, ART, OUT = sys.argv[1:6]; TF = '/PriceOfBread.Tests.Ui/PlayHarnessTests.cs'; PH = '/PriceOfBread.Runner/PlayHarness.cs'
new = open(SRC + TF, 'rb').read()
RUNS = [('着手前の木・直した試験', '緑', OLD, None), ('線の木・直した試験', '緑', MUT, None),
        ('線の木・答えの決定から最後通牒の答えを抜く', '赤', MUT, (TF, '"!ultimatum 受諾" + (char)10 + "!callarms', '"!callarms')),
        ('線の木・待ちが立っていても進める（StepUntilWait の止めを外す）', '赤', MUT, (PH, '            if (BlockingWaits(world, sp, crisisSeen).Count > 0) break;', ''))]
rows = []
for name, want, tree, m in RUNS:
    open(tree + TF, 'wb').write(new); keep = None
    if m: keep = open(tree + m[0], 'rb').read(); assert keep.count(m[1].encode()) == 1, name; open(tree + m[0], 'wb').write(keep.replace(m[1].encode(), m[2].encode()))
    art = ART + '/' + os.path.basename(tree).split('_')[-1]
    try:
        r = subprocess.run(['dotnet', 'build', tree + '/PriceOfBread.Tests.Ui', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
        if r.returncode: rows.append((name, want, 'ビルド失敗', '')); print(r.stdout.decode('utf-8', 'replace')[-500:]); continue
        r = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests.Ui', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', 'FullyQualifiedName~時間を止める待ち_Runは'], capture_output=True)
    finally:
        if m: open(tree + m[0], 'wb').write(keep)
    o = r.stdout.decode('utf-8', 'replace'); t = ([l.strip() for l in o.splitlines() if '合計:' in l] or ['?'])[-1]; e = re.search(r'エラー メッセージ:\s*\n((?:.*\n){1,3})', o)
    rows.append((name, want, '赤' if '失敗 PriceOfBread' in o else '緑' if '合格:     1' in t else '？', (' '.join(e[1].split())[:200] + ' ｜ ' if e else '') + t)); print(rows[-1], flush=True)
with open(OUT, 'w', encoding='utf-8', newline='\n') as w:
    w.write('試験 PlayHarnessTests.時間を止める待ち_Runは待ちが立っていると進めず_答えの決定を適用してから進む\n回し\t予言\t見た\t一致\t文と件数\n')
    for r in rows: w.write('\t'.join([r[0], r[1], r[2], 'はい' if r[1] == r[2] else 'いいえ', r[3]]) + '\n')
