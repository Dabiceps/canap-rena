"""Heros detoure (fond transparent) dans 6 poses, avec l'epee legere a la couleur du joueur, pour les menus.
blender -b ../../persos/blender/heros-homme.blend -P heros-rendu.py -- <dossier de sortie> <echelle %> rouge bleu ..."""
import bpy, sys, os, math
from math import radians, sin, cos
from mathutils import Matrix, Vector
import numpy as np
ICI = os.path.dirname(os.path.abspath(__file__)); ART = os.path.dirname(os.path.dirname(ICI))
a = sys.argv[sys.argv.index('--') + 1:]; OUT, PC, NOMS = a[0], int(a[1]), a[2:]
sc = bpy.context.scene; O = bpy.data.objects; RIG = O['Squelette']; CH = O['Chaussures']; SOL = O['Sol']; SO = O['Soleil']; cam = O['Camera']
def co_(e): return np.array([e.matrix_world @ v.co for v in e.data.vertices])
def lin(h): return tuple((lambda c: c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4)(int(h[i:i + 2], 16) / 255) for i in (1, 3, 5)) + (1,)
src = open(os.path.join(ART, 'persos', 'blender', 'heros.py'), encoding='utf8').read()
exec(src[src.index('def tourne('):src.index('def pose_test():')])
exec(src[src.index('def vise('):src.index('CORPS = ')])
with bpy.data.libraries.load(os.path.join(ART, 'armes', 'blender', 'epee-legere.blend')) as (s_, d_): d_.objects = ['EpeeLegere', 'EpeeLegere_Contour']
LA = [o for o in d_.objects if o]
for o in LA: sc.collection.objects.link(o)
E = LA[0]; MJ = E.data.materials['Joueur']; bs = next(n for n in MJ.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
for l in list(bs.inputs[0].links): MJ.node_tree.links.remove(l)
def arme(dirv, plat=(1, 0, 0), g=.055):
    """Manche dans le poing droit, lame vers dirv, tranchant vers plat."""
    h = rep('Hand.R'); bpy.context.view_layer.update(); p = RIG.matrix_world @ (h.head + (h.tail - h.head).normalized() * .085)
    z = Vector(dirv).normalized(); x = Vector(plat); x = (x - z * x.dot(z)).normalized(); y = z.cross(x)
    M = Matrix((x, y, z)).transposed().to_4x4(); M.translation = p - z * g
    for o in LA: o.parent = None; o.matrix_world = M
def vue(az, d): return Vector(d).cross(Vector((sin(radians(az)), -cos(radians(az)), .1)))   # met le plat de la lame face a la camera
def rouge():   # epee sur l'epaule, sur de lui
    pose_garde(); membre('UpperArm.R', 'LowerArm.R', (-.40, -.24, 1.36), (-.8, .5, -1)); oriente('Hand.R', (.05, -.35, 1)); ferme('.R', 62, 85, 22); arme((-.62, .50, .74), vue(26, (-.62, .50, .74))); return 26
def bleu():    # en garde, bas sur les jambes
    enchaine([('Hips', 'Z', 24), ('Hips', 'X', 4), ('Spine', 'X', 6), ('Chest', 'X', 4), ('Chest', 'Z', -8), ('Neck', 'X', -4), ('Head', 'Z', -14), ('Head', 'X', -5)])
    rep('Hips').matrix = Matrix.Translation((0, .01, -.085)) @ rep('Hips').matrix; bpy.context.view_layer.update(); tourne('UpperLeg.L', 'Z', -6); tourne('UpperLeg.R', 'Z', -44)
    membre('UpperLeg.L', 'LowerLeg.L', (.190, -.215, .105), (.35, -1, 0)); pied('.L', 14); membre('UpperLeg.R', 'LowerLeg.R', (-.215, .190, .105), (-.65, -1, 0)); pied('.R', -42)
    membre('UpperArm.R', 'LowerArm.R', (-.385, -.150, 1.085), (-.6, 1, -.2)); oriente('Hand.R', (.10, -.80, -.45)); ferme('.R', 62, 85, 22)
    membre('UpperArm.L', 'LowerArm.L', (.235, -.330, 1.270), (.9, .2, -.8)); oriente('Hand.L', (-.45, -.75, .30)); ferme('.L', 30, 45, 8); arme((-.42, -.45, .85), -vue(14, (-.42, -.45, .85))); return 14
def jaune():   # lame pointee vers le bas, menton leve
    pose_garde(); tourne('Head', 'X', 9); tourne('Head', 'Z', -34); membre('UpperArm.R', 'LowerArm.R', (-.46, -.20, 1.04), (-.6, 1, 0)); oriente('Hand.R', (-.2, -.7, -.7)); ferme('.R', 62, 85, 22); arme((-.30, -.45, -.95), (-1, 0, 0)); return -20
def vert():    # de profil, regarde vers nous
    pose_garde(); tourne('Chest', 'Z', -14); tourne('Neck', 'Z', -22); tourne('Head', 'Z', -52); membre('UpperArm.R', 'LowerArm.R', (-.40, -.34, 1.20), (-.6, 1, -.3)); oriente('Hand.R', (-.1, -.9, .1)); ferme('.R', 62, 85, 22); arme((-.15, -.55, .85), -vue(-66, (-.15, -.55, .85))); return -66
def gagne():   # lame levee
    pose_garde(); tourne('Head', 'X', -10); membre('UpperArm.R', 'LowerArm.R', (-.40, -.16, 2.06), (-1, .2, -.4)); oriente('Hand.R', (-.1, -.15, 1)); ferme('.R', 62, 85, 22); arme((-.16, -.05, 1), (-1, 0, 0)); return 18
def perd():    # epaules basses, tete basse
    pose_garde(); tourne('Spine', 'X', 12); tourne('Chest', 'X', 12); tourne('Neck', 'X', 14); tourne('Head', 'X', 14); tourne('Head', 'Z', -8)
    membre('UpperArm.L', 'LowerArm.L', (.26, -.12, .98), (.5, 1, 0)); oriente('Hand.L', (.05, -.2, -1)); ferme('.L', 22, 30, 8)
    membre('UpperArm.R', 'LowerArm.R', (-.33, -.16, .99), (-.5, 1, 0)); oriente('Hand.R', (-.05, -.3, -1)); ferme('.R', 62, 85, 22); arme((-.12, -.32, -.95), (-1, 0, 0)); return 20
COUL = dict(rouge='#D8403A', bleu='#2F7FE0', jaune='#F2B91E', vert='#2FB58A', gagne='#D8403A', perd='#2FB58A')
sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'; sc.render.resolution_percentage = PC; sc.eevee.taa_render_samples = 24
# 'jeu:rouge' : le meme heros vu par la camera du jeu (plongee), pour l'ecran de combat
for n in NOMS:
    n, _, c = n.partition(':'); jeu = n == 'jeu'; bs.inputs[0].default_value = lin(COUL[c or n]); az = globals()[c or n]()
    if jeu: vise({'rouge': -40, 'bleu': 60, 'jaune': 20, 'vert': -75}[c], 47, (0, 0, .95), 14, 120, (900, 900), False)
    else: vise(az, 5, (0, 0, 1.45), 8, 82, (1300, 1900), False)
    sc.render.filepath = f'{OUT}/{n}{"-" + c if c else ""}.png'; bpy.ops.render.render(write_still=True)
