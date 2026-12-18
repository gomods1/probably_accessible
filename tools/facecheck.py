"""Every portrait sentence (look_...) needs a FaceTable row and every word of a row a Lang key. Run after changing either."""
import re,io
t=io.open('ProbablyAccessible/Game/FaceTable.cs',encoding='utf-8').read(); t2=t[t.index('@"'):]
rows=dict(re.findall(r'^([a-z_0-9]+) (\S+)$',t2[:t2.index('";')],re.M)); tw=dict(re.findall(r'\["(aug\w+)"\] = "(\w+)"',t))
en=dict(l.split(' = ',1) for l in io.open('ProbablyAccessible/Lang/en.txt',encoding='utf-8').read().splitlines() if ' = ' in l)
looks={k[5:] for k in en if k.startswith('look_')}|{k for k in en if k.startswith('poster_')}; words=set()
for r in rows.values():
    p=r.split('|'); words|={'eye_'+w for w in p[0].split(',') if w!='-'}|({'mouth_'+p[1]} if p[1]!='-' else set())|({'side_'+p[2]} if len(p)>2 else set())
print(len(rows),'rows; no row:',looks-set(rows),'no sentence:',set(rows)-looks-set(tw),'twin missing:',set(tw.values())-looks)
print('unknown words:',words-set(en),'unused:',{k for k in en if re.match('(eye|mouth|side)_',k)}-words)
