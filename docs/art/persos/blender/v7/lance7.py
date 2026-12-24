"""Lance v7 : tenue au milieu, arme hanches de profil, grande fente. blender -b --factory-startup heros-jeu.blend -P v7/lance7.py -- [apercu=dossier] [livre] [coups=garde,course,lance]
Main droite pres de la hanche, main gauche 40 cm devant, le milieu de l'arme entre les deux. L'avance commence apres l'arme : DEPART."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import base7; from base7 import *
base7.DEPART = .0667
P_ = (58, 82, 22); K = (opt('coups') or 'garde,course,lance').split(',')
G = dict(BASE, b=(-.02, .03, -.22), bas=(-46, 12, 2), bu=(-44, 24, -3), te=(-6, 7, -2), ep=(-8, 0, 12, 0), pg=(.12, -.44, 0, 2, 0), pd=(-.15, .38, 0, -62, 4),
         ar=(-.23, .10, -.38), axe=(.13, -1, .12), avant=(0, .1, -1), cd=(-.6, 1, .1), cg=(.6, .1, -1), g=1, s=.40, dr=P_, dl=P_)
G = regle('lance', G, 180)
if 'garde' in K and LIVRE:
    garde('lance', G, [('b', (.014, -.045, 0), 1, 0), ('b', (0, 0, -.022), 2, .1), ('bas', (4, 0, 1.5), 1, 0), ('bu', (5, 0, -3), 1, -.08), ('bu', (0, 3.5, 0), 2, .02), ('te', (0, 1, 0), 2, 0),
        ('a', (.006, -.050, 0), 1, -.10), ('a', (0, 0, -.026), 2, -.04), ('axe', (.02, 0, .022), 1, -.2)], 2.0)
if 'course' in K and LIVRE:                                                     # meme prise, la lance balance un peu avec la foulee
    course('lance', dict(BASE, ep=(-4, 0, 10, 0), a=(-.305, .04, -.20), axe=(.14, -1, .14), avant=(0, .1, -1), cd=(-.7, 1, .1), cg=(.6, .1, -1), g=1, s=.40, dr=P_, dl=P_),
        [('a', (0, .030, 0), 1, .30), ('a', (0, 0, .020), 2, .55), ('axe', (0, 0, .03), 2, .40)], buste=(-26, 4, -12), garde_buste=.10, tete=(0, 0, 0), tol=180, suit=.25, foulee=((-4, 8, 7), (0, 4, 5), .04), bassin=10)
if 'lance' in K:
    geste('lance', 'lance', G, [                                                # recule sur la jambe arriere, puis bond en avant : le bassin s'ouvre, les deux bras poussent, la hampe coulisse dans la main gauche
        (.0333, dict(b=(-.03, .14, -.25), bas=(-62, 2, 5), bu=(-66, 2, 8), te=(-8, 2, 2), ar=(-.27, .20, -.34), axe=(.13, -1, .10), s=.40)),
        (.0667, dict(b=(-.03, .19, -.28), bas=(-70, -2, 7), bu=(-76, -6, 10), te=(-8, 0, 2), ep=(-14, 4, 14, 0), ar=(-.29, .26, -.32), axe=(.13, -1, .08), s=.38, pg=(.12, -.46, .02, 2, -8), pd=(-.15, .38, 0, -62, 0))),
        (.0833, dict(bas=(-52, 10, 4), bu=(-68, 4, 7), pd=(-.15, .38, 0, -58, 18), pg=(.13, -.80, .09, 2, -14))),
        (.1, dict(b=(-.02, .0, -.26), bas=(-28, 20, 1), bu=(-46, 20, 3), ar=(-.27, .10, -.28), s=.34, pd=(-.16, .30, .02, -52, 44), pg=(.13, -1.18, .11, 2, -16))),
        (.1167, dict(bas=(-10, 27, -1), bu=(-26, 34, -2), pd=(-.17, .08, .07, -48, 58), pg=(.13, -1.54, .06, 2, -12))),
        (.1333, dict(b=(0, -.34, -.29), bas=(4, 32, -3), bu=(-14, 45, -5), te=(0, 9, 0), ep=(20, 0, 20, 0), ar=(-.14, -.32, -.14), axe=(.08, -1, .03), s=.16, pd=(-.17, -.26, .08, -46, 66), pg=(.12, -1.78, .02, 2, -8), cd=(-.8, .5, -.3))),
        (.15, dict(b=(.01, -.42, -.33), pd=(-.17, -.46, .06, -44, 66), pg=(.12, -1.88, 0, 2, 0), bas=(12, 35, -4), bu=(-10, 50, -7), ep=(28, -2, 28, 2), ar=(-.13, -.34, -.11), axe=(.075, -1, .02), s=.145)),
        (.2167, dict(b=(.01, -.44, -.37), bas=(16, 37, -5), bu=(-9, 53, -9), te=(0, 10, 0), ep=(30, -3, 30, 3), ar=(-.13, -.34, -.11), axe=(.075, -1, .02), s=.145, pd=(-.17, -.74, .01, -42, 62), pg=(.12, -1.88, 0, 2, 0))),
        (.3, dict(b=(.01, -.43, -.37), bas=(16, 37, -5), bu=(-9, 53, -9), ep=(30, -3, 30, 3), ar=(-.13, -.34, -.11), axe=(.075, -1, .025), s=.145, pd=(-.17, -.74, 0, -42, 60), pg=(.12, -1.88, 0, 2, 0))),
        (.4, dict(b=(-.01, -.16, -.27), bas=(-20, 20, -1), bu=(-18, 32, -4), ar=(-.17, -.12, -.30), axe=(.11, -1, .10), s=.30, pg=(.12, -1.62, .06, 2, -8), pd=(-.16, -.68, 0, -54, 30))),
        (.4667, dict(b=(-.02, .0, -.24), bas=(-42, 13, 1), bu=(-40, 25, -3), pg=(.12, -1.44, 0, 2, 0), pd=(-.15, -.64, .02, -60, 14)))], .5167, 1.0, .2167, tol=180)
sauts(); montre()
