// Génère docs/design/gdd.html à partir de GDD.md (page publiée en artefact Claude).
// Usage : node tools/gdd-page/build.js   (depuis la racine du projet)
const fs = require("fs");
const path = require("path");
const { marked } = require("marked");

const root = path.resolve(__dirname, "../..");
const md = fs.readFileSync(path.join(root, "GDD.md"), "utf8");

// Découpe : en-tête (avant le premier ##) puis sections ##
const parts = md.split(/^(?=## )/m);
const head = parts.shift();
const sections = parts.map((s) => {
  const title = s.split("\n")[0].replace(/^##\s*/, "").trim();
  const id = "s" + (title.match(/^(\d+)/)?.[1] || title.length);
  return { title, id, body: s.split("\n").slice(1).join("\n") };
});
const decisions = sections.find((s) => /^11\./.test(s.title));
const intro = head.split("\n").filter((l) => !l.startsWith("# ") && l.trim() !== "---").join("\n");

const wrap = (html) =>
  html
    .replace(/<table>/g, '<div class="scroll"><table class="stack">')
    .replace(/<\/table>/g, "</table></div>");
const short = (t) => t.replace(/^(\d+)\.\s*/, "$1 · ").replace(/\s*:.*$/, "");

const nav = sections.map((s) => `<a href="#${s.id}">${short(s.title)}</a>`).join("");
const ordered = decisions ? [decisions, ...sections.filter((s) => s !== decisions)] : sections;
const body = ordered
  .map((s) => `<section id="${s.id}" class="band${s === decisions ? " dec" : ""}"><div class="in"><h2>${s.title}</h2>${wrap(marked.parse(s.body))}</div></section>`)
  .join("");

const hero = `<svg viewBox="0 0 520 330" role="img" aria-label="Arène en blocs vue en iso, quatre joueurs et des sorts">
<defs><linearGradient id="g1" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7ee0d3"/><stop offset="1" stop-color="#4cc3b3"/></linearGradient>
<radialGradient id="glow"><stop offset="0" stop-color="#fff" stop-opacity=".95"/><stop offset=".4" stop-color="#ffd23f" stop-opacity=".8"/><stop offset="1" stop-color="#ffd23f" stop-opacity="0"/></radialGradient></defs>
<g id="arena"></g>
<ellipse cx="300" cy="150" rx="70" ry="40" fill="url(#glow)"/>
<path d="M150 190 Q230 120 300 150" fill="none" stroke="#ff5a4e" stroke-width="7" stroke-linecap="round" opacity=".85"/>
<path d="M150 190 Q230 120 300 150" fill="none" stroke="#fff" stroke-width="2.5" stroke-linecap="round"/>
<path d="M395 210 Q350 245 300 230" fill="none" stroke="#3d7bff" stroke-width="6" stroke-linecap="round" stroke-dasharray="2 12"/>
<g id="chars"></g>
</svg>`;

const html = `<!DOCTYPE html><html lang="fr"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>GDD Arène Canapé</title>
<meta name="claude:search" content="Game design document du jeu Arène Canapé, un roguelite PvP de canapé pour 1 à 4 joueurs en vue isométrique. On y lit la vision, les contrôles, la boucle de rounds, les augmentations, le système anti-snowball de la Couronne et les décisions à prendre. Page longue en sections, avec une illustration d'arène en blocs et des tableaux.">
<link rel="preconnect" href="https://fonts.googleapis.com"><link href="https://fonts.googleapis.com/css2?family=Fredoka:wght@600;700&family=Inter:wght@400;600&display=swap" rel="stylesheet">
<style>
:root{color-scheme:light dark;--bg:light-dark(#fbfaf6,#0f1b1a);--ink:light-dark(#152423,#e8f1ef);--soft:light-dark(#eaf6f3,#16302d);--teal:#1f8f86;--coral:#ff5a4e;--line:light-dark(#d5e4e0,#24413d)}
:root[data-theme=light]{color-scheme:light}:root[data-theme=dark]{color-scheme:dark}
*{box-sizing:border-box;min-width:0}
html{scroll-padding-top:72px}
body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.6 Inter,system-ui,sans-serif;overflow-x:clip}
.band{padding-block:clamp(28px,4vw,56px);padding-left:max(5vw,16px);padding-right:max(5vw,16px)}
.in{max-width:1000px;margin:0 auto}
h1,h2,h3{font-family:Fredoka,Inter,sans-serif;line-height:1.1;margin:0 0 .5em}
h1{font-size:clamp(34px,6vw,52px)}h2{font-size:clamp(26px,3.5vw,36px);color:var(--teal)}h3{font-size:21px;margin-top:1.4em}
p,li{max-width:70ch}
header{background:var(--teal);color:#fff}
header .in{display:grid;grid-template-columns:minmax(0,1fr) minmax(0,1.1fr);gap:24px;align-items:center;max-width:1180px}
header p{color:#e6fbf7;font-size:17px}
header svg{width:100%;height:auto}
.tag{display:inline-block;background:#fff;color:var(--teal);font-weight:600;border-radius:99px;padding:3px 12px;font-size:14px;margin-bottom:14px}
@media(max-width:760px){header .in{grid-template-columns:minmax(0,1fr)}}
nav{position:sticky;top:0;z-index:5;background:var(--bg);border-bottom:1px solid var(--line)}
.scroll{overflow-x:auto}
nav .scroll{display:flex;gap:6px;padding:10px max(5vw,16px);white-space:nowrap}
nav a{flex:none;color:var(--ink);text-decoration:none;font-size:14px;padding:8px 12px;border-radius:99px;background:var(--soft)}
nav a:hover,nav a:focus-visible{background:var(--coral);color:#fff;outline:none}
@media(max-width:900px){nav{position:static}}
section:nth-child(even){background:var(--soft)}
.dec{background:var(--coral)!important;color:#fff}.dec h2{color:#fff}.dec table{background:transparent}.dec td,.dec th{border-color:#ffffff66}
table{border-collapse:collapse;width:100%;font-size:14.5px;margin:1em 0}
th{text-align:left;font-weight:600}
td,th{border-bottom:1px solid var(--line);padding:8px 10px;vertical-align:top}
code{font-size:.9em;background:var(--soft);padding:1px 5px;border-radius:4px;overflow-wrap:anywhere}
.dec code{background:#ffffff33}
pre{overflow-x:auto;background:var(--soft);padding:12px;border-radius:8px}
blockquote{margin:1em 0;padding:4px 16px;border-left:4px solid var(--coral)}
hr{border:0}
footer{font-size:14px;opacity:.75}
@media(max-width:600px){table{font-size:13px}.stack thead{display:none}.stack tr{display:grid;padding-block:10px;border-bottom:1px solid var(--line)}.stack td{display:flow-root;border:0;padding:3px 0;padding-inline-start:8em;text-align:start}.stack td::before{content:attr(data-l);float:inline-start;width:7.5em;margin-inline-start:-8em;white-space:normal;font-weight:600}.stack td:empty{display:none}}
</style><script>new MutationObserver(()=>{for(const c of document.querySelectorAll('.stack td:not([data-l])')){let i=0,p=c;while(p=p.previousElementSibling)i+=p.colSpan;c.dataset.l=c.closest('table').rows[0].cells[i]?.textContent||''}}).observe(document,{childList:true,subtree:true})</script></head><body>
<header class="band"><div class="in"><div><span class="tag">GDD v0.1 · J0 · titre de travail</span><h1>Arène Canapé</h1>${marked.parse(intro)}<p><a href="#${decisions ? decisions.id : ""}" style="color:#fff;font-weight:600">Les décisions à prendre sont juste en dessous ↓</a></p></div>${hero}</div></header>
<nav><div class="scroll">${nav}</div></nav>
<main>${body}</main>
<footer class="band"><div class="in">Généré depuis GDD.md par tools/gdd-page/build.js. La source fait foi.</div></footer>
<script>{
const g=document.getElementById("arena"),c=document.getElementById("chars");
const W=34,H=17,D=16,ox=260,oy=70;
const P=(x,y,z)=>[ox+(x-y)*W,oy+(x+y)*H-z*D];
const top=["#9ee6c9","#8adbbd"],L="#5fae95",R="#4a937d";
let s="";
const holes=new Set(["6,1","6,2","0,6"]),high=new Set(["2,2","2,3","5,5"]);
for(let y=0;y<7;y++)for(let x=0;x<7;x++){
 if(holes.has(x+","+y))continue;
 const z=high.has(x+","+y)?1:0;
 const a=P(x,y,z),b=P(x+1,y,z),cc=P(x+1,y+1,z),d=P(x,y+1,z);
 const f=(p)=>p.join(",");
 s+='<polygon points="'+[a,b,cc,d].map(f).join(" ")+'" fill="'+top[(x+y)%2]+'" stroke="#ffffff55"/>';
 const h=(z+1)*D;
 s+='<polygon points="'+[d,cc,[cc[0],cc[1]+h],[d[0],d[1]+h]].map(f).join(" ")+'" fill="'+L+'"/>';
 s+='<polygon points="'+[b,cc,[cc[0],cc[1]+h],[b[0],b[1]+h]].map(f).join(" ")+'" fill="'+R+'"/>';
}
g.innerHTML=s;
const who=[[1.5,4.5,"#ff5a4e"],[4.5,1.5,"#ffd23f"],[5.2,4.2,"#3d7bff"],[2.5,1.2,"#2fbf71"]];
c.innerHTML=who.map(([x,y,col])=>{const[px,py]=P(x,y,0);return '<ellipse cx="'+px+'" cy="'+(py+2)+'" rx="13" ry="6" fill="#0003"/><rect x="'+(px-11)+'" y="'+(py-30)+'" width="22" height="28" rx="11" fill="'+col+'"/><circle cx="'+(px-4)+'" cy="'+(py-20)+'" r="2.6" fill="#152423"/><circle cx="'+(px+4)+'" cy="'+(py-20)+'" r="2.6" fill="#152423"/>'}).join("");
}</script>
</body></html>`;

const out = path.join(root, "docs/design/gdd.html");
fs.writeFileSync(out, html);
console.log("ok", out, (html.length / 1024).toFixed(0) + " Ko", sections.length + " sections");
