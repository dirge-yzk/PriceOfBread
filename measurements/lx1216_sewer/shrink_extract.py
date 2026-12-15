import sys, gzip, re
num = re.compile(r'^-?(\d+\.\d*|\d*\.\d+|\d+)([eE][-+]?\d+)?$')
def sh(x):
    if num.match(x) and ('.' in x or 'e' in x or 'E' in x):
        try:
            return f'{float(x):.6g}'
        except ValueError:
            return x
    return x
src, dst = sys.argv[1], sys.argv[2]
with open(src, encoding='utf-8') as f, gzip.open(dst, 'wt', encoding='utf-8', compresslevel=9, newline='\n') as g:
    g.write(f.readline())
    for line in f:
        g.write('\t'.join(sh(x) for x in line.rstrip('\n').split('\t')) + '\n')
