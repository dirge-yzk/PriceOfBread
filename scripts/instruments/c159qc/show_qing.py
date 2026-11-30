import json,sys
b=open(sys.argv[1],'rb').read()
w=json.loads(b.decode('utf-8'))
for n in w['nations']:
    if n['name']=='清':
        for i,p in enumerate(n['provinces']): print(i,p['city'],p['share'],p.get('coastal'),p.get('rule'),p.get('culture'))
        print('nat',n.get('latitude'),n.get('longitude'),n.get('rule'))
