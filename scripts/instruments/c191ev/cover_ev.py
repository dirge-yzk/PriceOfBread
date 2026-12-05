# (1635) c191ev：記録の全行を型の表の文（印を .*? にした正規表現）に当て、型ごとの行の数を数える（使い捨ての突き合わせの被覆の記録）。
import re, sys
root, logs = sys.argv[1], sys.argv[2:]
src = open(root + '/PriceOfBread.SimCore/EventRecord.cs', encoding='utf-8').read()
forms = [(m.group(1), m.group(2)) for m in re.finditer(r'[(]EventForm[.](\w+), EventKind[.]\w+, "([^"]*)"[)]', src) if m.group(1) != 'Plain']
pats = [(f, re.compile('^' + ''.join('.*?' if part.startswith('{') else re.escape(part) for part in re.split(r'(\{[^}]*\})', t)) + '$')) for f, t in forms]
cnt = {f: 0 for f, _ in forms}; none = 0; total = 0
for lg in logs:
    for line in open(lg, encoding='utf-8'):
        line = line.rstrip('\n'); total += 1
        hit = [f for f, p in pats if p.match(line)]
        if not hit: none += 1
        for f in hit[:1]: cnt[f] += 1
print(f'行 {total}・どの型にも当たらない行 {none}・当たった型 {sum(1 for v in cnt.values() if v)}/{len(cnt)}')
print('当たった型：' + ' '.join(f'{f}={v}' for f, v in cnt.items() if v))
print('当たらなかった型：' + ' '.join(f for f, v in cnt.items() if not v))
