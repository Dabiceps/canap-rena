"""Epee legere : escrimeur, pied droit devant, main libre en arriere ; taille de droite a gauche. blender -b --factory-startup heros-jeu.blend -P v6/melee_legere.py"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from melee_base import *
G = dict(BASE, b=(-.015, .08, -.215), bas=(24, 15, 4), bu=(20, 30, 6), te=(6, 5, 0), ep=(4, 4, -8, 0), pd=(-.13, -.38, 0, -4, 0), pg=(.15, .32, 0, 58, 0),
         a=(-.30, -.46, 1.00), axe=(.14, -.80, .60), avant=(.1, -.5, -.8), cd=(-.6, .4, -.9), main=(.33, .20, 1.00), dg=(.3, -.3, -.8), cg=(.7, .8, .0), dl=(35, 50, 10))
G = regle('legere', G, 180)
if veut('garde'):                                                               # ramasse sur la jambe arriere, pret a bondir : l'elan est deja a moitie pris
    garde('legere', G, [('b', (.016, -.045, 0), 1, 0), ('b', (0, 0, -.022), 2, .1), ('bas', (4, 0, 2), 1, 0), ('bu', (5, 0, -4), 1, -.08), ('bu', (0, 4, 0), 2, .02), ('te', (0, 1, 0), 2, 0),
        ('a', (.014, -.045, 0), 1, -.12), ('a', (0, 0, -.030), 2, -.04), ('axe', (.12, 0, .05), 1, -.2), ('main', (.02, -.03, 0), 1, -.1), ('main', (0, 0, -.025), 2, -.06)], 1.8)
if veut('course'):                                                              # prise normale : lame a plat devant, ouverte vers la droite, elle se lit d'en haut dans toutes les directions ; l'autre bras court
    course('legere', dict(BASE, ep=(0, 0, 0, 0), a=(-.34, -.16, -.12), axe=(-.36, -.92, .15), avant=(-.6, .2, -.8), cd=(-.7, 1, .0), dl=(35, 50, 10)),
        [('a', (.0, .03, 0), 1, .25), ('a', (0, 0, .02), 2, .5), ('axe', (.03, 0, .04), 1, .2)], buste=(-4, 4, 0), garde_buste=.60, tete=(0, 0, 0), bras_gauche=True, tol=90, suit=.25, foulee=((4, 8, 8), (0, 4, 5), .04), bassin=11)
if veut('coup'):                                                                # 0,06 armement, degats a 0,06, taille jusqu'a 0,16, retour jusqu'a 0,36
    coup('legere', 'Frappe', G, [                                               # fente d'escrime, Muybridge planche 350 : detente de la jambe arriere, puis la taille emporte le buste, qui s'enroule vers l'avant
        (.02, dict(b=(-.025, .12, -.22), bas=(8, -4, 6))),
        (.028, dict(bu=(-10, -12, 13), te=(2, -3, 4), ep=(-6, 12, 0, 0))),
        (.033, dict(ar=(-.42, -.30, -.05), axe=(-.80, -.28, .52), avant=(.4, -.8, .3), pd=(-.13, -.50, .06, -4, -10))),
        (.06, dict(b=(0, -.17, -.20), bas=(18, 16, 0), bu=(8, 24, 2), te=(2, 7, 0), tol=90, ar=(-.17, -.56, -.13), axe=(-.12, -1, .12), avant=(1, -.2, -.2), ep=(12, 4, -4, 0), pd=(-.13, -.64, 0, -4, 0), pg=(.15, .32, 0, 52, 24), mr=(.42, .20, -.05), cd=(-.8, .4, -.5))),
        (.09, dict(b=(.02, -.27, -.235), bas=(38, 23, -5), bu=(50, 36, -9), tol=90, ar=(.12, -.49, -.18), axe=(.64, -.78, .0), avant=(.8, .6, -.2), ep=(26, -2, -12, 0))),
        (.13, dict(b=(.04, -.32, -.25), bas=(52, 27, -9), bu=(76, 44, -15), tol=90, ar=(.28, -.36, -.22), axe=(1, -.10, .02), avant=(.1, .7, -.7), mr=(.22, .46, .08), dg=(.5, .7, .1))),
        (.16, dict(b=(.045, -.335, -.255), bas=(57, 28, -10), bu=(85, 47, -18), te=(8, 12, -4), ar=(.31, -.30, -.22), axe=(1, .10, .03), avant=(0, .6, -.8), tol=90, pg=(.15, .31, .05, 42, 56), mr=(.18, .48, .10), dg=(.2, .9, .2))),
        (.21, dict(b=(.05, -.33, -.25), bas=(58, 28, -10), bu=(88, 48, -19), ar=(.315, -.29, -.22), axe=(1, .16, .05), avant=(0, .6, -.8), tol=90, pd=(-.13, -.64, 0, -4, 0), pg=(.15, .30, .06, 42, 58))),
        (.235, dict(pd=(-.13, -.61, .03, -4, -8))),
        (.285, dict(dg=(.7, .1, -.5))),
        (.28, dict(b=(.0, -.05, -.21), bas=(38, 12, 2), bu=(46, 14, 2), ar=(.08, -.50, -.24), axe=(.66, -.40, .58), avant=(.3, .3, -.7), pd=(-.13, -.50, .04, -4, -8), pg=(.15, .32, 0, 54, 12))),
        (.325, dict(pd=(-.13, -.38, 0, -4, 0), b=(-.02, .11, -.21), bas=(24, 9, 5), bu=(20, 18, 7)))],
        .36, (0, .025, .06, .09, .13, .16, .21, .28, .36), tol=180)
