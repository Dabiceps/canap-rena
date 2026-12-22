def ruban(P, z0, z1, e, k=.004):
    """Anneau entre deux hauteurs ; e = distance a la surface."""
    return e
# ------------------------------------------------------------------ haut croise sans manches : pan gauche par-dessus le droit
PLH = plis([  # (angle : 0 devant, + vers sa gauche)
    (.95, 1.50, .12, 1.13, .020, .013, .011), (.75, 1.46, -.10, 1.12, .016, .012, .010), (1.25, 1.44, .55, 1.10, .024, .015, .012), (1.45, 1.36, 1.00, 1.09, .016, .013, .011), (-.95, 1.48, -.42, 1.13, -.018, .013, .010), (-1.25, 1.42, -.75, 1.09, -.022, .015, .012), (-1.50, 1.36, -1.15, 1.10, -.014, .013, .011),
    (.30, 1.26, .85, 1.17, -.010, .011, .009), (-.30, 1.24, -.95, 1.16, .012, .011, .009), (1.30, 1.22, 1.85, 1.15, .010, .012, .010), (-1.35, 1.22, -1.9, 1.14, -.010, .012, .010),
    (2.2, 1.50, 2.75, 1.12, .020, .015, .012), (-2.2, 1.50, -2.75, 1.12, -.020, .015, .012), (2.65, 1.46, 3.0, 1.14, .012, .012, .009), (-2.65, 1.44, -2.95, 1.12, -.012, .012, .009), (2.1, 1.30, 2.9, 1.18, -.014, .013, .010), (-2.1, 1.28, -2.8, 1.17, .014, .013, .010)], .16); PLH0 = PLH; PLH = lambda a, z: 1.45 * PLH0(a, z)
HAU = [(1.045, .152, -.108, .108), (1.085, .156, -.116, .113), (1.125, .166, -.128, .120), (1.170, .168, -.130, .122), (1.250, .172, -.133, .122), (1.330, .184, -.144, .127), (1.400, .192, -.148, .131), (1.460, .190, -.138, .128), (1.510, .176, -.106, .114), (1.548, .148, -.076, .098), (1.575, .118, -.052, .088), (1.600, .100, -.04, .08)]
c = Champ((-.29, -.24, .98), (.29, .22, 1.66), .0025, TORSE)
c.u(loft(HAU, 2.5, bout=.004, dep=PLH)); c.u(cap((.05, .040, 1.592), (.172, .016, 1.534), .037, .036), .03, 1)
x, y, z = c.P[..., 0], c.P[..., 1], c.P[..., 2]
col_ = lambda x, z: np.where(z < 1.36, 9, 0)
# bord du col : V profond et croise, qui file sous la ceinture ; nuque ronde
vd = np.where(y < .02, np.minimum((x + .018) * .90 + (z - 1.315) * -.42 , 9), 9)                      # cote gauche du perso (dessus)
vg = np.where(y < .02, np.minimum((-x + .018) * .90 + (z - 1.315) * -.42, 9), 9)
nuq = .098 - np.sqrt((x / 1.0) ** 2 + ((y - .030) / 1.0) ** 2 + ((z - 1.628) / 1.0) ** 2)
ve_ = np.where(z > 1.25, np.minimum((x * -1 + .018) * .90 + (z - 1.333) * .37, (x + .018) * .90 + (z - 1.333) * .37) - np.clip(y + .02, 0, 1) * .9 - np.clip(y - .02, 0, 1) * 1.6, -1); kk = np.clip(.5 + .5 * (ve_ - nuq) / .035, 0, 1); trou = nuq + (ve_ - nuq) * kk + .035 * kk * (1 - kk)                  # > 0 dans l'ouverture
em = .072 - np.sqrt((y - .004) ** 2 + ((z - 1.452) * .74) ** 2); em = np.where(np.abs(x) > .10, em, -1) + np.clip((np.abs(x) - .20) * .25, -.05, .05)   # emmanchures
bord = np.maximum(trou, em); D0 = c.D.copy()
def coque(D, ep): return np.maximum(D, -(D + ep))
c.D = coque(D0, .010); c.coupe(bord, .003); c.coupe(1.05 - z)
HA = c.maille('Haut', 'lin_', TORSE, lis=1)
c.D = coque(D0 - .0045, .017); c.coupe(bord - .001, .003); c.coupe(-bord - .0155, .003); BI = c.maille('Biais', 'biais', TORSE, lis=1)
# pan croise : ourlet en diagonale du V jusqu'a la hanche droite du perso
li = (x + .018) * .90 + (z - 1.315) * -.42; dg = (x * .62 + (z - 1.287) * -.42)                       # > 0 : cote dessus
c.D = coque(D0 - .0040, .012); c.coupe(np.abs(dg + .004) - .0075, .003); c.coupe(y - 0); c.coupe(z - 1.290, .003); c.coupe(1.06 - z); c.maille('Biais pan', 'biais', TORSE, lis=1)
# ------------------------------------------------------------------ echarpe nouee, ceinture de cuir, boucle
def tour(z, a): return z - .010 * np.sin(a + .6)
CI = [(.985, .172, -.124, .130), (1.03, .165, -.123, .124), (1.075, .160, -.121, .118), (1.115, .160, -.121, .116), (1.15, .164, -.124, .118)]
c = Champ((-.24, -.21, .94), (.24, .19, 1.19), .0021, TORSE); x, y, z = c.P[..., 0], c.P[..., 1], c.P[..., 2]; a = np.arctan2(x, -y)
pe = plis([(k * .9 - 3.1, 1.045 + .012 * (k % 3), k * .9 - 1.5, 1.080 + .012 * ((k + 1) % 3), .006 * (-1) ** k, .0065, .0055) for k in range(7)], .15)
c.u(loft(CI, 2.4, dep=lambda a_, z_: pe(a_, z_) + .0055 * np.sqrt(np.clip(1 - ((np.mod((z_ - .010 * np.sin(a_ + .6) - 1.030), .0235) - .01175) / .0125) ** 2, 0, 1)))); zz = z - .010 * np.sin(a + .6); c.coupe(np.maximum(1.030 - zz, zz - 1.1005), .008); c.D = coque(c.D, .02)
EC = c.maille('Echarpe', 'toile2', TORSE)
c.D = np.full(c.n, 1, F); c.u(loft([(z_, r_ + .0115, f - .0115, b + .0115) for z_, r_, f, b in CI], 2.4)); zz = z + .016 * np.sin(a - .5) - 1.057; c.coupe(np.abs(zz) - .0165, .004); c.D = coque(c.D, .012); rai = np.abs(np.abs(zz) - .0125); c.D += .0014 * np.exp(-(rai / .0013) ** 2)
CE = c.maille('Ceinture', 'cuir', TORSE)
bz = 1.057 + .016 * sin(.5); q = c.P - np.array((.012, -.1425, bz - .001), F); bx = lambda hx, hz, r_: vn(np.maximum(np.stack([np.abs(q[..., 0]) - hx + r_, np.abs(q[..., 2]) - hz + r_], -1), 0)) - r_
c.D = np.sqrt(np.maximum(np.abs(np.maximum(bx(.027, .0245, .008), -bx(.0185, .016, .005))), 0) ** 2 * (np.maximum(bx(.027, .0245, .008), -bx(.0185, .016, .005)) > 0) + (np.maximum(np.abs(q[..., 1]) - .002, 0)) ** 2) - .0032
c.u(cap((-.006, -.1455, bz), (.018, -.1465, bz), .0030), .002); c.maille('Boucle', 'metal', TORSE)
# ------------------------------------------------------------------ jupe a pans : devant, derriere, fendue sur les cotes ; ondulations qui s'ouvrent vers le bas
def ond(a_, z_): b_ = sst(1.05 - z_, 0, .20); return b_ * ((.0165 + .006 * (np.abs(a_) > 1.5)) * (np.abs(np.sin(a_ * 3.5 + .3 + .6 * np.sin(a_ * 2))) ** .7 * 2 - 1.2) + .0045 * np.sin(a_ * 13 + 1.7)) + .004 * b_
JU = [(.745, .250, -.205, .186), (.80, .243, -.196, .181), (.88, .230, -.180, .172), (.95, .210, -.158, .158), (1.01, .184, -.134, .137), (1.06, .160, -.118, .120)]
c = Champ((-.32, -.29, .70), (.32, .28, 1.09), .0024, lambda P: inv('Hips', P)); x, y, z = c.P[..., 0], c.P[..., 1], c.P[..., 2]; a = np.arctan2(x, -y)
c.u(loft(JU, 2.2, dep=ond)); D0 = c.D.copy(); aa = np.abs(a); ec = sst(1.03 - z, 0, .26)
fen = np.minimum(np.abs(aa - 1.42) * .19, 9) - .002 - .030 * ec                                      # fente laterale
bas = np.where(aa < 1.42, .800 + .045 * np.clip(aa / 1.42, 0, 1) ** 2 - .035 * np.exp(-((a + .55) / .35) ** 2), .770 + .030 * np.sin(a * 2.2)); b2 = np.minimum(fen, (z - bas) * .95)
c.D = coque(D0, .0065); c.coupe(-b2, .003); c.coupe(z - 1.055); JP = c.maille('Jupe', 'pans', lambda P: inv('Hips', P))
c.D = coque(D0 - .0028, .012); c.coupe(-b2 - .0005, .002); c.coupe(b2 - .0105, .002); c.coupe(z - 1.02); c.maille('Biais jupe', 'biais', lambda P: inv('Hips', P))
# noeud et deux pans d'echarpe sur la hanche droite du perso
c = Champ((-.30, -.27, .50), (-.02, -.06, 1.12), .0021, lambda P: inv('Hips', P)); W = c.P
for P_, w, tw in (([(-.108, -.128, 1.05), (-.128, -.185, .95), (-.128, -.195, .80), (-.158, -.220, .625)], .030, .5), ([(-.120, -.122, 1.05), (-.165, -.170, .98), (-.170, -.178, .87), (-.205, -.190, .735)], .026, -.4)):
    q_ = beze(P_, 16); d = np.full(c.n, 1, F)
    for i in range(15):
        A_, B_ = q_[i], q_[i+1]; T_ = B_ - A_; L_ = np.linalg.norm(T_); T_ /= L_; an = -.62 + tw * (i / 15 - .3); S_ = np.array((cos(an), sin(an), 0)); S_ -= T_ * (S_ @ T_); S_ /= np.linalg.norm(S_); N_ = np.cross(T_, S_); V = W - A_.astype(F); u_ = np.clip(V @ T_.astype(F) / L_, 0, 1); o_ = V @ T_.astype(F) - u_ * L_
        p_, n_ = V @ S_.astype(F), V @ N_.astype(F); g_ = (i + u_) / 15; la = w * (.55 + .55 * g_ ** .7); n2 = n_ - .0055 * np.sin(p_ / la * 4.2 + g_ * 3) * (.4 + g_) ; d = np.minimum(d, np.sqrt(np.maximum(np.abs(p_) - la, 0) ** 2 + np.maximum(np.abs(n2) - .0014, 0) ** 2 + o_ ** 2) - .0024)
    c.u(lambda P: d, .002)
c.u(ell((-.112, -.134, 1.058), (.025, .019, .021), (10, 20, -35)), .006); c.u(ell((-.128, -.132, 1.040), (.017, .015, .018), (0, 40, -35)), .003); c.creuse(chem([(-.128, -.155, 1.068), (-.112, -.160, 1.056), (-.100, -.153, 1.040)], [.002, .003, .002]), .004)
c.maille('Noeud', 'toile2', lambda P: inv('Hips', P))
# ------------------------------------------------------------------ pantalon ample, serre sous le genou, qui blouse
JA = [(.332, .058, -.058, .070), (.350, .066, -.068, .082), (.378, .090, -.094, .110), (.415, .102, -.110, .122), (.470, .103, -.116, .118), (.545, .100, -.118, .108), (.640, .105, -.118, .112), (.760, .110, -.120, .124), (.880, .106, -.114, .126), (.96, .086, -.098, .110), (1.03, .058, -.070, .080)]
PJ = [(-.2, .60, .9, .53, .010, .013, .012), (.35, .55, -.7, .50, -.010, .012, .011), (-.9, .62, -.1, .56, .008, .011, .009), (1.6, .57, 2.6, .53, .010, .014, .013), (-1.6, .56, -2.6, .52, -.010, .014, .013), (2.2, .62, 3.4, .585, .008, .012, .011),
      (.1, .93, .55, .66, .018, .016, .011), (-.5, .92, -.2, .68, -.014, .015, .010), (1.2, .92, .95, .62, .014, .016, .011), (-1.3, .86, -.6, .64, -.018, .014, .011), (2.4, .88, 2.0, .64, .012, .016, .011), (-2.3, .88, -2.5, .66, -.012, .016, .011)] + \
     [(k * .74 - 3.0, .352, k * .74 - 2.85 + .22 * (-1) ** k, .465 + .02 * (k % 3), .006 * (-1) ** k, .0105, .0125) for k in range(9)]
for s in ('.L', '.R'):
    Z = chaine(['UpperLeg' + s, 'LowerLeg' + s], .07); h_ = np.array(matrice('UpperLeg' + s) @ Vector(((.094 if s == '.L' else -.094), 0, .985))); g_ = np.array(matrice('LowerLeg' + s) @ Vector(((.1 if s == '.L' else -.1), 0, .33)))
    c = Champ(np.minimum(h_, g_) - (.17, .19, .04), np.maximum(h_, g_) + (.17, .19, .09), .0029, Z); f = loft(JA, 2.15, cx=.099, bout=.008, dep=plis(PJ, .115)); c.u(cote(f, s)); c.u(lambda P: cote(ell((.075, .062, .905), (.082, .078, .100)), s)(P), .04); c.maille('Pantalon' + s, 'toile', Z)
    # bandes de jambes et d'avant-bras : tours en biais, chacun chevauche le precedent
    def spire(pas, inc, ep): return lambda a_, z_: ep * (np.mod(z_ + inc * np.sin(a_ + 1) + a_ / (2 * pi) * pas, pas) / pas) ** .75 + .0012 * np.sin(a_ * 9 + z_ * 60)
    c = Champ((.03, -.09, .085), (.17, .10, .375), .0018); c.u(loft([(.09, .036, -.040, .048), (.13, .037, -.038, .048), (.19, .042, -.041, .054), (.26, .050, -.046, .066), (.32, .054, -.050, .070), (.37, .052, -.050, .066)], 2.1, cx=.099, bout=.004, dep=spire(.031, .010, .0062)))
    if s == '.R': c.D = c.D[::-1]; c.lo = np.array((-(.03 + (c.n[0] - 1) * c.h), -.09, .085), F)
    c.maille('Bandes jambe' + s, 'bande', os_='LowerLeg' + s)
    c = Champ((.115, -.075, .925), (.255, .08, 1.115), .0016); c.u(loft([(.938, .0285, -.0335, .0305), (.965, .0300, -.0345, .0315), (1.01, .0345, -.0365, .0350), (1.06, .0410, -.0410, .0400), (1.100, .0450, -.0440, .0440)], 2.1, cx=.187, bout=.003, dep=spire(.0235, .008, .0052)))
    if s == '.R': c.D = c.D[::-1]; c.lo = np.array((-(.115 + (c.n[0] - 1) * c.h), -.075, .925), F)
    c.maille('Bandes bras' + s, 'bande', os_='LowerArm' + s)
    # ------------------------------------------------------------------ bottines souples
    c = Champ((.02, -.225, -.01), (.185, .105, .175), .0018); X_, Y_, Z_ = c.P[..., 0], c.P[..., 1], c.P[..., 2]
    def forme(e):
        c.D = np.full(c.n, 1, F); c.u(cap((.100, .022, .150), (.100, .022, .070), .046 + e, .043 + e)); c.u(ell((.099, .034, .046), (.039 + e, .047 + e, .050 + e)), .012); c.u(cap((.100, .000, .072), (.106, -.105, .040), .040 + e, .034 + e), .022); c.u(ell((.107, -.128, .034), (.046 + e, .066 + e, .036 + e), (0, 0, 5)), .018); return c.D.copy()
    D0 = forme(0); c.D = np.maximum(D0, .008 - Z_) - .0022 * np.exp(-((Y_ + .075 + .2 * np.abs(X_ - .103)) / .006) ** 2) - .0020 * np.exp(-((Y_ + .050 + .2 * np.abs(X_ - .103)) / .006) ** 2) * (Z_ > .04); c.coupe(Z_ - .152 - .012 * np.cos((Y_ - .02) * 30), .004)
    def pose_(nom, m):
        lo = c.lo.copy(); D = c.D.copy()
        if s == '.R': c.D = c.D[::-1]; c.lo = np.array((-(lo[0] + (c.n[0] - 1) * c.h), lo[1], lo[2]), F)
        c.maille(nom + s, m, os_='Foot' + s); c.lo = lo; c.D = D
    pose_('Chausse', 'cuir')
    c.D = forme(.0065); c.coupe(Z_ - .021, .004); c.coupe(.000 - Z_, .002); pose_('Semelle', 'semelle')
    c.D = forme(.005); c.coupe(np.abs((Y_ + .062) * .80 + (Z_ - .07) * .60) - .0105, .003); c.coupe(.018 - Z_); d1 = c.D.copy(); c.D = forme(.0055); c.coupe(np.abs(Z_ - .127 - .3 * (Y_ - .02)) - .0110, .003); c.u(lambda P: d1); pose_('Sangles', 'biais')
    c.D = forme(.0035); c.coupe(Y_ + .148 - .35 * np.abs(X_ - .107), .003); c.coupe(.015 - Z_); pose_('Bout', 'semelle')
