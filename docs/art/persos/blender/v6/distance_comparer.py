"""Planche avant/apres de deux versions livrees, depuis les images de distance_vues.py (option film).
python distance_comparer.py <dossier contenant film_avant/ et apres/> <image> <vue c|j> <taille de case> <clip>:<images,...> ..."""
import subprocess,sys
S=sys.argv[1]; O=sys.argv[2]; v=sys.argv[3]; L=[x.split(':') for x in sys.argv[5:]]
FT="fontfile='C\\:/Windows/Fonts/segoeui.ttf'"; T=int(sys.argv[4]); N=max(len(k.split(',')) for c,k in L)
crop={'c':'crop=460:460:0:20','j':'crop=460:460:0:20'}[v]
NOM={'garde':'Repos','course':'Course','arbalete':'Tir','recharge':'Recharge','disque':'Lancer','rattrape':'Rattrapage'}
inp=[];fl=[];i=0
for c,k in L:
    for d,t in (('film_avant','avant'),('apres','après')):
        inp+=['-start_number','0','-i',f'{S}/{d}/{c}_{v}%03d.jpg']
        fl.append(f"[{i}:v]select='{'+'.join(f'eq(n\\,{x})' for x in k.split(','))}',{crop},scale={T}:{T}:flags=lanczos,tile={N}x1,drawtext={FT}:text='{NOM[c.split('-')[0]]} - {t}':fontsize=22:fontcolor=white:box=1:boxcolor=0x1c1a26@0.75:boxborderw=6:x=8:y=6[r{i}]"); i+=1
r=subprocess.run(['ffmpeg','-nostdin','-y','-loglevel','error',*inp,'-filter_complex',';'.join(fl)+';'+''.join(f'[r{j}]' for j in range(i))+f'vstack={i}','-frames:v','1','-q:v','3',O],capture_output=True,text=True); print(r.stderr[:500])
