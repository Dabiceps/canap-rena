"""Epee legere v7 : taille ample, retour, grande fente. blender -b --factory-startup heros-jeu.blend -P v7/legere7.py -- [apercu=dossier] [livre] [coups=...]
Pieds : 1 le gauche passe devant, 2 le droit, 3 le gauche pousse et le droit se fend loin. Main libre : un seul geste par coup, a l'oppose de la lame."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from base7 import *
def tr(a, z=0): return (cos(radians(a)), sin(radians(a)), z)                     # tangente : le tranchant mene une lame qui va vers la gauche a l'angle a
G = dict(BASE, b=(-.015, .08, -.215), bas=(24, 15, 4), bu=(20, 30, 6), te=(6, 5, 0), ep=(4, 4, -8, 0), pd=(-.13, -.38, 0, -4, 0), pg=(.15, .32, 0, 58, 0),
         a=(-.30, -.46, 1.00), axe=(.14, -.80, .60), avant=(.1, -.5, -.8), cd=(-.6, .4, -.9), main=(.33, .20, 1.00), dg=(.3, -.3, -.8), cg=(.7, .8, .0), dl=(35, 50, 10))
del G['main']; G = regle('legere', dict(G, mr=(.33, -.04, -.34), dg=(-.15, -.95, -.1), cg=(.6, .9, -.2), dl=(42, 60, 12)), 180)   # la garde v6, main libre pres de la hanche, coude plie
if LIVRE and not opt('coups') or opt('coups') == 'garde':
    garde('legere', G, [('b', (.016, -.045, 0), 1, 0), ('b', (0, 0, -.022), 2, .1), ('bas', (4, 0, 2), 1, 0), ('bu', (5, 0, -4), 1, -.08), ('bu', (0, 4, 0), 2, .02), ('te', (0, 1, 0), 2, 0),
        ('a', (.014, -.045, 0), 1, -.12), ('a', (0, 0, -.030), 2, -.04), ('axe', (.12, 0, .05), 1, -.2), ('main', (.016, -.04, 0), 1, -.1), ('main', (0, 0, -.025), 2, -.06)], 1.8)
Z = dict(G, dl=(42, 60, 12), dg=(-.15, -.95, -.1), cg=(.6, .9, -.2)); D_, T_ = .3667, .15
DEV, HAN, ARR = (.20, -.36, -.20), (.33, -.02, -.36), (.36, .18, -.30)          # main libre : devant, a la hanche, derriere
Q0 = prise('legere', Z, 40, b=(-.02, -.08, -.24), bas=(-22, 14, 5), bu=(-52, 22, 9), te=(-2, 7, 0), ep=(-16, 10, 10, 0), pd=(-.20, -.44, 0, -14, 0), pg=(.25, .20, .02, 30, 48), ar=(-.52, .10, -.04), axe=ax(-128, 18), avant=tr(-128), cd=(-.6, .6, -.6), mr=DEV)
Q1 = prise('legere', Z, 40, b=(.01, -.16, -.28), bas=(24, 18, -5), bu=(50, 30, -9), te=(2, 8, 0), ep=(24, -4, -12, 2), pg=(.22, -.50, 0, 12, 0), pd=(-.25, .16, .02, -30, 48), ar=(.30, -.28, -.12), axe=ax(108, 0), avant=tr(108), cd=(-.7, -.2, -.7), mr=ARR)
Q2 = prise('legere', Z, 40, b=(-.02, -.14, -.23), bas=(-26, 10, 6), bu=(-56, 12, 12), te=(-2, 6, 0), ep=(-14, 22, 10, -4), pd=(-.21, -.48, 0, -14, 0), pg=(.25, .14, .02, 30, 48), ar=(-.40, .16, .24), axe=ax(-150, 40), avant=tr(-150), cd=(-.8, .3, -.4), mr=DEV)
geste('legere', 'frappe', Q0, [                                                 # taille ample, de droite a gauche, a hauteur de poitrine
    (.0167, dict(bas=(-8, 16, 3), bu=(-44, 24, 8), pd=Q0['pd'], pg=(.27, -.20, .10, 20, 20), ar=(-.52, -.10, -.06), axe=ax(-108, 12), avant=tr(-108))),
    (.0333, dict(bas=(10, 18, 0), bu=(-14, 27, 2), pg=(.26, -.66, .07, 12, -6), ar=(-.40, -.40, -.09), axe=ax(-62, 5), avant=tr(-62))),
    (.05, dict(b=(0, -.15, -.28), bas=(20, 20, -3), bu=(16, 29, -4), te=(0, 8, 0), ar=(-.12, -.56, -.11), axe=ax(-6, 1), avant=tr(-6), ep=(18, 0, -4, 0), mr=HAN)),
    (.0667, dict(pg=(.22, -.90, 0, 12, 0), bas=(26, 20, -5), bu=(40, 30, -8), ar=(.17, -.50, -.11), axe=ax(48, 0), avant=tr(48))),
    (.0833, dict(bas=(30, 20, -6), bu=(56, 31, -11), ar=(.36, -.36, -.10), axe=ax(86, 1), avant=tr(86), pd=(-.22, -.36, .04, -20, 48))),
    (.1167, dict(b=(.02, -.18, -.31), bas=(33, 20, -7), bu=(66, 32, -13), ep=(30, -4, -14, 4), ar=(.40, -.24, -.09), axe=ax(100, 3), avant=tr(100), mr=ARR)),
    (.2333, dict(b=(.02, -.18, -.31), bas=(34, 20, -7), bu=(69, 32, -13), ep=(30, -4, -14, 4), ar=(.40, -.24, -.09), axe=ax(106, 4), avant=tr(106), mr=ARR, pd=(-.26, -.16, .10, -28, 62), pg=(.22, -.90, 0, 12, 0)))], D_, .4, T_, tol=40, fin=Q1)
geste('legere', 'frappe-b', Q1, [                                               # retour, de gauche a droite, le buste s'ouvre
    (.0167, dict(bas=(14, 18, -3), bu=(42, 30, -7), pg=Q1['pg'], pd=(-.27, -.22, .10, -22, 20), ar=(.24, -.38, -.13), axe=ax(100, 0), avant=tr(100))),
    (.0333, dict(bas=(-2, 17, 0), bu=(18, 29, -2), pd=(-.26, -.70, .07, -14, -6), ar=(.07, -.45, -.12), axe=ax(56, 1), avant=tr(56))),
    (.05, dict(b=(0, -.15, -.27), bas=(-14, 16, 2), bu=(-8, 26, 3), te=(0, 7, 0), ar=(-.15, -.49, -.10), axe=ax(4, 3), avant=tr(4), ep=(8, 4, 4, 0), mr=HAN)),
    (.0667, dict(pd=(-.21, -.88, 0, -14, 0), bas=(-22, 14, 4), bu=(-32, 22, 7), ar=(-.44, -.42, -.04), axe=ax(-48, 8), avant=tr(-48))),
    (.0833, dict(bas=(-27, 12, 5), bu=(-48, 18, 10), ar=(-.60, -.20, .02), axe=ax(-84, 14), avant=tr(-84), pg=(.23, -.36, .04, 18, 48))),
    (.1167, dict(b=(-.02, -.15, -.24), bas=(-31, 11, 6), bu=(-60, 16, 12), ep=(-12, 14, 12, -4), ar=(-.61, -.02, .05), axe=ax(-112, 20), avant=tr(-112), mr=DEV)),
    (.2333, dict(b=(-.02, -.15, -.24), bas=(-32, 11, 6), bu=(-63, 16, 12), ep=(-13, 15, 12, -4), ar=(-.60, .02, .07), axe=ax(-120, 24), avant=tr(-120), mr=DEV, pg=(.26, -.14, .10, 28, 62), pd=(-.21, -.88, 0, -14, 0)))], D_, .4, T_, tol=40, fin=Q2)
geste('legere', 'frappe-c', Q2, [                                               # grande fente : la jambe arriere pousse, la lame tombe en diagonale du haut droit au bas gauche
    (.0167, dict(b=(-.02, -.16, -.27), bas=(-12, 14, 4), bu=(-46, 14, 10), pg=(.24, .06, 0, 34, 40), pd=(-.22, -.62, .08, -12, -6), ar=(-.42, .04, .27), axe=ax(-138, 44), avant=tr(-138))),
    (.0333, dict(bas=(8, 20, 1), bu=(-18, 24, 4), pd=(-.22, -1.05, .11, -8, -14), ar=(-.32, -.34, .20), axe=ax(-70, 38), avant=tr(-70))),
    (.05, dict(b=(0, -.20, -.30), bas=(20, 24, -3), bu=(14, 32, -4), te=(0, 9, 0), pg=(.24, -.06, .04, 34, 66), ar=(-.10, -.59, -.02), axe=ax(-5, 14), avant=tr(-5), ep=(22, 2, -4, 0), mr=HAN)),
    (.0667, dict(pd=(-.20, -1.44, .04, -6, -8), bas=(28, 27, -5), bu=(38, 38, -9), ar=(.16, -.52, -.20), axe=ax(42, -8), avant=tr(42))),
    (.0833, dict(b=(.02, -.26, -.37), pd=(-.19, -1.60, 0, -6, 0), pg=(.25, -.32, .07, 34, 68), bas=(32, 29, -6), bu=(54, 42, -12), ar=(.33, -.38, -.30), axe=ax(78, -16), avant=tr(78))),
    (.1167, dict(b=(.03, -.26, -.39), bas=(35, 30, -7), bu=(64, 44, -14), ep=(32, -8, -14, 6), ar=(.37, -.27, -.31), axe=ax(104, -16), avant=tr(104), mr=(.42, .24, -.18), pg=(.24, -.46, .02, 36, 60))),
    (.25, dict(b=(.03, -.25, -.39), bas=(36, 30, -7), bu=(67, 45, -15), te=(0, 9, 0), ep=(32, -8, -14, 6), ar=(.37, -.26, -.31), axe=ax(110, -15), avant=tr(110), mr=(.43, .26, -.17), pd=(-.19, -1.60, 0, -6, 0), pg=(.24, -.49, .0, 36, 58))),
    (.3, dict(pd=(-.195, -1.47, .05, -10, -6), bas=(6, 20, 0), bu=(10, 30, 0), ar=(-.02, -.40, -.10), axe=(.12, -.30, .94), avant=(.3, -.9, -.3), mr=HAN))], D_, .9, T_, tol=40, fin=Q0)
for nom, P in (('frappe-fin', Q1), ('frappe-b-fin', Q2), ('frappe-c-fin', Q0)): retour('legere', nom, P, G)
raccords([('frappe', 'frappe-b'), ('frappe-b', 'frappe-c'), ('frappe-c', 'frappe'), ('frappe', 'frappe-fin'), ('frappe-b', 'frappe-b-fin'), ('frappe-c', 'frappe-c-fin')]); sauts()
montre([n for n in ('frappe', 'frappe-b', 'frappe-c') if n in CLIPS] or None)
