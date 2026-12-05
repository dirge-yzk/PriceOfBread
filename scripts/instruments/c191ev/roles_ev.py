# (1639) c192ev：SimCore の書き手の文（Log.Add( ・Log.On?.Add( ・LogAdd( で EventForm. を持つ物）から、型の名と参照の並び〈工場(引数)〉を抜く。
# EventRecordTests の第 2 層の走査と同じ切り方（注釈を除き、呼びから次の ; まで）。出力：型の名|参照の並び|ファイル:行
import os, re, sys
root = sys.argv[1]
call = re.compile(r'(?<![A-Za-z0-9_])(Log\.(On\?\.)?Add\(|LogAdd\()')
def refs(stmt):
    out = []
    for m in re.finditer(r'EventRef\.(\w+)\(', stmt):
        i = m.end(); depth = 1; j = i
        while depth:
            ch = stmt[j]
            if ch == '(': depth += 1
            elif ch == ')': depth -= 1
            j += 1
        arg = re.sub(r'\s+', '', stmt[i:j - 1])
        out.append(f'{m.group(1)}({arg})')
    return ','.join(out)
d = os.path.join(root, 'PriceOfBread.SimCore')
for dp, dn, fn in os.walk(d):
    if os.sep + 'obj' in dp or os.sep + 'bin' in dp: continue
    for f in sorted(fn):
        if not f.endswith('.cs'): continue
        lines = open(os.path.join(dp, f), 'rb').read().decode('utf-8-sig').split('\n')
        code = '\n'.join(l if l.find('//') < 0 else l[:l.find('//')] for l in lines)
        for m in call.finditer(code):
            end = code.find(';', m.start())
            stmt = code[m.start():end if end >= 0 else len(code)]
            if 'EventForm.' not in stmt: continue
            forms = '|'.join(sorted(set(re.findall(r'EventForm\.(\w+)', stmt))))
            print(f'{forms}\t{refs(stmt)}\t{f}:{code[:m.start()].count(chr(10)) + 1}')
