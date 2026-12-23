"""Reperes partages par la fabrication (distance_clips.py) et le controle (distance_vues.py) : tenue des armes, instants, contacts."""
from math import radians, pi
from mathutils import Matrix
def pen(a, b): return Matrix.Rotation(radians(b), 4, 'Y') @ Matrix.Rotation(radians(a), 4, 'X')
TENUE = {'arbalete': Matrix(), 'arc': pen(-30, 30), 'disque': pen(10, -30)}      # rotation de l'arme dans la main (HeroWeapon.cs : identite, BowTilt, DiscTilt)
ARME_DE = {'recharge': 'arbalete', 'rattrape': 'disque'}
LACHE = {'arbalete': .0833, 'arc': .80, 'disque': .1167, 'rattrape': .15}         # depart ou arrivee du projectile dans le clip (s)
CARREAUX = (.95, .95, .95)                                                       # recharge : retour des carreaux sur l'arme
V_COURSE = 6.36                                                                  # HeroMotion.RunSpeed
TIRE, ENCOCHE = .43, .02                                                         # arc : course de la corde (m), part deja tiree a l'encoche
def corde(t): return -1 if t < .06 or t > .8001 else TIRE * (ENCOCHE + (1 - ENCOCHE) * max(0, t - .10) / .70)
PAUME_L = (-.028, .0935, -.0226)                                                 # creux de la main gauche, repere de l'os Hand.L
FUT = (.23, 0, .075)                                                              # arbalete : point du fut tenu par la main gauche
def contact(clip, t):
    """Point de l'arme que la main gauche doit toucher a cet instant (repere de l'arme), ou None."""
    if clip in ('garde-arbalete', 'course-arbalete', 'arbalete'): return FUT
    if clip in ('garde-arc', 'course-arc'): return (-.225, 0, -.02)
    if clip == 'arc' and .10 <= t <= .80: return (-.225 - corde(t), 0, -.02)
    return None
