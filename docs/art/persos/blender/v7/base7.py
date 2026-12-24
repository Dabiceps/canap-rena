"""Socle des gestes v7 (corps entier, le joueur avance pendant le coup). Reprend v6/melee_base.py et ajoute :
- l'avance : x(t) = L * (1 - (1 - t/T)^2). Dans un coup, pg et pd sont ecrits dans le MONDE (origine : le joueur au debut du coup), tout le reste depuis le joueur. Un pied pose = deux cles egales ; il ne glisse pas.
- la prise inversee : canal inv (0 a 1), la lame tourne de 180 degres dans la main. axe reste la direction du cote du pouce.
- l'apercu : images directes du squelette calcule, sans passer par le FBX. Options : apercu=<dossier> [cam=j,c] [coups=a,b]  ; livre : ecrit les FBX."""
import os, sys; ICI7 = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(ICI7, '..', 'v6'))
import melee_base as B
from melee_base import *
OPT = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
def opt(n, d=None): return next((a.split('=', 1)[1] for a in OPT if a.startswith(n + '=')), d)
LIVRE = 'livre' in OPT; APERCU = opt('apercu'); CLIPS = {}
BASE = dict(BASE, inv=0., tour=0.)                                              # tour : tours rendus a la torsion de l'avant-bras droit, pour retomber sur celle de la pose suivante
_main = Sq.tourne_main; TOUR = [0.]
def tourne_main7(s, c, R3, suite=None):
    r = _main(s, c, R3, suite)
    if c == '.R' and TOUR[0] and suite is not None:
        av, ha = 'LowerArm.R', 'Hand.R'; x = (s.M[av].to_3x3() @ Vector((0, 1, 0))).normalized(); h, p = s.M[av].translation.copy(), s.M[ha].copy(); s.M[av] = Matrix.Translation(h) @ (Matrix.Rotation(pi * TOUR[0], 3, x) @ s.M[av].to_3x3()).to_4x4(); s.M[ha] = p; r = (r[0], abs(degrees(suite['t.R']) + 360 * TOUR[0]))
    return r
Sq.tourne_main = tourne_main7
_bras = B.bras
def bras7(S, k, arme, suite=None):
    TOUR[0] = k.get('tour', 0); r = _bras(S, k, arme, suite); TOUR[0] = 0; i = k.get('inv', 0)
    if i:
        A = S.M['Weapon.R'] @ VERS @ PEN[arme] @ Matrix.Rotation(radians(180 * i), 4, 'Y'); S.M['Weapon.R'] = A @ PEN[arme].inverted() @ VERS.inverted(); r['arme'] = A
    return r
B.bras = bras7; B.COUDE = .30
DEPART = 0.                                                                     # l'avance commence a cet instant du clip (0, sauf pour la lance : apres l'arme)
def avance(t, L, T): u = min(1, max(0, (t - DEPART) / (T - DEPART))); return L * (1 - (1 - u) ** 2)
def pousse(k, d): return {**k, **{p: (k[p][0], k[p][1] + d, *k[p][2:]) for p in ('pg', 'pd')}}
def vers(a): return (sin(radians(a)), -cos(radians(a)))                         # angle vu de haut : 0 devant, + vers la gauche
def ax(a, pente=0): c = cos(radians(pente)); x, y = vers(a); return (x * c, y * c, sin(radians(pente)))
def prise(arme, G, tol=30, **k): return regle(arme, {**{n: v for n, v in G.items() if n not in (('a',) if 'ar' in k else ()) + (('main',) if 'mr' in k else ())}, **k}, tol)
def geste(arme, nom, base, cles, duree, L=0, T=1, tol=0, fin=None, ips=60):
    """Un coup, de la pose base a la pose fin (toutes deux depuis le joueur)."""
    if opt('coups') and nom not in opt('coups').split(','): return
    fin0 = fin or base; fin = pousse(fin0, -L); F = pistes(base, [(t, {n: v for n, v in k.items() if n not in ('ar', 'mr')}) for t, k in cles], duree, fin); lu = lambda t: pousse(lit(F, t), avance(t, L, T))
    cles = [(t, {**k, **{n: v for n, v in depuis_epaules(lu(t), {m: k[m] for m in ('ar', 'mr') if m in k}).items()}}) for t, k in cles]; cles = [(t, {n: v for n, v in k.items() if n not in ('ar', 'mr')}) for t, k in cles]; F = pistes(base, cles, duree, fin)
    if tol:
        A_ = [(0, Vector(base['avant']), Vector(base['cd']).normalized())]
        for t, k in cles:
            if 'a' in k or 'axe' in k: b = aise(lu(t), arme, k.get('tol', tol), A_[-1][1:3], k.get('vrille', .8)); A_.append((t, b[0], b[1]))
        A_.append((duree, Vector(fin['avant']), Vector(fin['cd']).normalized())); F['avant'] = pchip([x[0] for x in A_], [x[1] for x in A_]); F['cd'] = pchip([x[0] for x in A_], [x[2] for x in A_])
        if base['g']:
            G_ = [(0, Vector(base['cg']).normalized())]
            for t, k in cles:
                if 'a' in k or 'axe' in k or 's' in k: G_.append((t, coude_gauche(lu(t), arme, G_[-1][1])))
            G_.append((duree, Vector(fin['cg']).normalized()))
    n = int(round(duree * ips)); tps = [i / ips for i in range(n + 1)]; tps[-1] = duree; K = [lu(x) for x in tps]
    if base['g']: suit_coude(K, tps, G_, arme)
    if tol: coude_droit(K, tps, [(x[0], x[2]) for x in A_])
    su = {}; R = [B.corps(k, arme, su) for k in K]; dit(nom, R, ips); X = [avance(t, L, T) for t in tps]; garde_clip(arme, nom, R, X, K, ips)
def coude_droit(K, tps, cles):
    '''Coude droit entre deux cles : il tourne autour de la ligne epaule-main, transporte avec elle (comme suit_coude a gauche).'''
    def ligne(k): S = Sq(); tronc(S, k); jambes(S, k); epaules(S, k); return (Vector(k['a']) - S.porte('UpperArm.R').translation).normalized()
    D = [ligne(k) for k in K]; perp = lambda p, d: (p - d * p.dot(d)).normalized()
    for (t0, p0), (t1, p1) in zip(cles, cles[1:]):
        i0, i1 = (min(range(len(tps)), key=lambda i: abs(tps[i] - t)) for t in (t0, t1)); av, ar = {i0: perp(Vector(p0), D[i0])}, {i1: perp(Vector(p1), D[i1])}
        for i in range(i0 + 1, i1 + 1): av[i] = perp(D[i - 1].rotation_difference(D[i]) @ av[i - 1], D[i])
        for i in range(i1 - 1, i0 - 1, -1): ar[i] = perp(D[i + 1].rotation_difference(D[i]) @ ar[i + 1], D[i])
        for i in range(i0, i1 + 1): u = (i - i0) / max(1, i1 - i0); g = math.atan2(D[i].dot(av[i].cross(ar[i])), av[i].dot(ar[i])); K[i]['cd'] = tuple(Quaternion(D[i], g * u * u * (3 - 2 * u)) @ av[i])
def garde_clip(arme, nom, R, X, K, ips):
    CLIPS[nom] = (arme, [r['S'] for r in R], [r['arme'].copy() for r in R], X); bt = BOUT[arme]; P = [r['arme'] @ Vector((0, 0, bt)) for r in R]; t = [r['S'].M['Head'].translation for r in R]
    print('   pointe (angle, portee, haut)', ' '.join(f'{i}:{degrees(math.atan2(p.x, -p.y)):.0f}/{math.hypot(p.x, p.y):.2f}/{p.z:.2f}' for i, p in enumerate(P))); print('   tete cm (devant, haut)', ' '.join(f'{-p.y * 100:.0f}/{p.z * 100:.0f}' for p in t), '; bassin baisse cm', ' '.join(f"{r['bas'] * 100:.0f}" for r in R))
    if arme in ('lance', 'lourde'): print('   main gauche : ecart cm', ' '.join(f"{r['gauche'] * 100:.0f}" for r in R))
    if LIVRE: cuire(nom[0].upper() + nom[1:], CLIPS[nom][1], ips)
def retour(arme, nom, P, G, duree=.2, sens='dg', cles=()):
    """D'une pose tenue a la garde : un pied puis l'autre, ceux qui ont du chemin."""
    c = []; m = duree / 2; D = {p: math.hypot(P['p' + p][0] - G['p' + p][0], P['p' + p][1] - G['p' + p][1]) for p in 'gd'}; b = [p for p in sens if D[p] > .04]
    for i, p in enumerate(b):
        t0, t1 = (0, duree * .9) if len(b) == 1 else (i * m * .9, m + i * m * .9); a, z = P['p' + p], G['p' + p]
        if t0: c.append((t0, {'p' + p: a}))
        c += [((t0 + t1) / 2, {'p' + p: tuple((u + v) / 2 for u, v in zip(a[:2], z[:2])) + (.07, (a[3] + z[3]) / 2, 12)}), (t1, {'p' + p: z})]
    geste(arme, nom, P, sorted(c + list(cles), key=lambda x: x[0]), duree, fin=G, tol=0)
BOUT = dict(legere=1.12, lourde=1.45, dague=.58, lance=1.295)
# ------------------------------------------------------------------ apercu
def scene(arme, out):
    ct = open(os.path.join(ICI7, '..', 'controle.py'), encoding='utf8').read(); g = globals(); g.update(OUT=out, EXP=EXP, R=RIG, H=CH, np=np, pts=None); exec(ct[ct.index('# look proche'):ct.index('def rot(')], g); exec(ct[ct.index('def rendu('):ct.index('for n, L_ in P.items()')], g)
    with bpy.data.libraries.load(os.path.join(PERSO, '..', 'armes', 'blender', 'epee-legere.blend' if arme == 'legere' else 'armes.blend')) as (s, d): d.objects = [dict(legere='EpeeLegere', lourde='EpeeLourde', dague='Dague', lance='Lance')[arme]]
    A = d.objects[0]; sc.collection.objects.link(A)
    def mat(n, col, a=1):
        x = bpy.data.materials.new(n); x.use_nodes = True; t = x.node_tree; t.nodes.clear(); e = t.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (*col, 1); o = t.nodes.new('ShaderNodeOutputMaterial')
        if a < 1: q = t.nodes.new('ShaderNodeMixShader'); q.inputs[0].default_value = a; t.links.new(t.nodes.new('ShaderNodeBsdfTransparent').outputs[0], q.inputs[1]); t.links.new(e.outputs[0], q.inputs[2]); t.links.new(q.outputs[0], o.inputs[0]); x.surface_render_method = 'BLENDED'
        else: t.links.new(e.outputs[0], o.inputs[0])
        return x
    for i, m_ in enumerate(A.data.materials): A.data.materials[i] = mat('arme%d' % i, (.12, .06, .04) if 'oueur' in m_.name else (.62, .70, .80))
    me = bpy.data.meshes.new('sol'); v, f = [], []                              # damier de 50 cm : on voit le pied tenir le sol
    for i in range(-10, 14):
        for j in range(-14, 10):
            if (i + j) % 2: continue
            n = len(v); v += [(i * .5, j * .5, -.004), (i * .5 + .5, j * .5, -.004), (i * .5 + .5, j * .5 + .5, -.004), (i * .5, j * .5 + .5, -.004)]; f.append((n, n + 1, n + 2, n + 3))
    me.from_pydata(v, [], f); so_ = bpy.data.objects.new('sol', me); me.materials.append(mat('sol', (.085, .08, .13))); sc.collection.objects.link(so_)
    tr = bpy.data.objects.new('trace', bpy.data.meshes.new('trace')); tr.data.materials.append(mat('trace', (.9, .95, 1), .30)); sc.collection.objects.link(tr)
    for x in list(sc.collection.all_objects):
        if x.type == 'MESH' and x not in (CH, A, so_, tr): x.hide_render = True
    sc.eevee.taa_render_samples = 6; sc.render.image_settings.file_format = 'PNG'; return A, so_, tr
def raccords(paires):
    for a, b in paires:
        if a in CLIPS and b in CLIPS:
            CLIPS[a][1][-1].bases(); CLIPS[b][1][0].bases(); U, V = CLIPS[a][1][-1].M, CLIPS[b][1][0].M; e = max((degrees(U[n].to_3x3().normalized().to_quaternion().rotation_difference(V[n].to_3x3().normalized().to_quaternion()).angle), n) for n in ORDRE); d = max((U[n].translation - V[n].translation).length * 100 for n in ORDRE); print(f'  raccord {a} -> {b} : {e[0]:.1f} deg ({e[1]}), {d:.1f} cm')
def sauts(lim=55):
    '''Rotation locale de chaque os d'une image a l'autre : ce qui depasse lim degres.'''
    for n_, (_, SS, _, _) in CLIPS.items():
        X = [S.bases() for S in SS]; l = [(round(degrees(X[i][n].to_quaternion().rotation_difference(X[i + 1][n].to_quaternion()).angle) if X[i][n].to_quaternion().dot(X[i + 1][n].to_quaternion()) > 0 else degrees((-X[i][n].to_quaternion()).rotation_difference(X[i + 1][n].to_quaternion()).angle)), n, i) for n in ORDRE for i in range(len(X) - 1)]; l = sorted([x for x in l if x[0] > lim], reverse=True); print('  sauts', n_, l[:6])
RECUL = dict(lance=.08)                                                         # la main droite tient 8 cm derriere l'origine du modele : le milieu de l'arme tombe entre les deux mains
def pose_image(S, A, W, arme):
    X = S.bases()
    for n in ORDRE: b = RIG.pose.bones[n]; b.rotation_mode = 'QUATERNION'; b.rotation_quaternion = X[n].to_quaternion(); b.location = X[n].translation if n == 'Hips' else (0, 0, 0)
    A.matrix_world = W @ PEN[arme].inverted() @ Matrix.Translation(PEN[arme] @ Vector((0, 0, RECUL.get(arme, 0))))
CAM = dict(l=(90, 6, (0, -1.0, .95)), i=(25, 50, (0, -.9, .8)), j=(25, 50, (0, -.45, .8)), c=(90, 6, (0, -.45, .95)), f=(-25, 12, (0, -.3, 1.0)), h=(0, 89, (0, -.4, .8)))
def montre(noms=None, foc=None, res=300, pas=1):
    if not APERCU: return
    os.makedirs(APERCU, exist_ok=True); noms = noms or list(CLIPS); arme = CLIPS[noms[0]][0]; A, so_, tr = scene(arme, APERCU); RIG.animation_data_clear(); sc.render.resolution_x = sc.render.resolution_y = res; foc = foc or dict(dague=135, legere=100, lance=78, lourde=70)[arme]; x0 = 0; av = []
    for nom in noms:
        _, SS, WW, X = CLIPS[nom]
        for i in range(0, len(SS)):
            x = x0 + X[i]; so_.location.y = x % 1; bt = BOUT[arme]; q = WW[i]; av.append((q @ Vector((0, 0, bt * .45)) + Vector((0, -x, 0)), q @ Vector((0, 0, bt)) + Vector((0, -x, 0)))); L_ = av[-4:]
            if i % pas: continue
            pose_image(SS[i], A, q, arme); d = Vector((0, x, 0)); v = [p + d for a in L_ for p in a]; tr.data.clear_geometry(); tr.data.from_pydata(v, [], [(2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2) for j in range(len(L_) - 1)]); tr.data.update()
            for c in opt('cam', 'j,c').split(','): rendu(f'{nom}_{c}{i:03d}', *CAM[c], foc)
        x0 += X[-1]
