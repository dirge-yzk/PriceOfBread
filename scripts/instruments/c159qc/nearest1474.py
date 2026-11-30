# (1474) 記録：world.json の国の座標に一番近い州（places.json の座標）が 1 番目の州と違う国を数える。
import json, math, sys
w = json.loads(open(sys.argv[1], 'rb').read().decode('utf-8')); pl = json.loads(open(sys.argv[2], 'rb').read().decode('utf-8'))
P = {p['name']: (p['lat'], p['lon']) for p in (pl if isinstance(pl, list) else pl.get('places', []))}
def d(a, b):
    la1, lo1, la2, lo2 = map(math.radians, (a[0], a[1], b[0], b[1]))
    return 6371 * 2 * math.asin(math.sqrt(math.sin((la2-la1)/2)**2 + math.cos(la1)*math.cos(la2)*math.sin((lo2-lo1)/2)**2))
n = 0; diff = []
for x in w['nations']:
    c = (x.get('latitude', 0), x.get('longitude', 0)); prov = [p['city'] for p in x['provinces'] if p['city'] in P]
    if not prov: continue
    n += 1; near = min(prov, key=lambda k: d(c, P[k]))
    if near != x['provinces'][0]['city']: diff.append(f"{x['name']}：1 番目={x['provinces'][0]['city']}・一番近い={near}（{d(c, P[near]):.0f}km）・1 番目まで {d(c, P.get(x['provinces'][0]['city'], c)):.0f}km")
print(f"国 {n}・違う国 {len(diff)}"); print('\n'.join(diff))
