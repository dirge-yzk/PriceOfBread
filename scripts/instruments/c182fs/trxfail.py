import sys,re,xml.etree.ElementTree as ET
ns={'t':'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
for p in sys.argv[1:]:
    r=ET.parse(p).getroot()
    for u in r.iter('{%s}UnitTestResult'%ns['t']):
        if u.get('outcome')=='Failed':
            m=u.find('.//t:Message',ns); st=u.find('.//t:StackTrace',ns)
            msg=(m.text or '').strip().replace('\n',' | ')[:500]
            loc=''
            if st is not None:
                mm=re.findall(r'([A-Za-z0-9_]+\.cs):line (\d+)',st.text or '')
                loc=';'.join(a+':'+b for a,b in mm[:2])
            print('##',u.get('testName')[:120]); print('  ',loc,msg)
