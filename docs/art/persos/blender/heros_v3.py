"""Heros v3, refait de zero : corps, visage, tenue.
blender -b --factory-startup -P heros_v3.py -- <dossier absolu> vue1,vue2 [nu] [tete] [argile] [vite] [repos] [blend]"""
import bpy, os, sys
ICI = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'v3'); args = sys.argv[sys.argv.index('--') + 1:]; OUT, VUES = args[0], args[1].split(',')
bpy.ops.wm.read_factory_settings(use_empty=True)
def charge(n): exec(compile(open(os.path.join(ICI, n + '.py'), encoding='utf8').read(), n, 'exec'), globals())
NU, TETE, ARGILE, VITE = ('nu' in args), ('tete' in args), ('argile' in args), ('vite' in args)
charge('base'); charge('corps')
if os.path.exists(os.path.join(ICI, 'tete.py')): charge('tete')
if not TETE:
    c = CN = corps_nu(.0036 if VITE else .0026); 
    if not NU and 'torsenu' not in args: D_ = c.D; X_ = np.abs(c.R[..., 0]); Z_ = c.R[..., 2]; c.D = np.where((Z_ < 1.47) & (X_ < np.interp(Z_, [1.36, 1.44], [.190, .165])), 1, D_).astype(F)
    if 'torsenu' in args: D_ = c.D; c.D = np.where((c.R[..., 2] < 1.10) & (np.abs(c.R[..., 0]) < .20), 1, D_).astype(F)
    T_ = c.maille('Torse', TORSE, lis=2)
    if 'torsenu' in args: c.D = D_
    if not NU and 'torsenu' not in args: c.D = D_
    if NU:
        for s in 'LR':
            une_main(s); c, z = jambe_seule(s, .0036 if VITE else .003); c.maille('Jambe.' + s, z)
    else: charge('tenue')
charge('scene')
