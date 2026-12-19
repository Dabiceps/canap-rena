# Copie le kit des persos (docs/art/persos/src) et ajoute ce qu'il faut aux armes : laque brillante, mannequin à pose libre.
import shutil, pathlib
here = pathlib.Path(__file__).parent
src = here.parents[1] / 'persos' / 'src'
for f in ['kit.js', 'persos.js', 'heros.js', 'capture.mjs', 'index.html']:
    shutil.copy(src / f, here / f)

def rep(s, a, b):
    assert a in s, a[:60]
    return s.replace(a, b)

p = here / 'kit.js'
s = p.read_text(encoding='utf8')
s = rep(s, "export function toon(){", "// sp : laque (reflets durs) ; flat : pas de dégradé vertical (armes en repère local)\nexport function toon({sp=0,flat=0}={}){")
s = rep(s, "diffuseColor.rgb*=mix(.72,1.06,smoothstep(0.,1.5,wP.y))*(.91+.17*smoothstep(.35,.65,br));')",
        "diffuseColor.rgb*='+(flat?'1.':'mix(.72,1.06,smoothstep(0.,1.5,wP.y))')+'*'+(sp?'1.':'(.91+.17*smoothstep(.35,.65,br))')+';')")
s = rep(s, "(.4+diffuseColor.rgb);\\n#include <opaque",
        "(.4+diffuseColor.rgb);'+(sp?'vec3 Vd=normalize(vViewPosition),Hd=normalize(Vd+directionalLights[0].direction),Rf=reflect(-Vd,normal);outgoingLight+=vec3(1.,.96,.9)*.75*step(.35,pow(max(dot(normal,Hd),0.),70.))+mix(vec3(.5,.5,.8),diffuseColor.rgb*1.6,.5)*.32*smoothstep(.42,.46,Rf.y)*(1.-smoothstep(.66,.7,Rf.y));':'')+'\\n#include <opaque")
s = rep(s, "this.gl=glow()}", "this.gl=glow()}\n get ms(){return this._ms||(this._ms=toon({sp:1,flat:1}))}")
s = rep(s, "noLine,mat}={})", "noLine,mat,sp}={})")
s = rep(s, "gl?this.gl:this.m)", "gl?this.gl:sp?this.ms:this.m)")
# magie plus saturée : la couleur du joueur doit survivre à la lumière
s = rep(s, "lerp(new T.Color('#fff6e0'),.2)", "lerp(new T.Color('#fff6e0'),.1)")
s = rep(s, "vec3(1.,.95,.84),.72)", "vec3(1.,.95,.84),.5)")
p.write_text(s, encoding='utf8')

p = here / 'heros.js'
h = p.read_text(encoding='utf8') + '''
// mannequin : corps v2 sans relique ni épée, pose libre ; rend le Char et ses articulations
export const mannequin=(w,o,ps,P)=>{const C=new Char(P),who=WHO[w],G=who.f?GF:GM,bare=o===3;const J=body(C,G,{...ps,noHead:1,noBelt:1,noCol:1,noHem:1,noCuff:1,c:{skin:who.skin,top:NIGHT,sleeve:bare?who.skin:NIGHT,pants:NIGHT,boots:o===1?NIGHT2:'#3c3148',glove:'#3c3148',hand:who.skin}});
 for(const[k,f]of[[J.kL,J.fL],[J.kR,J.fR]]){const a=V(f.x,f.y+.1,f.z-.02),t=k.clone().lerp(a,.18),d=a.clone().sub(k).normalize();C.sdf([cap(t,t.clone().addScaledVector(d,.1),.088*G.r,.07*G.r)],CREAM,{cell:.011})}
 head(C,J,G,{...who,hyaw:ps.hyaw||0,hroll:ps.hroll||0});OUTFIT[o](C,G,J);return{C,J}};
'''
p.write_text(h, encoding='utf8')
p = here / 'index.html'
p.write_text(rep(p.read_text(encoding='utf8'), 'Persos, rendu toon', 'Armes, rendu toon'), encoding='utf8')
