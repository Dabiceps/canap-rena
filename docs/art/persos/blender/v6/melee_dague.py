"""Dague : garde basse et ramassee, vraie fente. blender -b --factory-startup heros-jeu.blend -P v6/melee_dague.py"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from melee_base import *
G = dict(BASE, b=(.0, .05, -.26), bas=(-34, 18, 3), bu=(-42, 39, 4), te=(-6, 8, 2), ep=(2, 4, 8, 2), pg=(.13, -.44, 0, 4, 0), pd=(-.17, .34, 0, -44, 28),
         a=(-.39, -.20, .91), axe=(-.04, -1, .14), avant=(.6, -.2, -.75), cd=(-.8, 1, -.2), main=(.27, -.42, 1.03), dg=(-.25, -.75, .55), cg=(.8, .1, -.7), dl=(18, 30, 0))
G = regle('dague', G, 10)                                                       # lame a plat : elle se lit d'en haut, pointe degagee
if veut('garde'):                                                               # tapi, l'epaule droite deja en arriere : l'elan est a moitie pris
    garde('dague', G, [('b', (.030, -.040, 0), 1, 0), ('b', (0, 0, -.022), 2, .1), ('bas', (4, 0, 2), 1, 0), ('bu', (6, 0, -4), 1, -.08), ('bu', (0, 3.5, 0), 2, .02), ('te', (0, 1, 0), 2, 0),
        ('a', (.018, -.045, 0), 1, -.12), ('a', (0, 0, -.026), 2, -.02), ('axe', (.10, 0, .08), 1, -.18), ('main', (.024, -.045, 0), 1, -.10), ('main', (0, 0, -.028), 2, -.06)], 1.6)
if veut('course'):                                                              # buste bas, dague tenue contre la hanche, pointe devant ; l'autre bras court
    course('dague', dict(BASE, ep=(0, 0, 0, 0), a=(-.33, -.10, -.17), axe=(.04, -1, .20), avant=(.2, 0, -1), cd=(-.6, 1, .1), dl=(35, 50, 10)),
        [('a', (.02, .08, -.03), 1, .25), ('axe', (0, 0, .16), 1, .20)], buste=(0, 5, 0), garde_buste=.60, tete=(0, 0, 0), bras_gauche=True, tol=180, suit=.35, foulee=((4, 8, 8), (0, 4, 5), .04), bassin=11)
if veut('coup'):                                                                # 0,05 armement, degats a 0,05, coup jusqu'a 0,1167, retour jusqu'a 0,2167
    coup('dague', 'Dague', G, [                                                 # ramasse et recule, puis detente : l'epaule droite plonge, le corps s'allonge du talon arriere a la pointe
        (.0133, dict(bas=(-40, 1, 5))),
        (.0167, dict(b=(-.01, .11, -.265), bu=(-60, 4, 12), ep=(-12, 10, 14, 0), ar=(-.38, .16, -.24), axe=(.02, -1, .12), mr=(.24, -.34, -.10))),
        (.0333, dict(b=(0, -.09, -.25), bas=(-12, 16, 1), pg=(.125, -.62, .05, 4, -10), bu=(-26, 20, 4), ep=(6, 4, 6, 2))),
        (.05, dict(b=(.01, -.25, -.245), bas=(14, 23, -3), bu=(28, 38, -8), te=(0, 9, 0), ep=(26, 0, -10, 0), pg=(.12, -.74, 0, 4, 0), pd=(-.17, .34, .01, -34, 48), ar=(-.09, -.57, -.11), axe=(.03, -1, .08), avant=(.75, -.1, -.65), tol=30, mr=(.38, .14, -.10), dg=(.5, -.5, -.4), cd=(-.9, .3, -.5), cg=(.9, .5, -.3))),
        (.075, dict(b=(.02, -.34, -.265), bas=(28, 29, -6), bu=(54, 48, -15), te=(0, 9, -3), ep=(34, -4, -14, 4), pd=(-.17, .33, .06, -28, 64), ar=(-.04, -.61, -.07), axe=(.0, -1, .03), avant=(.75, -.1, -.65), tol=30, mr=(.24, .42, .02), dg=(.4, .4, -.5), dl=(45, 65, 14))),
        (.1167, dict(b=(.022, -.365, -.27), bas=(31, 31, -7), bu=(60, 52, -18), ep=(34, -5, -14, 5), ar=(-.04, -.61, -.07), axe=(.0, -1, .03), avant=(.75, -.1, -.65), tol=30, pg=(.12, -.74, 0, 4, 0), pd=(-.17, .31, .10, -28, 68), mr=(.20, .46, .06), dg=(.6, .6, -.3), cd=(-.9, .3, -.5), cg=(.9, .5, -.3))),
        (.135, dict(pg=(.121, -.71, .035, 4, -6))),
        (.165, dict(b=(.005, -.10, -.25), bas=(-10, 15, 0), bu=(-8, 22, 0), ar=(-.25, -.33, -.21), axe=(-.02, -1, .12), avant=(.65, -.1, -.7), tol=30, mr=(.32, -.06, -.18), dg=(.7, -.2, -.4), pd=(-.17, .34, .01, -38, 40))),
        (.195, dict(b=(.0, .06, -.262), bas=(-34, 13, 4), bu=(-42, 29, 6), pg=(.129, -.46, .02, 4, -4)))], .2167, (0, .0167, .0333, .05, .075, .1167, .165, .2167), tol=180)
if veut('suite'):                                                               # rafale : ouvre, puis A et B en boucle, puis fin. Memes temps que le coup seul : degats a 0,05, coup jusqu'a 0,1167, arrivee a 0,2167
    # le corps reste fendu vers l'avant : bassin, pieds et tete ne bougent presque plus, les epaules et le bras font le va-et-vient
    E = dict(G, b=(.012, -.23, -.255), bas=(8, 23, -2), te=(0, 9, 0), pg=(.12, -.74, 0, 4, 0), pd=(-.17, .33, .015, -32, 50), dl=(35, 50, 10), cg=(.9, .5, -.3))
    GA = regle('dague', dict(E, bas=(13, 23, -2), bu=(40, 38, -6), ep=(24, 0, -10, 0), ar=(.13, -.40, -.20), axe=(.55, -.84, .04), avant=(.84, .55, 0), cd=(-.8, -.1, -.6), mr=(.36, .16, -.16), dg=(.5, -.4, -.5)), 30)   # bras replie a gauche : depart de A, arrivee de B
    DR = regle('dague', dict(E, bas=(3, 23, -2), bu=(-26, 37, 2), ep=(-10, 2, 12, 0), ar=(-.42, -.18, -.20), axe=(-.55, -.83, .06), avant=(.83, -.55, 0), cd=(-.8, .8, -.3), mr=(.26, -.26, -.16), dg=(-.2, -.8, .2)), 30)     # arme a droite : depart de B, arrivee de A
    T_ = (0, .05, .1167, .2167)
    coup('dague', 'Dague-ouvre', G, [                                           # le grand geste du coup seul, mais il reste engage au lieu de revenir en garde
        (.0133, dict(bas=(-40, 1, 5))),
        (.0167, dict(b=(-.01, .11, -.265), bu=(-60, 4, 12), ep=(-12, 10, 14, 0), ar=(-.38, .16, -.24), axe=(.02, -1, .12), mr=(.24, -.34, -.10))),
        (.0333, dict(b=(0, -.09, -.25), bas=(-12, 16, 1), pg=(.125, -.62, .05, 4, -10), bu=(-26, 20, 4), ep=(6, 4, 6, 2))),
        (.05, dict(b=(.01, -.25, -.245), bas=(14, 23, -3), bu=(28, 38, -8), te=(0, 9, 0), ep=(26, 0, -10, 0), pg=(.12, -.74, 0, 4, 0), pd=(-.17, .34, .01, -34, 48), ar=(-.09, -.57, -.11), axe=(.03, -1, .08), avant=(.75, -.1, -.65), tol=30, mr=(.38, .14, -.10), dg=(.5, -.5, -.4), cd=(-.9, .3, -.5), cg=(.9, .5, -.3))),
        (.075, dict(b=(.02, -.34, -.265), bas=(28, 29, -6), bu=(54, 48, -15), te=(0, 9, -3), ep=(34, -4, -14, 4), pd=(-.17, .33, .06, -28, 64), ar=(-.04, -.61, -.07), axe=(.0, -1, .03), avant=(.75, -.1, -.65), tol=30, mr=(.24, .42, .02), dg=(.4, .4, -.5), dl=(45, 65, 14))),
        (.1167, dict(b=(.022, -.365, -.27), bas=(31, 31, -7), bu=(60, 52, -18), ep=(34, -5, -14, 5), ar=(-.04, -.61, -.07), axe=(.0, -1, .03), avant=(.75, -.1, -.65), tol=30, pg=(.12, -.74, 0, 4, 0), pd=(-.17, .31, .10, -28, 68), mr=(.20, .46, .06), dg=(.6, .6, -.3), cd=(-.9, .3, -.5), cg=(.9, .5, -.3)))],
        .2167, T_, tol=180, fin=GA)
    coup('dague', 'Dague-a', GA, [                                              # revers, de gauche a droite
        (.05, dict(b=(.012, -.265, -.262), bas=(9, 25, -2), bu=(12, 42, -3), ep=(18, 0, 0, 0), ar=(-.10, -.58, -.12), axe=(.0, -1, .05), avant=(1, 0, 0), tol=30, mr=(.36, .02, -.16))),
        (.1167, dict(bas=(3, 23, -2), bu=(-20, 38, 1), ep=(4, 2, 10, 0), ar=(-.47, -.38, -.13), axe=(-.80, -.60, .04), avant=(.60, -.80, 0), tol=30, mr=(.28, -.24, -.14)))],
        .2167, T_, tol=90, fin=DR)
    coup('dague', 'Dague-b', DR, [                                              # coup droit, de droite a gauche
        (.05, dict(b=(.012, -.265, -.262), bas=(8, 25, -2), bu=(16, 42, -3), ep=(18, 0, -2, 0), ar=(-.10, -.58, -.12), axe=(.0, -1, .05), avant=(1, 0, 0), tol=30, mr=(.36, .02, -.16))),
        (.1167, dict(bas=(14, 23, -2), bu=(42, 38, -6), ep=(30, 0, -12, 0), ar=(.16, -.52, -.13), axe=(.74, -.67, .04), avant=(.67, .74, 0), tol=30, mr=(.36, .20, -.14)))],
        .2167, T_, tol=90, fin=GA)
    for nom, P in (('Dague-fin-a', DR), ('Dague-fin-b', GA)):                   # retour court, une fois la rafale finie : un seul pas en arriere
        coup('dague', nom, P, [(.02, dict(pg=(.12, -.74, 0, 4, 0))), (.09, dict(pg=(.125, -.60, .04, 4, -7)))], .2, (0, .2), fin=G)
