"""Lance : tenue par le bas de la hampe (main droite devant le talon, gauche avant le milieu), corps de profil, poussee depuis la jambe arriere. blender -b --factory-startup heros-jeu.blend -P v6/melee_lance.py"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from melee_base import *
GROS = (52, 74, 20)                                                             # la main droite tient le manchon, plus epais que la hampe
G = dict(BASE, b=(-.02, .03, -.12), bas=(-44, 5, 0), bu=(-50, 9, 0), te=(-8, 4, 0), ep=(-6, 0, 12, 0), pg=(.10, -.32, 0, 0, 0), pd=(-.13, .30, 0, -66, 0),
         a=(-.28, .05, 1.00), axe=(.12, -1, .17), avant=(0, .1, -1), cd=(-.6, 1, .1), cg=(.6, .1, -1), g=1, s=.42, dr=GROS, dl=SERRE)
G = regle('lance', G, 180)
if veut('garde'):
    garde('lance', G, [('b', (.014, -.034, 0), 1, 0), ('b', (0, 0, -.018), 2, .1), ('bas', (4, 0, 1.5), 1, 0), ('bu', (4, 0, -1.5), 1, -.08), ('bu', (0, 2.5, 0), 2, .02), ('te', (0, 1, 0), 2, 0),
        ('a', (.006, -.045, 0), 1, -.10), ('a', (0, 0, -.022), 2, -.04), ('axe', (.02, 0, .022), 1, -.2)], 2.0)
if veut('course'):                                                              # hampe serree contre la hanche, pointe devant
    course('lance', dict(BASE, ep=(-4, 0, 10, 0), a=(-.27, .04, -.24), axe=(.12, -1, .20), avant=(0, .1, -1), cd=(-.7, 1, .1), cg=(.6, .1, -1), g=1, s=.40, dr=GROS, dl=SERRE),
        [('a', (0, .030, 0), 1, .30), ('a', (0, 0, .020), 2, .55), ('axe', (0, 0, .03), 2, .40)], buste=(-26, 4, 0), garde_buste=.20, tete=(0, 2, 0), tol=180, suit=.25)
if veut('coup'):                                                                # 0,15 armement, degats a 0,15, estoc jusqu'a 0,25, retour jusqu'a 0,55
    coup('lance', 'Lance', G, [
        (.06, dict(b=(-.03, .11, -.15), bas=(-54, 3, 0), bu=(-66, 4, 0), a=(-.30, .20, 1.05), axe=(.13, -1, .10), s=.43)),
        (.075, dict(pg=(.10, -.33, .0, 0, 0))),
        (.10, dict(b=(-.02, .02, -.17), bas=(-34, 8, 0), bu=(-56, 8, 0), pg=(.10, -.52, .05, 0, -14), a=(-.30, .08, 1.07), s=.42, pd=(-.13, .30, 0, -58, 14))),
        (.125, dict(bas=(-10, 11, 0), bu=(-24, 14, 0))),
        (.15, dict(b=(.01, -.24, -.21), bas=(4, 13, 0), bu=(-6, 20, 0), te=(-2, 6, 0), ep=(20, 0, 16, 0), pg=(.10, -.80, 0, 0, 0), pd=(-.13, .30, 0, -44, 40), a=(-.25, -.54, 1.06), axe=(.11, -1, .06), s=.17, dl=GROS, cd=(-.8, .5, -.3))),
        (.18, dict(b=(.015, -.40, -.26), bas=(14, 15, 0), bu=(6, 26, 0), ep=(31, 0, 28, 0), pd=(-.13, .30, 0, -36, 50), a=(-.18, -.82, 1.06), axe=(.09, -1, .05), s=.15, dl=GROS)),
        (.25, dict(b=(.015, -.395, -.257), bas=(14, 15, 0), bu=(6, 26, 0), ep=(30, 0, 28, 0), pg=(.10, -.80, 0, 0, 0), pd=(-.13, .30, 0, -37, 49), a=(-.18, -.805, 1.065), axe=(.09, -1, .055), s=.155, dl=GROS, cd=(-.8, .5, -.3))),
        (.30, dict(pg=(.10, -.76, .04, 0, -6))),
        (.33, dict(s=.18)),
        (.38, dict(b=(-.01, -.12, -.17), bas=(-16, 9, 0), bu=(-14, 14, 0), a=(-.25, -.36, 1.05), axe=(.10, -1, .11), s=.26, dl=SERRE, pg=(.10, -.44, .04, 0, -6), pd=(-.13, .30, 0, -56, 20))),
        (.45, dict(pg=(.10, -.32, 0, 0, 0)))],
        .55, (0, .06, .10, .125, .15, .18, .25, .38, .55), tol=180)
