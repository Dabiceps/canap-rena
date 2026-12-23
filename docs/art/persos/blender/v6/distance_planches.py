"""Assemble les planches avant/apres et la video muette depuis les images de distance_vues.py (option film).
python distance_planches.py <dossier contenant film/> <dossier de sortie> [<arme> <prefixe>]   (une seule arme, noms de fichiers prefixes)"""
import subprocess, os, sys
from concurrent.futures import ThreadPoolExecutor
S=sys.argv[1]; O=sys.argv[2]; I=S+'/film/'; FT="fontfile='C\\:/Windows/Fonts/segoeui.ttf'"
A={'arbalete':['garde-arbalete','course-arbalete','arbalete','recharge'],'arc':['garde-arc','course-arc','arc'],'disque':['garde-disque','course-disque','disque','rattrape']}
K={'arbalete':[0,2,5,6,7,9,12,16],'recharge':[0,10,16,26,37,48,58,75],'arc':[0,6,20,34,48,50,52,69],'disque':[0,3,5,7,10,14,20,27],'rattrape':[0,3,6,9,12,15,19,24]}
N={'arbalete':'Tir','recharge':'Recharge','arc':'Tir','disque':'Lancer','rattrape':'Rattrapage'}
PRE=''
if len(sys.argv)>4: A={sys.argv[3]:A[sys.argv[3]]}; PRE=sys.argv[4]+'-'
nom=lambda c: 'Garde' if c.startswith('garde') else 'Course' if c.startswith('course') else N[c]
def f(c,a,v,av): return f"{I}{'avant_' if av else ''}{c}{'_'+a if av else ''}_{v}%03d.jpg"
def ff(*x):
    r=subprocess.run(['ffmpeg','-nostdin','-y','-loglevel','error',*x],capture_output=True,text=True,stdin=subprocess.DEVNULL)
    if r.returncode or r.stderr: print(r.stderr[:600])
def txt(t,s=17,x=8,y=6): return f"drawtext={FT}:text='{t}':fontsize={s}:fontcolor=white:box=1:boxcolor=0x1c1a26@0.75:boxborderw=5:x={x}:y={y}"
def planche(a,v):
    inp=[];fl=[];i=0
    for c in A[a]:
        k=K.get(c) or ([0,9,18,27,36,45,52,60] if c.startswith('garde') else [0,7,14,21,28,35,42,49])
        for av in (1,0):
            inp+=['-start_number','0','-i',f(c,a,v,av)]
            fl.append(f"[{i}:v]select='{'+'.join(f'eq(n\\,{x})' for x in k)}',scale=230:230,tile=8x1,{txt(nom(c)+(' - avant' if av else ' - après'))}[r{i}]"); i+=1
    ff(*inp,'-filter_complex',';'.join(fl)+';'+''.join(f'[r{j}]' for j in range(i))+f'vstack={i}','-frames:v','1','-q:v','3',f"{O}/{PRE or a+'-'}{'jeu' if v=='j' else 'cote'}.jpg")
def seg(a,c,p):
    g=c.startswith('garde'); r=30 if g else 60; b=c.startswith(('garde','course')); L=[(1,1 if g else 3)] if b else [(1,2),(.25,1)]; out=[]
    for vit,rep in L:
        inp=[];fl=[]; d=(61/30-1/30) if g else None
        for i,(v,av) in enumerate((('j',1),('j',0),('c',1),('c',0))):
            inp+=['-framerate',str(r*vit),'-start_number','0','-i',f(c,a,v,av)]
            t='Avant' if av else 'Après'; fl.append(f"[{i}:v]{txt(t,20)}[t{i}]")
        lab=f"{ {'arbalete':'Arbalète','arc':'Arc','disque':'Disque'}[a]} - {nom(c).lower()}{' (ralenti x4)' if vit<1 else ''}"
        o=f"{S}/seg_{p:02d}_{len(out)}.mp4"
        ff(*inp,'-filter_complex',';'.join(fl)+f";[t0][t1]hstack[h0];[t2][t3]hstack[h1];[h0][h1]vstack,{txt(lab,24,'(w-tw)/2','h-44')},fps=60,format=yuv420p",'-an','-c:v','libx264','-crf','20','-preset','fast',o); out+=[o]*rep
    return out
os.makedirs(O,exist_ok=True)
with ThreadPoolExecutor(4) as e:
    list(e.map(lambda x:planche(*x),[(a,v) for a in A for v in 'jc'])); T=[(a,c) for a in A for c in A[a]]; sg=list(e.map(lambda x:seg(*x[1],x[0]),enumerate(T)))
open(S+'/l.txt','w').write(''.join(f"file '{x}'\n" for s in sg for x in s)); ff('-f','concat','-safe','0','-i',S+'/l.txt','-an','-c:v','libx264','-crf','29','-preset','slow','-pix_fmt','yuv420p','-movflags','+faststart',f'{O}/{PRE or "distance-"}avant-apres.mp4')
