# Trous de vide en ligne droite entre deux sols, par largeur (règle du dash, docs/design/FEEL.md §3) : python docs/level/src/trous.py
import json,glob,collections
for f in sorted(glob.glob('game/Assets/_Project/Resources/Maps/*.json')):
    d=json.load(open(f,encoding='utf-8')); g=d['grid']; L=d['legend']; W=d['width']; D=d['depth']
    def top(x,z):
        if not(0<=x<W and 0<=z<D): return None
        c=g[z][x]
        if c=='.': return None
        e=L[c]; return e.get('level',0)+(e.get('height',0) if e['kind'] in('cover','block','wall') else 0)
    zones=d.get('suddenDeath',{}).get('zones')
    h=collections.Counter(); ex={}
    for z in range(D):
        for x in range(W):
            a=top(x,z)
            if a is None: continue
            for dx,dz in((1,0),(0,1)):
                n=1
                while n<=5 and top(x+dx*n,z+dz*n) is None and 0<=x+dx*n<W and 0<=z+dz*n<D: n+=1
                if 1<n<=5 and top(x+dx*n,z+dz*n) is not None:
                    gap=n-1; h[gap]+=1; ex.setdefault(gap,[]).append((x,z,'x' if dx else 'z'))
    print(d['id'],dict(sorted(h.items())),'| 4:',ex.get(4,[])[:8],'| 3:',ex.get(3,[])[:6])
