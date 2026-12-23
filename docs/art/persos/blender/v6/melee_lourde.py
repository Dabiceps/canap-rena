"""Epee lourde : portee sur l'epaule a deux mains, son poids entraine le corps. blender -b --factory-startup heros-jeu.blend -P v6/melee_lourde.py
Modele du coup : frappe a la batte, Muybridge planche 279 (tete derriere le bassin a la charge, une seule diagonale du talon arriere a la tete a la fin)."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from melee_base import *
G = dict(BASE, b=(-.045, .05, -.20), bas=(-24, 12, 5), bu=(-26, 27, -9), te=(-4, 6, -9), ep=(2, 14, 14, -6), pg=(.18, -.38, 0, 6, 0), pd=(-.20, .33, 0, -52, 0),
         pose=(-.09, -.02, .135, .36), axe=(-.20, .80, .50), avant=(1, .1, .1), cd=(-1, .3, -.7), cg=(.7, .2, -.8), g=1, s=-.19, dl=SERRE)
G = regle('lourde', G, 10)                                                      # lame a plat, posee sur l'epaule : elle suit l'epaule (pose)
if veut('garde'):                                                               # le poids passe d'un pied a l'autre, l'epee pese sur l'epaule
    garde('lourde', G, [('b', (.034, -.030, 0), 1, 0), ('b', (0, 0, -.022), 2, .1), ('bas', (3, 0, 3), 1, 0), ('bu', (5, 0, -4), 1, -.08), ('bu', (0, 4, 0), 2, .02), ('te', (0, 1.5, 0), 2, 0),
        ('ep', (0, 5, 0, 4), 2, .0), ('axe', (.03, 0, -.035), 1, -.10)], 2.4)
if veut('course'):                                                              # l'epee reste sur l'epaule, les deux mains tirent la poignee
    course('lourde', dict(BASE, ep=(2, 12, 32, -2), pose=(-.055, -.03, .13, .20), axe=(-.28, .76, .56), avant=(1, .2, .05), cd=(-1, .3, -.7), cg=(.7, .2, -.8), g=1, s=-.11, dl=SERRE),
        [('pose', (0, 0, .012, 0), 2, .55), ('axe', (0, 0, .07), 2, .40)], bassin=12, buste=(-36, 8, -22), garde_buste=.05, tete=(0, 0, -7), suit=1, tol=10, foulee=((-4, 8, 7), (0, 4, 5), .04))
if veut('coup'):                                                                # 0,30 armement, degats a 0,30, coup jusqu'a 0,45, retour jusqu'a 0,90
    coup('lourde', 'Lourde', G, [                                                # assis sur la jambe arriere, buste renverse ; le bassin part, le buste plonge, la lame en retard ; puis elle emporte le corps, qui se rattrape
        (.08, dict(b=(-.065, .17, -.22), bas=(-42, -5, 7))),
        (.06, dict(ar=(-.27, -.27, -.11), axe=(-.30, .78, .52), avant=(0, 0, 1), tol=20)),
        (.12, dict(ar=(-.38, -.20, -.07), axe=(-.44, .84, .26), avant=(-.4, -.2, .87), tol=20, bu=(-62, -19, 15), te=(-10, -8, 6), pg=(.175, -.40, .02, 6, 16))),
        (.18, dict(b=(-.075, .235, -.23), bas=(-50, -14, 9), bu=(-70, -27, 19), te=(-10, -10, 8), ep=(-8, 20, 14, -4), ar=(-.44, -.06, -.04), axe=(-.60, .80, .02), avant=(-.78, -.58, .26), tol=20)),
        (.205, dict(pg=(.17, -.54, .09, 6, -4), bas=(-34, -4, 6))),
        (.235, dict(b=(-.03, .0, -.20), bas=(-12, 9, 2), bu=(-54, -13, 15), ar=(-.54, -.12, -.04), axe=(-.86, .50, .10), avant=(-.5, -.86, 0), tol=20, ep=(4, 14, 10, 4))),
        (.25, dict(pg=(.16, -.68, 0, 6, 0), pd=(-.20, .33, 0, -46, 16))),
        (.27, dict(b=(.0, -.15, -.21), bas=(9, 18, 0), bu=(-18, 14, 6), ar=(-.42, -.34, -.07), axe=(-.90, -.42, .10), avant=(.42, -.9, -.1), tol=20)),
        (.30, dict(b=(.01, -.24, -.24), bas=(21, 24, -2), bu=(14, 38, -3), ar=(-.10, -.46, -.03), axe=(-.12, -1, .02), avant=(.9, -.1, -.4), tol=20, vrille=.25, te=(0, 12, 0), ep=(20, 0, 14, 0), pd=(-.20, .33, .01, -34, 40))),
        (.345, dict(b=(.035, -.31, -.26), bas=(33, 30, -7), bu=(40, 50, -12), ar=(.15, -.36, -.14), axe=(.58, -.82, -.08), avant=(.8, .56, .2), tol=20, vrille=.25, cg=(1, .3, -.3))),
        (.41, dict(b=(.065, -.36, -.27), bas=(43, 35, -11), bu=(58, 58, -18), ar=(.27, -.22, -.22), axe=(.86, -.42, -.16), avant=(.35, .75, .5), tol=20, vrille=.25)),
        (.45, dict(b=(.075, -.355, -.275), bas=(47, 37, -12), bu=(66, 61, -21), te=(10, 16, -4), ar=(.30, -.15, -.26), axe=(.92, -.20, -.18), avant=(.15, .7, .7), tol=20, vrille=.25, pd=(-.20, .32, .04, -24, 60))),
        (.56, dict(b=(.085, -.365, -.285), bas=(50, 39, -13), bu=(73, 64, -23), te=(12, 15, -6), ar=(.31, -.11, -.26), axe=(.93, -.12, -.18), avant=(.1, .7, .7), tol=20, vrille=.25, cg=(1, .3, -.3), pd=(-.20, .30, .07, -24, 66))),
        (.62, dict(pg=(.16, -.68, 0, 6, 0), pd=(-.20, .31, .02, -30, 44), bas=(43, 26, -7))),
        (.70, dict(b=(.01, -.14, -.20), bas=(14, 7, 0), bu=(26, 18, -2), ar=(.17, -.36, -.24), axe=(.62, -.42, .58), avant=(-.2, 1, .2), te=(2, 6, 0), pg=(.165, -.53, .05, 6, -8), pd=(-.20, .33, 0, -44, 14))),
        (.78, dict(pg=(.18, -.38, 0, 6, 0), pd=(-.20, .33, 0, -50, 4), b=(-.05, .11, -.21), bas=(-14, 6, 5), bu=(-12, 10, 5), te=(-3, 2, -2), ar=(-.04, -.38, -.12), axe=(.08, .02, 1), avant=(-.8, -.6, .1)))],
        .90, (0, .10, .18, .235, .27, .30, .345, .41, .45, .56, .70, .78, .90), tol=180)
