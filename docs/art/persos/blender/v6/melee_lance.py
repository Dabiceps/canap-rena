"""Lance : tenue par le bas de la hampe (main droite devant le talon, gauche avant le milieu), corps de profil, poussee depuis la jambe arriere. blender -b --factory-startup heros-jeu.blend -P v6/melee_lance.py"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from melee_base import *
GROS = (52, 74, 20)                                                             # la main droite tient le manchon, plus epais que la hampe
G = dict(BASE, b=(-.02, .04, -.20), bas=(-44, 11, 2), bu=(-50, 24, -4), te=(-8, 6, -2), ep=(-6, 0, 14, 0), pg=(.10, -.43, 0, 0, 0), pd=(-.13, .38, 0, -66, 0),
         a=(-.29, .01, .93), axe=(.12, -1, .20), avant=(0, .1, -1), cd=(-.6, 1, .1), cg=(.6, .1, -1), g=1, s=.42, dr=GROS, dl=SERRE)
G = regle('lance', G, 180)
if veut('garde'):                                                               # ramasse derriere la hampe, le poids passe d'un pied a l'autre
    garde('lance', G, [('b', (.014, -.045, 0), 1, 0), ('b', (0, 0, -.022), 2, .1), ('bas', (4, 0, 1.5), 1, 0), ('bu', (5, 0, -3), 1, -.08), ('bu', (0, 3.5, 0), 2, .02), ('te', (0, 1, 0), 2, 0),
        ('a', (.006, -.050, 0), 1, -.10), ('a', (0, 0, -.026), 2, -.04), ('axe', (.02, 0, .022), 1, -.2)], 2.0)
if veut('course'):                                                              # hampe serree contre la hanche, pointe devant
    course('lance', dict(BASE, ep=(-4, 0, 10, 0), a=(-.33, .02, -.19), axe=(.12, -1, .20), avant=(0, .1, -1), cd=(-.7, 1, .1), cg=(.6, .1, -1), g=1, s=.40, dr=GROS, dl=SERRE),
        [('a', (0, .030, 0), 1, .30), ('a', (0, 0, .020), 2, .55), ('axe', (0, 0, .03), 2, .40)], buste=(-26, 4, -12), garde_buste=.10, tete=(0, 0, 0), tol=180, suit=.25, foulee=((-4, 8, 7), (0, 4, 5), .04), bassin=10)
if veut('coup'):                                                                # 0,15 armement, degats a 0,15, estoc jusqu'a 0,25, retour jusqu'a 0,55
    coup('lance', 'Lance', G, [                                                 # lancer de lance, Muybridge planche 360 : renverse sur la jambe arriere, puis tout le corps passe devant et le pied arriere quitte le sol
        (.05, dict(bas=(-54, -16, 6))),
        (.06, dict(b=(-.03, .25, -.22), bu=(-68, -28, 11), te=(-10, -8, 4), ar=(-.28, .11, -.27), axe=(.13, -1, .10), s=.43, pg=(.10, -.45, .02, 0, 12))),
        (.09, dict(bas=(-38, 6, 2))),
        (.075, dict(b=(-.03, .22, -.22), bu=(-66, -25, 10))),
        (.10, dict(b=(-.02, .03, -.20), bu=(-54, -8, 5), pg=(.10, -.62, .08, 0, -6), ar=(-.28, .13, -.23), s=.42, pd=(-.13, .38, 0, -58, 16))),
        (.125, dict(bas=(-8, 18, 0), bu=(-26, 20, 1))),
        (.15, dict(b=(.01, -.25, -.23), bas=(6, 24, -2), bu=(-4, 38, -4), te=(-2, 8, 0), ep=(22, 0, 14, 0), pg=(.10, -.88, 0, 0, 0), pd=(-.13, .38, .01, -44, 44), ar=(-.25, -.17, -.16), axe=(.11, -1, .05), s=.17, dl=GROS, cd=(-.8, .5, -.3))),
        (.18, dict(b=(.015, -.44, -.26), bas=(18, 32, -4), bu=(12, 48, -9), ep=(32, -4, 26, 4), pd=(-.13, .36, .07, -36, 62), ar=(-.19, -.23, -.09), axe=(.09, -1, .05), s=.15, dl=GROS)),
        (.25, dict(b=(.015, -.46, -.265), bas=(20, 34, -5), bu=(16, 53, -11), te=(0, 10, 0), ep=(32, -5, 26, 5), pg=(.10, -.88, 0, 0, 0), pd=(-.13, .32, .13, -36, 70), ar=(-.19, -.23, -.09), axe=(.09, -1, .05), s=.155, dl=GROS, cd=(-.8, .5, -.3))),
        (.30, dict(pg=(.10, -.84, .04, 0, -6), bas=(4, 22, -2))),
        (.33, dict(s=.18, pd=(-.13, .38, .02, -48, 34))),
        (.38, dict(b=(-.01, -.10, -.21), bas=(-22, 9, 2), bu=(-20, 16, 1), te=(-5, 5, 0), ar=(-.24, -.09, -.27), axe=(.10, -1, .12), s=.26, dl=SERRE, pg=(.10, -.54, .04, 0, -6), pd=(-.13, .38, 0, -58, 14))),
        (.45, dict(pg=(.10, -.43, 0, 0, 0), b=(-.025, .09, -.22), bas=(-44, 8, 3), bu=(-46, 15, 0)))],
        .55, (0, .06, .10, .125, .15, .18, .25, .38, .55), tol=180)
