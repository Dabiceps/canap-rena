# Copie la base des persos (N, « Taillé au pinceau ») et les outils de la v1, puis ouvre la base aux armes.
import pathlib
here = pathlib.Path(__file__).parent
src = here.parents[1] / 'persos' / 'src'
def cp(p, *reps):
    s = p.read_text(encoding='utf8')
    for a, b in reps:
        assert a in s, a[:60]
        s = s.replace(a, b)
    (here / p.name).write_text(s, encoding='utf8', newline='\n')
cp(src / 'kit.js', ("vec3(1.,.95,.84),.72)", "vec3(1.,.95,.84),.4)"))
cp(src / 'matiere.js')
cp(src / 'base.js',
   (" {const M=align(J.hR,V(...ps.sw)", " if(ps.arme)ps.arme(C,J);else{const M=align(J.hR,V(...ps.sw)"),
   ("if(ps.open){const p=", "if(ps.open&&!ps.arme){const p="),
   ("function fig(", "export function fig("))
cp(src / 'capture.mjs')
cp(src / 'index.html', ("Persos, rendu toon", "Armes v2"))
cp(here.parent / 'src' / 'outils.js')
