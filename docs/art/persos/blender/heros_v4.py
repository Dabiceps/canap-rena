"""Heros v4. blender -b --factory-startup -P heros_v4.py -- <dossier> vue1,vue2 [nu] [repos] [argile] [vite] [blend] [couleur=#hex] [cuire]
cuire : version jeu, voir v4/jeu.py"""
import sys, os, time
args = sys.argv[sys.argv.index('--') + 1:]; OUT, VUES = args[0], args[1].split(','); T0 = time.time()
BASE4 = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'v4')
for n_ in (('corps', 'nu') if 'nu' in args else ('corps', 'tete', 'tenue', 'cheveux', 'scene') + (('jeu',) if 'cuire' in args else ())):
    f_ = os.path.join(BASE4, n_ + '.py'); exec(compile(open(f_, encoding='utf8').read(), f_, 'exec'), globals()); print(f'[{time.time() - T0:5.1f}s] {n_}', flush=True)
