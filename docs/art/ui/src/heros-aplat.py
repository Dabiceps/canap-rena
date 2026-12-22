# uv run --no-project --with pillow python heros-aplat.py : silhouettes des héros pour la direction « La coupe », écrit ../img/s-*.webp
# blanc = corps, le CSS les teinte : haut clair, bas à la couleur du joueur, coupés par la pente du logo
from PIL import Image,ImageFilter
import numpy as np
for n in 'rouge bleu jaune vert gagne perd'.split():
    a=Image.open(f'../img/h-{n}.webp').getchannel('A').point(lambda v:255*(v>120)).filter(ImageFilter.MedianFilter(5))
    Image.merge('RGBA',[a.point(lambda v:255)]*3+[a]).save(f'../img/s-{n}.webp',quality=90,method=6,lossless=True)
