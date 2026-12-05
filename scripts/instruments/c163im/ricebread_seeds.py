# (1494) c163im 記録：パリとリヨンの米÷パンを種ごとに並べ、〈高い山の種の数〉（米÷パン≧3 の種・腕の前に決めた記録の線）を数える。
#   解き方は scripts/instruments/c160im/ricebread_im.py の solve をそのまま使う（その台本の末尾の main() の呼びだけ外して読み込む）。
#   使い方: python -X utf8 -I ricebread_seeds.py <ins> [--seeds 1-10] [--name M]
import sys, os, statistics as st
sys.stdout.reconfigure(newline='\n')

HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, '..', 'c160im', 'ricebread_im.py'), encoding='utf-8').read()
src = src[:src.rstrip().rfind('main()')]
ns = {'__name__': 'ricebread_im'}
exec(compile(src, 'ricebread_im.py', 'exec'), ns)
HIGH = 3.0


def main():
    av = sys.argv[1:]
    d = av[0]
    seeds, name = '1-10', 'arm'
    if '--seeds' in av:
        seeds = av[av.index('--seeds') + 1]
    if '--name' in av:
        name = av[av.index('--name') + 1]
    a0, a1 = (int(x) for x in seeds.split('-'))
    allr = {}
    for s in range(a0, a1 + 1):
        for k, v in ns['solve'](d, s).items():
            allr.setdefault(k, {})[s] = v
    print(f'# (1494) ricebread_seeds.py {d}（{name}・種 {a0}〜{a1}・米÷パン・高い山＝{HIGH} 以上）')
    for r in ns['REG']:
        for y in ns['YEARS']:
            v = allr.get((r, y), {})
            cells = []
            rats = []
            for s in range(a0, a1 + 1):
                x = v.get(s)
                if x is None or x[0] <= 0 or x[1] <= 0:
                    cells.append(f's{s} -')
                    continue
                q = x[0] / x[1]; rats.append(q)
                cells.append(f's{s} {q:.2f}')
            hi = sum(1 for q in rats if q >= HIGH)
            print(f'  {r} {y}：高い山 {hi}／{len(rats)}・中央 {st.median(rats) if rats else float("nan"):.2f}（読みには使わない）・' + ' '.join(cells))


main()
