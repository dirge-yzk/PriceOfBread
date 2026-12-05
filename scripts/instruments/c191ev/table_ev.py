# (1635) c191ev：置き換えの表（spec_ev.py）と型の表（EventRecord.cs）から、事前登録の書き手の表を作る。
import re, sys
root = sys.argv[1]
g = {}; exec(open(root + '/scripts/instruments/c191ev/spec_ev.py', encoding='utf-8').read(), g)
src = open(root + '/PriceOfBread.SimCore/EventRecord.cs', encoding='utf-8').read()
forms = {m.group(1): (m.group(2), m.group(3)) for m in re.finditer(r'[(]EventForm[.](\w+), EventKind[.](\w+), "([^"]*)"[)]', src)}
n = 0
for fn, eds in g['SPEC'].items():
    for ln, old, new in eds:
        fs = re.findall(r'EventForm\.(\w+)', new)
        if not fs: continue
        call = 'lazy(On?)' if '.On?.Add(' in new else ('eager(Log.Add)' if 'Log.Add(' in new else ('World(LogAdd)' if 'LogAdd(' in new else 'part'))
        refs = re.findall(r'EventRef\.(\w+)\(', new)
        m = re.search(r'\]\)?,\s*(.*)\);\s*$', new)
        args = m.group(1) if m and '[' in new else ''
        for f in fs:
            n += 1
            k, t = forms[f]
            print(f'{fn.split("/")[-1]}:{ln}\t{f}\t{k}\t{call}\trefs={",".join(refs) or "-"}\targs={args or "-"}\t{t}')
print(f'# 型の数（Plain を除く）{len(forms) - 1}・表の行（型ごと）{n}', file=sys.stderr)
