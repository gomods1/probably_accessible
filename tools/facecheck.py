"""Every portrait sentence (look_...) needs a FaceTable row with eyes, mouth and side of the head, and every word of a row a Lang key.
An augmented portrait keeps what its twin has at the side of the head; a poster says the same mouth and side as its counter
portrait; portraits whose extracted art is identical (extract/portraits, when present) read the same. Run after changing either."""
import collections,glob,hashlib,io,os,re,sys
t=io.open('ProbablyAccessible/Game/FaceTable.cs',encoding='utf-8').read(); t2=t[t.index('@"'):]
rows=dict(re.findall(r'^([a-z_0-9]+) (\S+)$',t2[:t2.index('";')],re.M)); tw=dict(re.findall(r'\["(aug\w+)"\] = "(\w+)"',t))
en=dict(l.split(' = ',1) for l in io.open('ProbablyAccessible/Lang/en.txt',encoding='utf-8').read().splitlines() if ' = ' in l)
looks={k[5:] for k in en if k.startswith('look_')}|{k for k in en if k.startswith('poster_')}; words=set(); bad=[]
P={}
for n,r in rows.items():
    p=P[n]=r.split('|')
    if len(p)!=3 or p[2]=='-': bad.append(f'{n}: needs eyes|mouth|side, with "none" when nothing is there'); P[n]=p=(p+['none','none'])[:3]
    words|={'eye_'+w for w in p[0].split(',') if w!='-'}|({'mouth_'+p[1]} if p[1]!='-' else set())|{'side_'+w for w in p[2].split(',')}
for a,o in tw.items():
    lost=set(P[o][2].split(','))-{'none'}-set(P[a][2].split(','))
    if lost: bad.append(f'{a}: its twin {o} has {lost} at the side of the head')
    if 'bags' in P[o][0] and not {'bags','hollow'}&set(P[a][0].split(',')): bad.append(f'{a}: its twin {o} has bags under the eyes')
for n in P:
    if n.startswith('poster_') and P[n][1:]!=P[n[7:]][1:]: bad.append(f'{n}: mouth or side differs from {n[7:]}')
def read(n): return en.get('look_'+tw.get(n,n),'')+'|'+rows.get(n,'')
same=collections.defaultdict(list)
for f in glob.glob('extract/portraits/*.png'): same[hashlib.md5(open(f,'rb').read()).hexdigest()].append(os.path.basename(f)[:-4].lower())
for g in same.values():
    if len({read(n) for n in g})>1: bad.append(f'same art, different words: {g}')
said=collections.defaultdict(list)
for n in P:
    if not n.startswith('poster_'): said[read(n)].append(n)
art={n:h for h,g in same.items() for n in g}
for g in said.values():
    if len({art.get(n,n) for n in g})>1: bad.append(f'different art, same words: {g}')
print(len(rows),'rows; no row:',looks-set(rows),'no sentence:',set(rows)-looks-set(tw),'twin missing:',set(tw.values())-looks)
print('unknown words:',words-set(en),'unused:',{k for k in en if re.match('(eye|mouth|side)_',k)}-words)
print('\n'.join(bad) if bad else 'rows consistent')
sys.exit(1 if bad or looks-set(rows) or words-set(en) else 0)
