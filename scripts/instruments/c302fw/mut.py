# (2059) 使い捨ての木で計器の側を変える。引数：木 変異名(mu1|mu2|mu3|none)。バイトで読み書き。
import sys
root, m = sys.argv[1], sys.argv[2]
po = root + '/PriceOfBread.SimCore/Instruments/InstrumentsOpening.cs'
pp = root + '/PriceOfBread.SimCore/Instruments/InstrumentsPop.cs'
o = open(po, 'rb').read().decode('utf-8'); q = open(pp, 'rb').read().decode('utf-8')
def rep(s, a, b):
    assert s.count(a) == 1, a
    return s.replace(a, b)
if m == 'mu1':   # m3 の行を書いた時に m1 と m2 の行の飢えの値を入れ替える（和は同じ）
    o = rep(o, '        if (ow.Months > 3) return;',
      '        if (ow.Months > 3) return;\n        if (ow.Months == 3 && Wants("opening_s") && ow.NRows.Count >= 2) { /*mu1*/ int i1 = ow.NRows.Count - 2, i2 = ow.NRows.Count - 1; var a = ow.NRows[i1].Split(\'\\t\'); var b = ow.NRows[i2].Split(\'\\t\'); (a[^6], b[^6]) = (b[^6], a[^6]); ow.NRows[i1] = string.Join("\\t", a); ow.NRows[i2] = string.Join("\\t", b); }')
    # m3 の行はこの後で足される＝入れ替えは m3 の行の追加の前（m1・m2 が溜まっている）に行うので、Months==3 の時点で行は 2 本
elif m == 'mu2':   # 直前の 1 回の死の足しの分だけ手前を読む
    q = rep(q, 'a.DeathsFamine += d; PyFamine(w, d);', 'a.DeathsFamine += d; a.LastFamD = d; PyFamine(w, d);')
    q = rep(q, '        public int Months, RecoveringMonths, NoMotherMonths;', '        public double LastFamD;\n        public int Months, RecoveringMonths, NoMotherMonths;')
    o = rep(o, 'double famCum = Instruments.S(w).PopA?.DeathsFamine ?? 0.0, famMonth = double.NaN;', 'double famCum = (Instruments.S(w).PopA?.DeathsFamine ?? 0.0) - (time is "m1" or "m2" or "m3" ? (Instruments.S(w).PopA?.LastFamD ?? 0.0) : 0.0), famMonth = double.NaN;')
elif m == 'mu3':   # 1 か月前の値を書く（m1 は 0）
    o = rep(o, 'famMonth = d >= 0 ? d : double.NaN; ow.FamineSeen = famCum; }', 'famMonth = d >= 0 ? ow.FamPrevMonth : double.NaN; ow.FamPrevMonth = d; ow.FamineSeen = famCum; }')
    o = rep(o, 'public double FamineSeen = double.NaN;', 'public double FamineSeen = double.NaN; public double FamPrevMonth;')
elif m != 'none': raise SystemExit('?')
open(po, 'wb').write(o.encode('utf-8')); open(pp, 'wb').write(q.encode('utf-8'))
