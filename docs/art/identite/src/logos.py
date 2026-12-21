# uv run --no-project --with fonttools --with skia-pathops --with shapely python logos.py   -> ../logos/*.svg
# Lettres tirées de polices libres (OFL), puis étirées, coupées et déplacées. Tout est en tracés : aucune police à installer.
import math,os
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont as inst
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.basePen import BasePen
import pathops
H=os.path.dirname(os.path.abspath(__file__));OUT=os.path.join(H,'..','logos');os.makedirs(OUT,exist_ok=True)
J=['#D8403A','#2F7FE0','#F2B91E','#2FB58A']
def font(n,**ax):
    f=TTFont(os.path.join(H,'polices',n+'.ttf'));return inst(f,ax) if ax else f
class Flat(BasePen):  # tout en petits segments, pour pouvoir déformer ; y vers le bas, hauteur de capitale = 1
    def __init__(s,gs,k):super().__init__(gs);s.k=k;s.c=[]
    def p(s,q):return(q[0]*s.k,-q[1]*s.k)
    def _moveTo(s,q):s.c.append([s.p(q)])
    def _lineTo(s,q):
        a=s.c[-1][-1];b=s.p(q);n=max(1,int(math.dist(a,b)/.08))
        s.c[-1]+=[(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n) for i in range(1,n+1)]
    def _curveToOne(s,b,c,d):
        a=s.c[-1][-1];b,c,d=map(s.p,(b,c,d))
        for i in range(1,17):
            t=i/16;u=1-t;s.c[-1].append(tuple(u**3*a[j]+3*u*u*t*b[j]+3*u*t*t*c[j]+t**3*d[j] for j in(0,1)))
    def _closePath(s):s._lineTo((s.c[-1][0][0]/s.k,-s.c[-1][0][1]/s.k))
def lettre(f,ch):
    gs=f.getGlyphSet();n=f.getBestCmap()[ord(ch)];k=1/f['OS/2'].sCapHeight if getattr(f['OS/2'],'sCapHeight',0) else 1/700
    p=Flat(gs,k);gs[n].draw(p);return p.c,gs[n].width*k
def poly(cs):
    p=pathops.Path()
    for c in cs:
        p.moveTo(*c[0]);[p.lineTo(*q) for q in c[1:]];p.close()
    return p
def simp(p):p.simplify(fix_winding=True);return p
def mot(f,t,esp=0,fn=lambda q,i:q):  # fn(point, numéro de lettre)
    x=0;o=[]
    for i,ch in enumerate(t):
        cs,w=lettre(f,ch);o.append(simp(poly([[fn((a+x,b),i) for a,b in c] for c in cs])));x+=w+esp
    return o,x-esp
def maps(p,fn):
    return poly([[fn(q) for q in c] for c in pts(p)])
def pts(p):
    r=[]
    for v,a in p.segments:
        if v=='moveTo':r.append([a[0]])
        elif v=='lineTo':
            s=r[-1][-1];n=max(1,int(math.dist(s,a[0])/.08));r[-1]+=[(s[0]+(a[0][0]-s[0])*i/n,s[1]+(a[0][1]-s[1])*i/n) for i in range(1,n+1)]
        elif v=='qCurveTo':r[-1]+=list(a)
        elif v=='curveTo':r[-1]+=list(a)
    return r
def un(ps):
    r=pathops.Path()
    for p in ps:r=pathops.op(r,p,pathops.PathOp.UNION)
    return r
diff=lambda a,b:pathops.op(a,b,pathops.PathOp.DIFFERENCE)
inter=lambda a,b:pathops.op(a,b,pathops.PathOp.INTERSECTION)
def rot(cx,cy,d,dx=0,dy=0,k=1):
    c,s=math.cos(math.radians(d)),math.sin(math.radians(d));return lambda q:(cx+dx+k*((q[0]-cx)*c-(q[1]-cy)*s),cy+dy+k*((q[0]-cx)*s+(q[1]-cy)*c))
dep=lambda dx,dy,k=1:lambda q:(q[0]*k+dx,q[1]*k+dy)
def box(p):return p.bounds
def d(p,k=100):
    o=[]
    for v,a in p.segments:
        s=' '.join(f'{x*k:.1f},{y*k:.1f}' for x,y in a)
        o.append({'moveTo':'M','lineTo':'L','qCurveTo':'Q','curveTo':'C','closePath':'Z','endPath':''}[v]+s)
    return ''.join(o)
# a : violet du sommeil ; b : bleu de pierre ; c : le morceau saisi
VERS={'couleur-sombre':('#F4EFE6',J,dict(a='#9A90DC',b='#A9BBDD',c='#FF7566',feu='#FF8A1F',v1='#B45CFF',v2='#7B3FC4',v3='#4B2A86',glace='#86E6FF',foudre='#B45CFF')),'couleur-clair':('#1B1528',J,dict(a='#6C61B4',b='#34426F',c='#D8403A',feu='#D95F00',v1='#7A2BD6',v2='#A673E6',v3='#D0B5F4',glace='#1583B5',foudre='#7A2BD6')),'noir':('#000000',['#000000']*4,{}),'blanc':('#FFFFFF',['#FFFFFF']*4,{})}
def sort(nom,parts,marge=.12,carre=False):  # parts : [(tracé, rôle)] ; rôle = 'e' encre ou 0..3 joueur
    bs=[box(p) for p,_ in parts];x0,y0,x1,y1=min(b[0] for b in bs),min(b[1] for b in bs),max(b[2] for b in bs),max(b[3] for b in bs)
    if carre:
        c=max(x1-x0,y1-y0);x0-=(c-x1+x0)/2;y0-=(c-y1+y0)/2;x1,y1=x0+c,y0+c
    m=marge*(y1-y0);vb=' '.join(f'{v*100:.1f}' for v in(x0-m,y0-m,x1-x0+2*m,y1-y0+2*m))
    for v,(e,j,_) in VERS.items():
        s=''.join(f'<path fill="{e if r=="e" else j[r] if type(r) is int else _.get(r,e)}" d="{d(p)}"/>' for p,r in parts)
        open(os.path.join(OUT,f'{nom}-{v}.svg'),'w',encoding='utf-8').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}">{s}</svg>')

# ---------- SURSAUT
AL=font('anybody',wdth=150,wght=900);AS=font('anybody',wdth=50,wght=900)
def s1():
    bas,w=mot(AL,'SUR',.02,lambda q,i:(q[0]*.78,q[1]*.34));w*=.78
    g=w+.05;haut,wh=mot(AS,'SAUT',.03)
    def saut(q):
        t=q[0]/wh;h=1.0+.62*t**1.6;x=g+q[0]*1.06;y=q[1]*h;return(x-y*.10,y)
    haut=[maps(p,saut) for p in haut]
    sort('sursaut-1',[(p,'a') for p in bas]+[(p,'e') for p in haut])
    # icône : un S couché, un S debout
    b,_=mot(AL,'S',0,lambda q,i:(q[0]*.62,q[1]*.34));h,_=mot(AS,'S',0,lambda q,i:(q[0]*1.45,q[1]*1.55))
    x=box(b[0])[2]+.06-box(h[0])[0];sort('sursaut-1-icone',[(b[0],'a'),(maps(h[0],lambda q:(q[0]+x-q[1]*.1,q[1])),'e')],.14,True)
def lisse(K,n=10):  # courbe par les points ; un point à 3 valeurs est un angle net
    o=[]
    for i in range(len(K)-1):
        a,b=K[i],K[i+1];p=K[i-1] if i and len(a)==2 else a;q=K[i+2] if i+2<len(K) and len(b)==2 else b
        for k in range(n):
            t=k/n;o.append(tuple(.5*(2*a[j]+(b[j]-p[j])*t+(2*p[j]-5*a[j]+4*b[j]-q[j])*t*t+(3*a[j]-p[j]-3*b[j]+q[j])*t**3) for j in(0,1)))
    return o+[K[-1][:2]]
def oeil():  # le dormeur, couché de profil ; quatre rêves lui sortent du front, en couronne
    V=[(.02,0,1),(-.07,.28),(.08,.60),(.42,.84),(.80,.90),(1.04,.85),(1.16,.75,1),(1.34,.90),(1.50,1.09,1),(1.66,1.05),(1.74,.84,1),(1.86,.92),(1.97,.86),(1.97,.755,1),(2.07,.83),(2.17,.75),(2.17,.60,1),(2.32,.69),(2.48,.62),(2.52,.45),(2.40,.26),(2.30,.10),(2.34,0,1)]
    f=lambda q:(q[0],-q[1]);tete=poly([[f(q) for q in lisse(V)]])
    oe=lisse([(1.30,.66,1),(1.15,.55),(1.12,.38),(1.22,.22,1)]);oi=lisse([(1.22,.22,1),(1.04,.36),(1.06,.60),(1.30,.66,1)])
    tete=diff(tete,poly([[f(q) for q in oe+oi]]));halo=poly([[(lambda q:(q[0]*1.0,q[1]-.07))(f(q)) for q in lisse(V)]+[(2.3,.3),(0,.3)]]);L=[(tete,'e')]
    for k,(x,b,h,w,c) in enumerate([(.10,.42,.78,.15,-.16),(.36,.66,.98,.17,-.10),(.68,.78,1.06,.17,.02),(.99,.74,.80,.15,.14)]):  # flammes : ventre en bas, pointe qui part
        F=[(x+c*.1,b,1),(x-w,b+h*.22),(x-w*.62+c*.3,b+h*.55),(x+c,b+h,1),(x+w*.55+c*.6,b+h*.62),(x+w*1.05,b+h*.30),(x+c*.1,b,1)]
        L.append((diff(poly([[f(q) for q in lisse(F)]]),halo),k))
    return L
def s2():
    O=oeil();m,w=mot(AL,'SURSAUT',.03,lambda q,i:(q[0]*.62,q[1]*.62));w*=.62
    k=1.0;y=box(un([p for p,_ in O]))[3]*k+.24+.62
    sort('sursaut-2',[(maps(p,dep(w/2-1.12,0,k)),r) for p,r in O]+[(maps(p,dep(0,y)),'e') for p in m])
    sort('sursaut-2-icone',O,.12,True)

# ---------- ARDOISE
BS=font('bigsh',wght=900)
def fente(p,x0,y0,x1,y1,dx,dy,rd,trou):  # coupe le long d'une droite, le morceau de droite glisse et tourne
    ux,uy=x1-x0,y1-y0;n=math.hypot(ux,uy);nx,ny=-uy/n,ux/n;B=20
    A=lambda s,o:(x0+ux/n*s+nx*o,y0+uy/n*s+ny*o)
    g=poly([[A(-B,trou/2),A(B,trou/2),A(B,B),A(-B,B)]]);h=poly([[A(-B,-trou/2),A(B,-trou/2),A(B,-B),A(-B,-B)]])
    return inter(p,g),maps(inter(p,h),rot(x1,y1,rd,dx,dy))
def a1():
    m,w=mot(BS,'ARDOISE',.045);mm=un(m)
    dalle=poly([[(-.24,-1.20),(w*.31,-1.235),(w*.66,-1.19),(w+.22,-1.225),(w+.27,-.5),(w+.21,.20),(w*.52,.235),(w*.2,.19),(-.2,.225),(-.26,-.45)]])
    s=diff(dalle,mm);g,dr=fente(s,w*.70,-1.4,w*.50,.4,.05,.10,4,.035)
    A,B=(g,dr) if box(g)[0]<box(dr)[0] else (dr,g);sort('ardoise-1',[(A,'b'),(B,'c')],.1)
    a,wa=mot(BS,'A',0);b=box(a[0]);cx=(b[0]+b[2])/2
    q=poly([[(cx-.74,-1.26),(cx+.1,-1.24),(cx+.73,-1.27),(cx+.75,-.4),(cx+.72,.25),(cx-.2,.23),(cx-.72,.26),(cx-.75,-.6)]])
    g,dr=fente(diff(q,a[0]),cx+.95,-.95,cx-.12,.42,.08,.10,7,.06);A,B=(g,dr) if box(g)[0]<box(dr)[0] else (dr,g);sort('ardoise-1-icone',[(A,'b'),(B,'c')],.1,True)
def entaille(x0,y0,x1,y1,w,k=.36):  # coup de lame : fin, ventre près du début, pointe longue
    n=24;ux,uy=x1-x0,y1-y0;l=math.hypot(ux,uy);nx,ny=-uy/l,ux/l;f=lambda t:w*(min(1,t/k)**.7 if t<k else ((1-t)/(1-k))**.85)
    a=[(x0+ux*t+nx*f(t)*.62,y0+uy*t+ny*f(t)*.62) for t in[i/n for i in range(n+1)]];b=[(x0+ux*t-nx*f(t)*.38,y0+uy*t-ny*f(t)*.38) for t in[i/n for i in range(n+1)]][::-1]
    return poly([a+b])
def compte():
    T=[]
    for x,y0,y1,l in[(0,-1.12,.16,-.05),(.42,-1.24,.10,-.03),(.84,-1.16,.22,-.06),(1.26,-1.27,.13,-.04)]:  # quatre coups, biseau en haut, pointe en bas
        T.append(poly([[(x-.13,y0+.09),(x+.15,y0),(x+.13+l*.6,y1-.42),(x+l-.02,y1),(x-.14+l*.6,y1-.34)]]))
    b=entaille(-.52,-.16,1.80,-.94,.17,.34);g=entaille(-.80,-.07,2.08,-1.03,.30,.34)
    return [(diff(t,g),i) for i,t in enumerate(T)]+[(b,'e')]
def a2():
    C=compte();m,w=mot(BS,'ARDOISE',.05);k=1.18
    sort('ardoise-2',[(maps(p,dep(.5*k,0,k)),r) for p,r in C]+[(maps(p,dep(2.62,-.02,1.12)),'e') for p in m],.1);sort('ardoise-2-icone',C,.12,True)

# ---------- POUSSE-TOI
DG=font('dela')
def rect(x0,y0,x1,y1):return poly([[(x0,y0),(x1,y0),(x1,y1),(x0,y1)]])
def p1():
    m,w=mot(DG,'POUSSE',-.03);R=[]
    for i,p in enumerate(m):  # chaque lettre pousse la suivante : elles penchent de plus en plus
        s=.06+.055*i;R.append((maps(p,lambda q:(q[0]-q[1]*s+.02*i,q[1])),'e'))
    w=box(R[-1][0])[2];R.append((poly([[(w-.12,-.58),(w+.34,-.64),(w+.34,-.36),(w-.16,-.36)]]),'e'))
    def L(c,x,y,a):
        p=mot(DG,c)[0][0];b=box(p);cx,cy=(b[0]+b[2])/2,(b[1]+b[3])/2;return maps(p,rot(cx,cy,a,x-cx,y-cy))
    R+=[(L('T',w+.86,-.42,17),0),(L('O',w+1.78,-.02,38),0),(L('I',w+2.42,.62,64),0)]
    R.append((rect(-.02,.10,w+.94,.26),'e'));sort('pousse-toi-1',R,.1)
    P=maps(mot(DG,'P')[0][0],lambda q:(q[0]*.86-q[1]*.20,q[1]*1.25));x=box(P)[2];T=maps(L('T',0,0,16),lambda q:(q[0]*1.02+x+.46,q[1]*1.2-.56));sort('pousse-toi-1-icone',[(P,'e'),(T,0),(rect(-.02,.12,x+.34,.36),'e')],.12,True)
def siege():
    # un seul siège, quatre occupants : trois serrés, le quatrième passe par-dessus l'accoudoir
    U=poly([[(-.06,-.62),(.24,-.62),(.24,-.02),(1.62,-.02),(1.62,-.62),(1.92,-.62),(1.92,.34),(1.72,.34),(1.72,.50),(1.50,.50),(1.50,.34),(.36,.34),(.36,.50),(.14,.50),(.14,.34),(-.06,.34)]])
    def corps(x,y,w,h,a,k=0):  # un bloc, deux cornes, deux yeux de mauvaise foi
        c=[(-w/2,0),(-w/2,-h),(-w*.46,-h-.17),(-w*.16,-h+.04),(w*.16,-h+.04),(w*.46,-h-.17),(w/2,-h),(w/2,0)]
        o=[[(s*w*.07,-h+.27),(s*w*.36,-h+.17),(s*w*.36,-h+.30),(s*w*.07,-h+.34)] for s in(1,-1)];f=lambda q:(lambda r:(r[0]+x,r[1]+y))(rot(0,0,a)(q))
        return maps(diff(poly([c]),poly(o)),f)
    return [(U,'e'),(corps(.49,-.07,.42,.80,0),1),(corps(.94,-.07,.42,.94,2),2),(corps(1.385,-.08,.40,.78,4),3),(corps(1.72,-.72,.42,.80,62),0)]
def p2():
    S=siege();m,w=mot(DG,'POUSSE',-.02);k=1.0;x=2.95
    M=[(maps(p,dep(x,-.02,.94)),'e') for p in m];W=x+w*.94
    t,wt=mot(DG,'TOI',-.02);b=box(un(t));h=.40;T=[(maps(p,lambda q:(W-wt*h*1.28+q[0]*h*1.28,.52+q[1]*h)),0) for p in t]
    T.insert(0,(rect(x+.05,.12,W-wt*h*1.28-.10,.52),'e'));sort('pousse-toi-2',S+M+T,.1);sort('pousse-toi-2-icone',S,.12,True)
# ---------- TOUR 2 : party game, sans histoire
def mf():  # MAGES FAUCHÉS : le mot est fauché en plein milieu, le haut part
    m,w=mot(BS,'FAUCHÉS',.05);u=un(m)
    A,B=fente(u,-.2,-.40,w+.2,-.62,.075,-.05,0,.035)
    bas,haut=(A,B) if box(A)[3]>box(B)[3] else (B,A)
    t,wt=mot(BS,'MAGES',.07);k=w/wt*.98
    sort('mages-fauches',[(bas,'e'),(haut,'c')]+[(maps(p,lambda q:(q[0]*k+.10,q[1]*.52-1.44)),'e') for p in t],.1)
    V=[(-.98,.02),(-.60,-.12),(-.50,-.20),(-.30,-.86),(-.10,-1.42),(.12,-1.62),(.52,-1.50),(.30,-1.30),(.32,-.98),(.52,-.22),(.62,-.12),(.98,.02),(.62,.20),(0,.27),(-.62,.20)]  # le chapeau, pointe coupée
    g,h=fente(poly([V]),-1,-.62,1,-.92,.20,-.16,14,.05);bas,haut=(g,h) if box(g)[3]>box(h)[3] else (h,g)
    sort('mages-fauches-icone',[(bas,'e'),(haut,'c')],.12,True)
def sl():  # SORT DE LÀ : le bloc éjecte LÀ
    m,w=mot(DG,'SORT DE',-.03);bl=poly([[(-.22,-1.22),(w+.10,-1.22),(w+.34,-.50),(w+.06,.22),(-.22,.22)]])
    def L(x,y,a,k):
        t,wt=mot(DG,'LÀ',-.02);return [maps(p,lambda q:rot(0,0,a,x,y,k)((q[0]-wt/2,q[1]+.5))) for p in t]
    sort('sort-de-la',[(diff(bl,un(m)),'e')]+[(p,'c') for p in L(w+1.32,-.62,-15,1.12)],.1)
    c=poly([[(-.9,-1.0),(.02,-1.0),(.30,-.28),(-.02,.44),(-.9,.44)]]);z=poly([[(-.62,-.58),(-.14,-.58),(.0,-.28),(-.16,.02),(-.62,.02)]])
    sort('sort-de-la-icone',[(c,'e')]+[(p,'c') for p in L(1.02,-.50,-15,.86)],.12,True)
def choc(x,y,k,m=0):  # éclat d'impact, pointes inégales ; m = marge autour
    R=[(-90,1.0),(-38,.72),(2,.95),(48,.62),(92,.85),(140,.66),(183,.98),(228,.70)];o=[]
    for i,(a,l) in enumerate(R):
        b=(R[(i+1)%8][0]-a)%360;P=lambda t,q:(x+k*q*math.cos(math.radians(t)),y+k*q*math.sin(math.radians(t)));o+=[P(a+6,l*(1+m)),P(a+6+b/2,.36*(1+m*1.7))]
    return poly([o])
def mb():  # MAGE BEEF : deux mots qui se rentrent dedans
    a,w=mot(DG,'MAGE',-.03);b,v=mot(DG,'BEEF',-.03);g=lambda q,s:(q[0]-q[1]*s,q[1])
    A=un([maps(p,lambda q:g((q[0],q[1]),.28)) for p in a]);B=un([maps(p,lambda q:g((q[0],q[1]),-.28)) for p in b])
    B=maps(B,dep(box(A)[2]-box(B)[0]+.10,0));x=(box(A)[2]+box(B)[0])/2
    e=choc(x,-.98,.50);h=choc(x,-.98,.50,.22)
    sort('mage-beef',[(diff(A,h),0),(diff(B,h),1),(e,'e')],.12)
    f=poly([[(-1,-.95),(-.35,-.95),(-.04,-.35),(-.35,.45),(-1,.45)]]);k=maps(f,lambda q:(-q[0],q[1]))
    o=lambda s:poly([[(s*.80,-.46),(s*.36,-.26),(s*.36,-.10),(s*.80,-.22)]]);E=choc(0,-.62,.60);H=choc(0,-.62,.60,.22)
    sort('mage-beef-icone',[(diff(diff(f,H),o(-1)),0),(diff(diff(k,H),o(1)),1),(E,'e')],.12,True)
def cr():  # CANAP'RENA : quatre persos, un canapé, le mot dedans
    S=siege();m,w=mot(DG,'CANAP',-.03);t,v=mot(DG,"'RENA",-.03);k=w/v;x=2.95
    M=[(maps(p,dep(x,-.28,.86)),'e') for p in m]+[(maps(p,dep(x,.52,.86*k)) if 0 else maps(p,lambda q:(x+q[0]*.86*k,.50+q[1]*.66)),'c' if i==0 else 'e') for i,p in enumerate(t)]
    sort('canaprena',S+M,.1);sort('canaprena-icone',S,.12,True)
# ---------- TOUR 5 : Respell, One More Spell, Wand More Time
TIR=[([150,50,100,50,125,50,150],3,'feu'),([50,125,50,150,50,150,75],1,'glace'),([100,150,75,50,150,75,50],5,'foudre'),([75,50,150,125,50,100,125],2,'feu'),([125,75,50,75,100,150,100],4,'glace'),([50,100,125,50,75,125,150],6,'foudre')]
AN={}
def anyb(w):
    if w not in AN:AN[w]=font('anybody',wdth=w,wght=900)
    return AN[w]
HA=[1.30,1.12,1.42,1.18,1.34,1.10,1.24]
def tirage(L,W=5.6,e=.10,n=0,i=0):  # même mot, autres largeurs, toujours la même longueur en tout
    G=[]
    for ch,w in zip('RESPELL',L):
        p=mot(anyb(w),ch)[0][0];b=box(p);G.append((p,b[0],b[2]-b[0]))
    k=(W-e*6)/sum(g[2] for g in G);x=0;o=[]
    for j,(p,x0,w) in enumerate(G):
        h=1.78 if j==i else HA[(j+3*n)%7];o.append(maps(p,lambda q:(x+(q[0]-x0)*k,q[1]*h)));x+=w*k+e
    return o
def rs():
    for n,(L,i,c) in enumerate(TIR):
        sort('respell'+(f'-tirage{n+1}' if n else ''),[(p,c if j==i else 'e') for j,p in enumerate(tirage(L,n=n,i=i))],.1)
    a=mot(anyb(150),'R')[0][0];b=mot(anyb(100),'R')[0][0];a=maps(a,dep(-box(a)[0],0));b=maps(b,dep(-box(b)[0],0))  # un R, deux tirages
    h=lambda q:(q[0]*.80,q[1]*1.3);sort('respell-icone',[(maps(inter(a,rect(-1,-2,4,-.46)),h),'e'),(maps(inter(b,rect(-1,-.42,4,1)),lambda q:(q[0]*.92,q[1]*1.3)),'feu')],.14,True)
def rr(x0,y0,x1,y1,r):  # rectangle arrondi
    o=[]
    for cx,cy,a in((x1-r,y0+r,-90),(x1-r,y1-r,0),(x0+r,y1-r,90),(x0+r,y0+r,180)):o+=[(cx+r*math.cos(math.radians(a+t)),cy+r*math.sin(math.radians(a+t))) for t in range(0,91,15)]
    return poly([o])
def flamme(x,y,k):
    F=[(0,0,1),(-.20,-.10),(-.25,-.30),(-.10,-.50),(-.06,-.74,1),(.10,-.60),(.14,-.46),(.22,-.56,1),(.27,-.30),(.19,-.09),(0,0,1)]
    return poly([[(x+a*k,y+b*k) for a,b in lisse(F)]])
def main_l(x,h):  # la main en L : index levé, pouce à droite, trois doigts repliés, taillée à pans coupés
    f=lambda L:poly([[(x+a,b) for a,b in L]]);o=.032
    I=f([(.02,-.50),(.0,-h+.16),(.10,-h),(.30,-h),(.40,-h+.16),(.42,-.50)])
    P=f([(-.50,-.50),(-.44,-.60),(.42,-.60),(.50,-.46),(.62,-.36),(1.00,-.50),(1.14,-.46),(1.17,-.32),(1.08,-.21),(.72,-.02),(.56,.12),(-.34,.12),(-.50,-.06)])
    L=[f([(-.205-o/2,-.70),(-.205+o/2,-.70),(-.205+o/2,-.16),(-.205-o/2,-.16)]),f([(0-o/2,-.62),(0+o/2,-.62),(0+o/2,-.16),(0-o/2,-.16)]),f([(-.42,-.18),(.10,-.18),(.10,-.18+o),(-.42,-.18+o)])]
    L+=[f([(-.1,-h*.60),(.28,-h*.60),(.28,-h*.60+o),(-.1,-h*.60+o)]),f([(.12,-h+.07),(.28,-h+.07),(.30,-h+.24),(.10,-h+.24)])]  # pli et ongle
    return [diff(un([I,P]),un(L))]
def om():
    s,w=mot(BS,'SPEL',.05);k=1.5;S=[maps(p,dep(0,0,k)) for p in s];W=w*k;t,v=mot(BS,'ONE MORE',.05);z=W/v
    T=[maps(p,dep(0,-k-.13,z)) for p in t];H=k+.13+z;x=W+.62;M=main_l(x,H)
    sort('one-more-spell',[(p,'e') for p in T+S+M]+[(flamme(x+.20,-H-.06,1.0),'feu')],.1)
    M=main_l(0,1.32);sort('one-more-spell-icone',[(p,'e') for p in M]+[(flamme(.20,-1.38,1.0),'feu')],.12,True)
def wbag(x,k=1,l=1.95):  # un W dont le dernier trait est une baguette
    f=lambda L:poly([[(x+a*k,b*k) for a,b in L]])
    W=f([(0,-1),(.36,-1),(.50,-.42),(.64,-1),(.88,-1),(1.02,-.56),(1.13,-.44),(1.02,-.01),(.90,0),(.77,-.50),(.62,0),(.32,0)])
    ux,uy=.30,-1;n=math.hypot(ux,uy);ux/=n;uy/=n;A=lambda s,o:(1.07+ux*s-uy*o,0+uy*s+ux*o)
    b=f([A(0,-.02),A(.50,-.06),A(.50,.23),A(0,.21)]);B=f([A(.55,-.01),A(l,.05),A(l,.13),A(.55,.19)]);t=A(l+.02,.09);return W,b,B,(x+t[0]*k,t[1]*k)
def boucle(x,y,r,w,a0=186,tour=285):  # la traînée de la baguette : un tour complet, encore une fois
    n=48;A=[];B=[]
    for i in range(n+1):
        t=i/n;a=math.radians(a0-tour*t);e=w*(1-t)**.8;c,s=math.cos(a),math.sin(a);A.append((x+(r+e*.5)*c,y+(r+e*.5)*s));B.append((x+(r-e*.5)*c,y+(r-e*.5)*s))
    return poly([A+B[::-1]])
def wm():
    W,b,B,t=wbag(0,1);a,w=mot(DG,'AND',-.03);x=1.50
    g=lambda q:(q[0]+x,q[1]);A=[maps(p,g) for p in a];h=poly([[(t[0]-.08-.1,t[1]),(t[0]+.12,t[1]),(1.50,0),(1.0,0)]])
    R=box(un(A))[2];m,v=mot(DG,'MORE TIME',-.03);z=R/v;M=[maps(p,lambda q:(q[0]*z,q[1]*z*1.12+z*1.12+.12)) for p in m]
    T=lambda t,r,w:boucle(t[0]+.03-r*math.cos(math.radians(186)),t[1]-.05-r*math.sin(math.radians(186)),r,w)
    sort('wand-more-time',[(W,'e')]+[(p,'e') for p in A+M]+[(b,'e'),(B,'e'),(T(t,.40,.22),'foudre')],.1)
    W,b,B,t=wbag(0,1,1.5);sort('wand-more-time-icone',[(W,'e'),(b,'e'),(B,'e'),(T(t,.42,.26),'foudre')],.12,True)
# ---------- TOUR 6 : Respell choisi, trois logos à lettres régulières
def S(p):  # vers shapely, plus solide sur les courbes ; trous par parité
    from shapely.geometry import Polygon
    r=Polygon()
    for c in pts(p):
        if len(c)>3:r=r.symmetric_difference(Polygon(c).buffer(0))
    return r
def Z(g):
    from shapely.geometry.polygon import orient
    L=[x for x in(g.geoms if hasattr(g,'geoms') else[g]) if x.geom_type=='Polygon' and x.area>2e-4]
    return poly([list(c.coords)[:-1] for q in L for q in[orient(q)] for c in(q.exterior,*q.interiors)])
def gras(p,w,rond=0):return Z(S(p).buffer(w,join_style=1 if rond else 2,mitre_limit=3).simplify(.0008))
Sun=lambda m:Z(__import__('shapely').union_all([S(p) for p in m]));Sdiff=lambda a,b:Z(S(a).difference(S(b)));Sinter=lambda a,b:Z(S(a).intersection(S(b)))
def ligne(f,t,esp,g=0,pente=0,sx=1):  # lettres posées bord à bord, même espace partout
    x=0;o=[]
    for ch in t:
        p=mot(f,ch)[0][0]
        if g:p=gras(p,g)
        b=box(p);w=b[2]-b[0];o.append(maps(p,lambda q:((q[0]-b[0])*sx+x-q[1]*pente,q[1])));x+=w*sx+esp
    return o,x-esp
def ruban(C,ep):  # trait de pinceau le long d'une courbe ; ep(t) = épaisseur
    P=lisse(C,14);n=len(P)-1;A=[];B=[]
    for i,(x,y) in enumerate(P):
        a=P[max(0,i-1)];b=P[min(n,i+1)];l=math.dist(a,b) or 1;nx,ny=-(b[1]-a[1])/l,(b[0]-a[0])/l;e=ep(i/n)/2;A.append((x+nx*e,y+ny*e));B.append((x-nx*e,y-ny*e))
    return Z(S(poly([A+B[::-1]])).buffer(0))
def lame():  # la jambe du R file sous tout le mot, comme un coup d'épée
    f=font('reggae');m,w=ligne(f,'RESPELL',.075,.034);b=box(m[0]);x=b[2]
    m[6]=maps(m[6],dep(-.07,0));w-=.07
    def trait(x,bout,h,e):  # une seule courbe, donc aucun creux : la largeur de la jambe, puis une pointe très longue
        P=[(x-.335,-.262),(x+.02,h*1.28),(x+(bout-x)*.34,h*1.42),(bout,h-.24)];A=[];B=[];n=90
        for i in range(n+1):
            t=i/n;u=1-t;q=[u**3*P[0][j]+3*u*u*t*P[1][j]+3*u*t*t*P[2][j]+t**3*P[3][j] for j in(0,1)];v=[3*u*u*(P[1][j]-P[0][j])+6*u*t*(P[2][j]-P[1][j])+3*t*t*(P[3][j]-P[2][j]) for j in(0,1)];l=math.hypot(*v);k=e*(1-t**1.5)/2+.001
            A.append((q[0]-v[1]/l*k,q[1]+v[0]/l*k));B.append((q[0]+v[1]/l*k,q[1]-v[0]/l*k))
        return Z(S(poly([A+B[::-1]])))
    R=lambda p,c,h:Sdiff(Sdiff(p,h),poly([[(box(p)[0]+.36,-.19),(9,-.19),(9,1),(box(p)[0]+.36,1)]]))
    c=trait(x,w+.62,.30,.20);h=gras(c,.04)
    sort('respell-lame',[(R(p,c,h) if i<1 else Sdiff(p,h),'e') for i,p in enumerate(m)]+[(c,'feu')],.16)
    q=gras(mot(f,'R')[0][0],.05);x=box(q)[2];c=trait(x,x+.85,.26,.24);sort('respell-lame-icone',[(R(q,c,gras(c,.05)),'e'),(c,'feu')],.1,True)
def echo():  # le mot file et laisse trois images derrière lui
    f=font('racing')
    def pile(m,dx,g):
        u=Sun(m);L=[];oc=gras(u,g);d=0
        for i,c in enumerate(('v1','v2','v3')):
            d+=dx*(1-.18*i);p=maps(u,dep(-d,0));L.append((Sdiff(p,oc),c));oc=Sun([oc,gras(p,g)])
        return L+[(u,'e')]
    m,w=ligne(f,'RESPELL',.06,.02,.08);sort('respell-echo',pile(m,.115,.018),.14)
    sort('respell-echo-icone',pile(ligne(f,'R',0,.04,.08)[0],.17,.026),.1,True)
def coupe():  # une seule coupe en travers du mot, le bas prend le sort
    f=font('dela')
    def deux(u,x0,y0,x1,y1,dx):
        n=math.dist((x0,y0),(x1,y1));t=((x1-x0)/n,(y1-y0)/n);haut=poly([[(x0-9*t[0],y0-9*t[1]),(x1+9*t[0],y1+9*t[1]),(x1+9*t[0],-9),(x0-9*t[0],-9)]])
        A=Sinter(u,haut);B=Sdiff(u,haut);o=.022;return[(maps(A,dep(dx*t[0]+o*t[1],dx*t[1]-o*t[0])),'e'),(maps(B,dep(-dx*t[0]-o*t[1],-dx*t[1]+o*t[0])),'glace')]
    m,w=ligne(f,'RESPELL',.05,0,.14);sort('respell-coupe',deux(Sun(m),0,-.20,w,-.66,.045),.12)
    # les deux moitiés, remises à leur place d'avant la coupe, pour l'animation (logo.js)
    import json
    n=math.hypot(w,.46);t=(w/n,-.46/n);(A,_),(B,_)=deux(Sun(m),0,-.20,w,-.66,.045);dv=lambda k:dep(-k*(.045*t[0]+.022*t[1]),-k*(.045*t[1]-.022*t[0]))
    b=box(Sun(m));open(os.path.join(H,'logo.js'),'w',encoding='utf-8').write('// écrit par logos.py : moitiés du logo avant la coupe, 100 unités = hauteur des lettres\nconst LOGO='+json.dumps(dict(haut=d(maps(A,dv(1))),bas=d(maps(B,dv(-1))),mot=d(Sun(m)),t=[round(v,4) for v in t],p0=[0,-20],w=round(w*100,1),box=[round(v*100,1) for v in b]))+';\n')
    r=ligne(f,'R',0,0,.14)[0][0];sort('respell-coupe-icone',deux(r,0,-.22,box(r)[2],-.60,.05),.1,True)
import sys
for f in((lame,echo,coupe) if '6' in sys.argv else (rs,om,wm) if '5' in sys.argv else (s1,s2,a1,a2,p1,p2,mf,sl,mb,cr,rs,om,wm,lame,echo,coupe)):f()
print(len(os.listdir(OUT)),'svg')
