"""Epee lourde : portee sur l'epaule a deux mains, son poids entraine le corps. blender -b --factory-startup heros-jeu.blend -P v6/melee_lourde.py"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from melee_base import *
G = dict(BASE, b=(-.045, .03, -.125), bas=(-24, 5, 5), bu=(-22, 13, -7), te=(-4, 6, -9), ep=(2, 12, 12, -4), pg=(.17, -.28, 0, 6, 0), pd=(-.20, .24, 0, -52, 0),
         pose=(-.055, -.02, .13, .36), axe=(-.18, .74, .60), avant=(1, .1, .1), cd=(-1, .3, -.7), cg=(.7, .2, -.8), g=1, s=-.19, dl=SERRE)
G = regle('lourde', G, 10)                                                      # lame a plat, posee sur l'epaule : elle suit l'epaule (pose)
if veut('garde'):                                                               # respiration lente, l'epee pese sur l'epaule
    garde('lourde', G, [('b', (.030, -.016, 0), 1, 0), ('b', (0, 0, -.020), 2, .1), ('bas', (3, 0, 2.5), 1, 0), ('bu', (4, 0, -2.5), 1, -.08), ('bu', (0, 3, 0), 2, .02), ('te', (0, 1.5, 0), 2, 0),
        ('ep', (0, 4, 0, 3), 2, .0), ('axe', (.03, 0, -.035), 1, -.10)], 2.4)
if veut('course'):                                                              # l'epee reste sur l'epaule, les deux mains tirent la poignee
    course('lourde', dict(BASE, ep=(2, 12, 32, -2), pose=(-.05, -.02, .13, .33), axe=(-.28, .76, .56), avant=(1, .2, .05), cd=(-1, .3, -.7), cg=(.7, .2, -.8), g=1, s=-.165, dl=SERRE),
        [('pose', (0, 0, .012, 0), 2, .55), ('axe', (0, 0, .07), 2, .40)], buste=(-28, 4, -4), garde_buste=.22, tete=(0, 2, -7), suit=1, tol=10)
if veut('coup'):                                                                # 0,30 armement, degats a 0,30, coup jusqu'a 0,45, retour jusqu'a 0,90
    coup('lourde', 'Lourde', G, [                                                # epaule chargee, grand arc bras allonges, la lame en retard sur les mains, puis elle tire le corps vers le sol
        (.10, dict(b=(-.06, .11, -.16), bas=(-46, 3, 5), bu=(-58, 4, 6))),
        (.06, dict(a=(-.35, -.23, 1.25), axe=(-.30, .78, .52), avant=(0, 0, 1), tol=20)),
        (.12, dict(a=(-.49, -.15, 1.23), axe=(-.44, .82, .38), avant=(-.4, -.2, .87), tol=20, te=(-8, 4, 0))),
        (.15, dict(pg=(.165, -.29, .0, 6, 0))),
        (.18, dict(b=(-.06, .13, -.18), bas=(-50, 4, 6), bu=(-68, 2, 9), ep=(-6, 12, 14, 0), a=(-.55, -.04, 1.21), axe=(-.60, .80, .20), avant=(-.78, -.58, .26), tol=20)),
        (.205, dict(pg=(.16, -.42, .07, 6, -14), bas=(-36, 6, 3))),
        (.235, dict(b=(-.02, -.06, -.16), bas=(-14, 9, 1), bu=(-48, 8, 5), a=(-.58, -.28, 1.24), axe=(-.86, .50, .16), avant=(-.5, -.86, 0), tol=20, ep=(8, 8, 10, 4))),
        (.25, dict(pg=(.155, -.55, 0, 6, 0), pd=(-.20, .24, 0, -46, 14))),
        (.27, dict(b=(.0, -.15, -.18), bas=(8, 13, 0), bu=(-14, 17, 2), a=(-.42, -.62, 1.19), axe=(-.90, -.42, .07), avant=(.42, -.9, -.1), tol=20)),
        (.30, dict(b=(.01, -.20, -.21), bas=(20, 15, 0), bu=(14, 26, 0), a=(-.09, -.80, 1.12), axe=(-.12, -1, -.02), avant=(.9, -.1, -.4), tol=20, vrille=.25, te=(0, 12, 0), ep=(18, 0, 14, 0), pd=(-.20, .24, 0, -34, 34))),
        (.345, dict(b=(.035, -.24, -.25), bas=(32, 17, -3), bu=(38, 34, -5), a=(.22, -.78, .97), axe=(.58, -.82, -.20), avant=(.8, .56, .2), tol=20, vrille=.25, cg=(1, .3, -.3))),
        (.41, dict(b=(.065, -.25, -.285), bas=(43, 18, -6), bu=(56, 39, -9), a=(.40, -.66, .84), axe=(.86, -.42, -.38), avant=(.35, .75, .5), tol=20, vrille=.25)),
        (.45, dict(b=(.075, -.25, -.30), bas=(47, 19, -7), bu=(63, 41, -11), te=(8, 14, 0), a=(.45, -.60, .79), axe=(.92, -.20, -.43), avant=(.15, .7, .7), tol=20, vrille=.25, pd=(-.20, .24, 0, -24, 44))),
        (.56, dict(b=(.08, -.24, -.31), bas=(49, 20, -7), bu=(66, 43, -11), a=(.455, -.57, .765), axe=(.93, -.12, -.44), avant=(.1, .7, .7), tol=20, vrille=.25, cg=(1, .3, -.3))),
        (.62, dict(pg=(.155, -.55, 0, 6, 0), pd=(-.20, .24, 0, -28, 38), bas=(42, 15, -4))),
        (.70, dict(b=(.02, -.10, -.20), bas=(16, 8, 0), bu=(28, 18, -3), a=(.20, -.52, 1.04), axe=(.62, -.42, .58), avant=(-.2, 1, .2), te=(2, 6, 0), pg=(.16, -.43, .05, 6, -8))),
        (.78, dict(pg=(.17, -.28, 0, 6, 0), pd=(-.20, .24, 0, -50, 4), b=(-.02, .02, -.13), bas=(-10, 5, 2), bu=(-4, 7, -4), a=(-.05, -.38, 1.26), axe=(.08, .02, 1), avant=(-.8, -.6, .1)))],
        .90, (0, .10, .18, .235, .27, .30, .345, .41, .45, .56, .70, .78, .90), tol=180)
