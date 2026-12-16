import sys,subprocess
p='PriceOfBread.App/SimFactory.cs'
muts={
'M1':('bw.Write(t.Scores[n]); bw.Write(t.Soldiers[n]);','bw.Write((float)t.Scores[n]); bw.Write(t.Soldiers[n]);'),
'M2':('System.IO.File.Move(tmp, path, overwrite: true);','/*nomove*/'),
'M3':('if (br.ReadString() == magic)','if (br.ReadString() != null)'),
'M4':('(string.IsNullOrEmpty(ageBandsEnv) || ageBandsEnv == "11")','true'),
'M5':('bool allowed, Func<T> build,','bool allowedX, Func<T> build,'),
'M6':('WarmCacheFileName(mvid, -1,','WarmCacheFileName(mvid, 0,'),
}
k=sys.argv[1]; a,b=muts[k]
s=open(p,'rb').read().decode('utf-8'); assert a in s
if k=='M5':
    s=s.replace(a,b).replace('        if (allowed)\n        {\n            try','        bool allowed=true;\n        if (allowed)\n        {\n            try',1)
else: s=s.replace(a,b,1)
open(p,'wb').write(s.encode('utf-8'))
