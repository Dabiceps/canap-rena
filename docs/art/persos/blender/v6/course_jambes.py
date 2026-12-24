"""Jambes de la course commune, refaites le 2026-12-24 : foulee courte et vive (0,60 s le cycle au lieu de 0,93 s), appui bref sous le corps, pied
arriere qui remonte vers la fesse, genou avant qui monte. Le haut du corps reste celui de la course d'avant, reechantillonne.
blender -b --factory-startup heros-jeu.blend -P v6/course_jambes.py [-- images <dossier>]      puis relancer la course de chaque arme.
Phases d'appui inchangees : 0,04 pied gauche, 0,54 pied droit. V = vitesse du pied pose, celle de HeroMotion.RunSpeed."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from melee_base import *
V, N, IPS = 6.36, 36, 60; T = N / IPS; APPUI = .20; FOULEE = V * T                  # metres par tour
# phase depuis l'appui : place de l'avant du pied (y, devant = negatif ; hauteur), talon leve (degres)
Y0 = -.34; Y1 = Y0 + FOULEE * APPUI
CLES = [(0, Y0, 0, 4), (.10, Y0 + FOULEE * .10, 0, 2), (APPUI, Y1, 0, 52), (.29, .56, .20, 84), (.40, .50, .42, 104), (.54, .22, .47, 88), (.66, -.17, .36, 48), (.78, -.47, .25, 14), (.89, -.55, .115, -8), (1, Y0, 0, 4)]
def hermite(X, P, D):
    def f(x):
        i = min(max(int(np.searchsorted(X, x, 'right')) - 1, 0), len(X) - 2); h = X[i + 1] - X[i]; u = (x - X[i]) / h
        return (2 * u**3 - 3 * u * u + 1) * P[i] + (u**3 - 2 * u * u + u) * h * D[i] + (3 * u * u - 2 * u**3) * P[i + 1] + (u**3 - u * u) * h * D[i + 1]
    return f
X = [c[0] for c in CLES]
def canal(j, bouts=None):
    P = [c[j] for c in CLES]; n = len(P); D = [(P[(i + 1) % (n - 1)] - P[i - 1 if i else n - 2]) / ((X[i + 1] if i < n - 1 else X[1] + 1) - (X[i - 1] if i else X[n - 2] - 1)) for i in range(n)]
    if bouts: D = [bouts.get(i, d) for i, d in enumerate(D)]
    return hermite(X, P, D)
# au sol, le pied recule exactement a V ; il se pose et part a cette vitesse
fy, fz, ft = canal(1, {0: FOULEE, 1: FOULEE, 2: FOULEE, len(X) - 1: FOULEE}), canal(2, {0: 0, 1: 0, 2: .6, len(X) - 1: -.9}), canal(3)
def pied(c, u):
    p = (u - (.04 if c == '.L' else .54)) % 1; s = 1 if c == '.L' else -1
    return (s * (.085 + .02 * sin(pi * min(1, max(0, (p - APPUI) / (1 - APPUI))))), fy(p), max(0, fz(p)) if p > APPUI else 0, s * 4, ft(p))
def refaire():
    C = lire_course(); n0 = len(C) - 1; zb = float(np.mean([c['Hips'][1].z for c in C[:-1]])) - RESTE['Hips'].translation.z; yb = float(np.mean([c['Hips'][1].y for c in C[:-1]])) - RESTE['Hips'].translation.y
    print('VERIF ancien bassin : hauteur', round(zb, 3), 'avance', round(yb, 3)); R = []
    for i in range(N + 1):
        u = (i % N) / N; x = u * n0; a, w = int(x), x - int(x); q = lambda o: C[a][o][0].slerp(C[(a + 1) % n0][o][0] if C[a][o][0].dot(C[(a + 1) % n0][o][0]) > 0 else -C[(a + 1) % n0][o][0], w)
        S = Sq(); un, de = 2 * pi * (u - .04), 4 * pi * (u - .04)
        # le corps est au plus bas au milieu de l'appui, au plus haut en vol ; la hanche de la jambe qui monte avance, celle en l'air descend un peu
        h = tour((13 * cos(un - .75), 4 + 3 * cos(de - 1.4), -5 * sin(un + .1))); S.met('Hips', h, RESTE['Hips'].translation + Vector((.012 * sin(un + .2), yb, -.085 - .040 * cos(de - 1.4))))
        for o in ('Spine', 'Chest', 'Neck', 'Head') + tuple(m + c for c in ('.L', '.R') for m in ('Shoulder', 'UpperArm', 'LowerArm', 'Hand')): S.met(o, q(o))
        k = dict(pg=pied('.L', u), pd=pied('.R', u)); bas = jambes(S, k); S.ferme('.R', SERRE); S.ferme('.L', (50, 70, 14)); R.append((S, bas))
    print('VERIF bassin baisse faute de jambe (m), pire', round(max(b for _, b in R), 3), [i for i, r in enumerate(R) if r[1] > .005]); return [r[0] for r in R]
if __name__ == '__main__':
    L = refaire(); W = lambda n: [s.M[n].translation for s in L]
    for c in ('.L', '.R'):
        p = W('Toes' + c); z0 = min(q.z for q in p); g = [(p[(i + 1) % N].y - p[i - 1].y) * IPS / 2 for i in range(N) if max(p[i - 1].z, p[i].z, p[(i + 1) % N].z) < z0 + .012]; print('VERIF pied pose', c, len(g), 'images, vitesse', round(min(g), 2), 'a', round(max(g), 2), 'm/s ; plus haut', round(max(q.z for q in p) - z0, 2))
    cuire('Course', L, IPS)
