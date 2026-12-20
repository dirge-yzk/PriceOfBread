# diff -U0 の塊を取り出す共通部品（count_edits.py と表の下書きが使う）
import re, subprocess, sys
A, B = '58e86224b', 'c1400e4ab'
SKIP = 'ProduceAtClearingTests.cs'   # 新規の試験（前半の機構の試験・書き換えではない）
def git(*a):
    return subprocess.run(['git', *a], capture_output=True, check=True).stdout.decode('utf8')
def hunks(a=A, b=B):
    d = git('diff', '-U0', a, b, '--', 'PriceOfBread.Tests', 'PriceOfBread.Tests.Ui')
    f = None; out = []; cur = None
    for l in d.split('\n'):
        if l.startswith('+++ b/'):
            f = l[6:]; continue
        m = re.match(r'@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@', l)
        if m:
            cur = dict(file=f, old=int(m.group(1)), new=int(m.group(3)), nn=int(m.group(4) or 1), minus=[], plus=[])
            if not f.endswith(SKIP): out.append(cur)
            continue
        if cur is not None and not f.endswith(SKIP):
            if l.startswith('-') and not l.startswith('---'): cur['minus'].append(l[1:])
            elif l.startswith('+') and not l.startswith('+++'): cur['plus'].append(l[1:])
    return out
def method_at(path, line, rev=B):
    src = git('show', f'{rev}:{path}').split('\n')
    rx = re.compile(r'^\s*(?:public|private|internal)\s+(?:static\s+)?(?:async\s+)?[\w<>\[\],\.]+\s+(\w+)\s*\(')
    def is_test(i):
        k = i - 1
        while k >= 0 and re.match(r'^\s*(\[|///|//|$)', src[k]):
            if '[Fact' in src[k] or '[Theory' in src[k]: return True
            k -= 1
        return False
    i0 = min(line, len(src)) - 1
    if re.match(r'^\s*(///|\[)', src[i0]):   # 注や属性の行は次の関数の物
        for k in range(i0, min(i0 + 8, len(src))):
            m = rx.search(src[k])
            if m: return m.group(1)
    for k in range(i0, -1, -1):
        m = rx.search(src[k])
        if m: return m.group(1) if is_test(k) else m.group(1) + '（補助）'
    m = re.search(r'(\w+)\s*=', src[i0])
    return ('定数 ' + m.group(1)) if m else '?'
if __name__ == '__main__':
    hs = hunks()
    print(len(hs))
