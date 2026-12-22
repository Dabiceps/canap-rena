# uv run --no-project --with pillow python images.py <dossier heros> <dossier armes> : detoure, recadre, ecrit ../img/*.webp
import sys,glob,os
from PIL import Image,ImageFilter
H,A=sys.argv[1:3];O='../img/';os.makedirs(O,exist_ok=True);R='../../../'
for n in 'rouge bleu jaune vert gagne perd'.split():
    i=Image.open(f'{H}/{n}.png').convert('RGBA');b=i.getchannel('A').point(lambda v:255*(v>8)).getbbox();i=i.crop(b);i.save(O+f'h-{n}.webp',quality=86,method=6);print(n,i.size)
for k,n in enumerate('rouge bleu jaune vert'.split()):
    i=Image.open(f'{H}/jeu-{n}.png').convert('RGBA');i=i.crop(i.getchannel('A').point(lambda v:255*(v>8)).getbbox());i.save(O+f'p{k}.webp',quality=86,method=6);print('p',i.size)
# w6 (grimoire) retiré : l’arme est remplacée par le disque
for f in glob.glob(A+'/w[0-5]-?.png'):
    i=Image.open(f).convert('RGBA');i=i.crop(i.getchannel('A').point(lambda v:255*(v>8)).getbbox());k=520/max(i.size);i.resize([round(x*k) for x in i.size],Image.LANCZOS).save(O+os.path.basename(f)[:-3]+'webp',quality=84,method=6)
def fond(src,out,size=(1920,1080),box=None,q=80):
    i=Image.open(R+src).convert('RGB')
    if box:i=i.crop(box)
    i.resize(size,Image.LANCZOS).save(O+out+'.webp',quality=q,method=6);print(out,i.size)
# sans le haut de l'image, ou se trouve l'ancien HUD gris
fond('art/persos/planches-unity/p3-large.png','jeu',box=(87,98,1833,1080),q=84)
fond('art/map/planches/v3/rue-proche.jpg','titre',box=(660,345,1790,981))
for m in 'rue main carriere barrage dragon epave ruche'.split():fond(f'art/map/planches/v3/{m}-avant.jpg','m-'+m,(1440,810),q=76)
