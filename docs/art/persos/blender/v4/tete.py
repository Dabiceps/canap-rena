"""Peau dense, yeux dessines, sourcils, cils."""
def peau():
    b = dense(PCS['SuperHero_Male'], 3); P, N = b.P, normales(b.P, b.F); X, Y, Z = P.T; A = np.abs(X); T = np.tile(np.array(lin('#e2a27c')[:3]), (len(P), 1))
    def teint(c, w): T[:] = T * (1 - w[:, None]) + np.array(lin(c)[:3]) * w[:, None]
    k = ORI(P); X0, Y0, Z0 = k.T; A0 = np.abs(X0); av = (Y0 < -.03)
    teint('#cf7d62', .45 * cloche(A0, .047, .016) * cloche(Z0, 1.668, .014) * av); teint('#cf7d62', .35 * cloche(A0, 0, .012) * cloche(Z0, 1.664, .010) * av); teint('#cf7d62', .55 * (A0 > .078) * sst(Z0, 1.64, 1.66) * (Z0 < 1.76))
    lv = cloche(A0, 0, .0205) ** .5 * np.exp(-((Z0 - 1.6262) / .0070) ** 4) * av; teint('#b9614f', .60 * np.clip(lv, 0, 1))
    E = SCN['Yeux']; lev = np.zeros(len(P)); d = np.abs(E.R[0] - np.linalg.norm((P - E.C[0]) * E.K, axis=1)); d = np.minimum(d, np.abs(E.R[0] - np.linalg.norm((P - E.C[1]) * E.K, axis=1)))
    b.T = T; b.dy = d; b.k = k; return b
def ORI(P):
    """Revient aux cotes d'origine de la tete (avant agrandissement) pour placer les traits."""
    dz = (REG['jambes'] - 1) * .95; zc = 1.585 + dz; Q = P.copy(); h = REG['tete']; Q[:, 0] /= h; Q[:, 1] /= h; Q[:, 2] = (Q[:, 2] - zc) / h + 1.585; return Q
E_ = dense(PCS['Eyes'], 3); E_.mat = 'oeil'; g_ = E_.P[:, 0] > 0; E_.C = [(E_.P[g].min(0) + E_.P[g].max(0)) / 2 for g in (g_, ~g_)]; r_ = (E_.P[g_].max(0) - E_.P[g_].min(0)) / 2; E_.R = [r_.mean()]; E_.K = r_.mean() / r_
u_ = np.where(g_[:, None], E_.P - E_.C[0], E_.P - E_.C[1]) * E_.K; IRX = .0010; E_.uv2 = np.stack([(u_[:, 0] - np.where(g_, -IRX, IRX)) / E_.R[0], (u_[:, 2] - .0012) / E_.R[0], np.where(u_[:, 1] < 0, 1, 0)], 1); SCN['Yeux'] = E_
print('oeil', E_.C[0], r_)
PO = peau(); SCN['Peau'] = PO
S_ = dense(PCS['Eyebrows'], 2); S_.mat = 'poil'; S_.T = np.tile(np.array(lin('#2b1a26')[:3]), (len(S_.P), 1)); SCN['Sourcils'] = S_

def ruban(nom, C, w, dehors, ep, coul, mat='poil'):
    """Trait en relief pose le long d'une courbe : section en amande."""
    n = len(C); T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; N = dehors - (dehors * T).sum(1)[:, None] * T; N /= np.linalg.norm(N, axis=1)[:, None]; B = np.cross(N, T); m = 10; a = np.linspace(0, 2 * np.pi, m, endpoint=False); P = (C[:, None] + B[:, None] * (np.cos(a)[None, :, None] * w[:, None, None] / 2) + N[:, None] * (np.sin(a)[None, :, None] * np.minimum(ep, w)[:, None, None] / 2)).reshape(-1, 3)
    F = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(n - 1) for j in range(m)]; W = np.zeros((len(P), len(NOMS))); W[:, IX['Head']] = 1; q = Piece(P, np.array(F), W, mat); q.T = np.tile(np.array(lin(coul)[:3]), (len(P), 1)); SCN[nom] = q
for i, (c, cote) in enumerate(((E_.C[0], 1), (E_.C[1], -1))):                    # cils du haut et trait du bas, sur le bord des paupieres
    U = (PO.P - c); de = np.linalg.norm(U * E_.K, axis=1) - E_.R[0]; x = U[:, 0] * cote; L = np.linspace(-.0158, .0178, 40); pr = (np.abs(x) < .021) & (U[:, 1] < -.002)
    for haut in (1, 0):
        q = pr & (np.abs(de) < .0022) & ((U[:, 2] > 0) == bool(haut)); xs, zs, ys = x[q], U[q, 2], U[q, 1]; bx = np.linspace(-.017, .0185, 24); K = []
        for a, b in zip(bx, bx[1:]):
            s = (xs >= a) & (xs < b)
            if s.sum() > 2: j = np.argsort(zs[s] * (1 if haut else -1))[:3]; K.append(((a + b) / 2, zs[s][j].mean(), ys[s][j].mean()))
        K = np.array(K); t = K[:, 0] / .018; pz, py = np.polyfit(t, K[:, 1], 5), np.polyfit(t, K[:, 2], 4); l = np.linspace(K[0, 0], K[-1, 0], 40); C = np.stack([l, np.polyval(py, l / .018), np.polyval(pz, l / .018)], 1); s = np.linspace(0, 1, 40)
        if haut: C = np.concatenate([C, C[-1] + np.outer(np.linspace(.15, 1, 8), (.0042, .0030, .0010))]); s = np.linspace(0, 1, 48); w = .0008 + .0034 * sst(s, 0, .55) * (1 - sst(s, .80, 1.0)); C[:, 2] += w * .28
        else: w = .0002 + .0009 * sst(s, .25, .8) * (1 - sst(s, .93, 1))
        d = C / np.linalg.norm(C, axis=1)[:, None]; C = C + d * (.0011 if haut else .0004); C[:, 0] *= cote; d[:, 0] *= cote; ruban(f"{'Cil' if haut else 'Bas'}{i}", c + C, w, d, .0016, '#1d1019' if haut else '#7a4038')
