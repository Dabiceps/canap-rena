# ------------------------------------------------------------------ coiffure : grandes lames modelees une par une, fondues nulle part, donc des pointes nettes
c = Champ((-.10, -.13, 1.70), (.10, .135, 1.935), .0018)
c.u(loft([(z, a + .0045, f - .004, b + .0055) for z, a, f, b in CRANE if z > 1.70] + [(1.914, .012, -.010, .022)], 2.2, bout=.004)); x, y, z = c.P[..., 0], c.P[..., 1], c.P[..., 2]
front = 1.852 - .024 * sst(np.abs(x), .040, .066); lim = np.where(y < -.02, front, np.where(y < .028, 1.834 - (y + .02) / .048 * .052, 1.782 - (y - .028) / .06 * .075)); c.coupe((lim - z) * .7, .003)
CAL = c.maille('Calotte', 'cheveu', os_='Head', lis=2)
CC, CR = np.array((0, .006, 1.800)), np.array((.0735, .104, .107))
def sph(q): a, e, r = radians(q[0]), radians(q[1]), q[2] if len(q) > 2 else 1.03; return CC + CR * r * np.array((sin(a) * cos(e), -cos(a) * cos(e), sin(e)))
LV_, LF_ = [], []
def lame(pts, w, e=None, n=26, m=14, plein=.38, tors=0):
    """pts : 4 points (azimut, elevation, rayon) autour du crane ; section en lame avec une arete au milieu, bout en pointe."""
    e = e or w * .42; q = beze([sph(p) for p in pts], n); t = np.linspace(0, 1, n); T_ = np.gradient(q, axis=0); T_ /= np.linalg.norm(T_, axis=1)[:, None]; b0 = sum(len(v) for v in LV_); R_ = []
    la = w * np.where(t < plein, .42 + .58 * np.sin(t / plein * pi / 2), np.clip(1 - ((t - plein) / (1 - plein)) ** 1.7, 0, 1)) + .00015; ep = e * np.where(t < plein, .5 + .5 * np.sin(t / plein * pi / 2), np.clip(1 - ((t - plein) / (1 - plein)) ** 1.9, 0, 1)) + .00012
    for i in range(n):
        N_ = (q[i] - CC) / CR ** 2; N_ = N_ - T_[i] * (N_ @ T_[i]); N_ /= np.linalg.norm(N_); B_ = np.cross(T_[i], N_); a_ = radians(tors) * t[i]; N_, B_ = N_ * cos(a_) + B_ * sin(a_), B_ * cos(a_) - N_ * sin(a_)
        f = np.arange(m) / m * 2 * pi; b = np.cos(f); h = np.where(np.sin(f) >= 0, (1 - np.abs(b) ** 1.25), -.55 * (1 - b * b)); R_.append(q[i] + np.outer(b * la[i], B_) + np.outer(h * ep[i] - (b * la[i]) ** 2 / .17, N_))
    LV_.append(np.concatenate(R_)); LF_.extend([(b0 + i * m + k, b0 + i * m + (k + 1) % m, b0 + (i + 1) * m + (k + 1) % m, b0 + (i + 1) * m + k) for i in range(n - 1) for k in range(m)]); LF_.append(tuple(b0 + k for k in range(m))[::-1]); LF_.append(tuple(b0 + (n - 1) * m + k for k in range(m)))
# dessous d'abord : nuque longue en pointes, cote gauche long jusqu'a la machoire, cote droit court et plaque
for a, e1, w, r in ((116, -56, .020, 1.12), (138, -66, .022, 1.20), (162, -70, .023, 1.30), (186, -70, .023, 1.36), (210, -66, .021, 1.26), (232, -54, .018, 1.14)): lame([(a, 34), (a, 24, 1.24), (a + 3, -16, 1.18), (a + 6, e1, r)], w)
for a, e1, w, r in ((128, -30, .022, 1.44), (152, -40, .025, 1.46), (178, -34, .026, 1.52), (204, -42, .024, 1.44), (228, -26, .021, 1.34)): lame([(a, 56), (a, 48, 1.32), (a + 3, 14, 1.36), (a + 9, e1, r)], w)
for a, e0, e1, w, r in ((62, 30, -58, .0150, 1.13), (76, 32, -44, .0190, 1.22), (98, 34, -52, .0200, 1.26)): lame([(a, e0), (a + 2, e0 - 4, 1.24), (a + 4, -14, 1.24), (a - 2, e1, r)], w)
for e0, w in ((34, .016), (17, .014), (2, .011)): lame([(-64, e0, 1.0), (-82, e0 + 1, 1.12), (-106, e0 - 7, 1.17), (-126, e0 - 20, 1.24)], w, w * .36)
# dessus : la masse part de la raie, passe par-dessus la tete et finit en pointes derriere
lame([(-60, 70), (-100, 84, 1.36), (-148, 56, 1.50), (-154, 14, 1.66)], .028)
lame([(-46, 66), (-84, 66, 1.28), (-112, 44, 1.36), (-130, 6, 1.44)], .023)
lame([(180, 78, 1.05), (176, 66, 1.42), (178, 40, 1.58), (182, 10, 1.78)], .028)
lame([(-30, 72), (40, 86, 1.48), (142, 58, 1.60), (154, 20, 1.82)], .031)
lame([(-12, 74), (62, 74, 1.50), (104, 46, 1.58), (124, 2, 1.70)], .030)
lame([(-20, 72), (52, 80, 1.54), (92, 54, 1.62), (106, 22, 1.72)], .020)
# frange : balayee vers sa gauche, de plus en plus longue
lame([(-28, 72), (42, 70, 1.46), (74, 36, 1.52), (82, -40, 1.36)], .028)
lame([(-28, 66), (18, 62, 1.50), (50, 32, 1.52), (59, -36, 1.26)], .025)
lame([(-30, 62), (-4, 56, 1.46), (26, 30, 1.48), (38, -15, 1.24)], .023)
lame([(-32, 58), (-18, 50, 1.38), (2, 26, 1.38), (13, -6, 1.20)], .015)
lame([(-34, 60), (-40, 52, 1.34), (-30, 26, 1.36), (-14, 0, 1.21)], .012)
lame([(-40, 60), (-54, 50, 1.30), (-62, 20, 1.32), (-57, -30, 1.17)], .018)
lame([(-30, 80), (-10, 92, 1.44), (48, 80, 1.62), (88, 62, 1.72)], .013, .007)
V_ = np.concatenate(LV_); me = bpy.data.meshes.new('Cheveux'); me.from_pydata(V_.tolist(), [], LF_); me.materials.append(M['cheveu']); me.materials.append(M['coupe'])
# LA COUPE : un seul plan en biais traverse toute la coiffure, la matiere change net de chaque cote
bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); pn = Vector((-.62, .16, 1)).normalized(); pc = Vector((0, 0, 1.790)); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=pc, plane_no=pn, dist=1e-6)
for f in bm.faces: f.material_index = 1 if (f.calc_center_median() - pc) @ pn < 0 else 0; f.smooth = True
bm.to_mesh(me); bm.free(); CV = bpy.data.objects.new('Cheveux', me); col.objects.link(CV); R_ = co_(CV).astype(F); pose_co(CV, dire('Head', trapu(R_))); a = me.attributes.new('repos', 'FLOAT_VECTOR', 'POINT'); a.data.foreach_set('vector', R_.ravel()); OBJ.append(CV); log('Cheveux', len(R_))
