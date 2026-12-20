// node capture.mjs sortie.png "m=groupe&d=B" [sortie2 params2 ...] ; CDN three.js, Chrome déjà installé, rien à installer
import {spawn} from 'node:child_process';import {createServer} from 'node:http';import {readFile,writeFile,mkdtemp} from 'node:fs/promises';import {tmpdir} from 'node:os';import {join} from 'node:path';
const here=import.meta.dirname,srv=createServer(async(q,s)=>{try{const f=new URL(q.url,'http://x').pathname.slice(1)||'index.html',b=await readFile(join(here,f));s.setHeader('content-type',f.endsWith('js')?'text/javascript':'text/html');s.end(b)}catch{s.statusCode=404;s.end()}}).listen(0,'127.0.0.1');await new Promise(r=>srv.on('listening',r));
const pd=await mkdtemp(join(tmpdir(),'map-')),ch=spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--remote-debugging-port=0','--user-data-dir='+pd,'--no-first-run','--mute-audio','--hide-scrollbars','about:blank'],{stdio:['ignore','ignore','pipe']});
const url=await new Promise(r=>{let b='';ch.stderr.on('data',d=>{b+=d;const m=b.match(/ws:\/\/\S+/);if(m)r(m[0])})});const base='http://'+new URL(url).host;
const a=process.argv.slice(2);let bad=0;
try{for(let i=0;i<a.length;i+=2){const p=new URLSearchParams(a[i+1]),w=+p.get('w')||1920,h=+p.get('h')||1080;
 const t=await(await fetch(base+'/json/new?about:blank',{method:'PUT'})).json(),ws=new WebSocket(t.webSocketDebuggerUrl);await new Promise(r=>ws.onopen=r);let n=0;const wait={},logs=[];
 ws.onmessage=e=>{const m=JSON.parse(e.data);if(m.id)wait[m.id](m.result||m.error);else if(m.method==='Runtime.exceptionThrown')logs.push(m.params.exceptionDetails.exception?.description);else if(m.method==='Runtime.consoleAPICalled'&&m.params.type==='error')logs.push(m.params.args.map(x=>x.value).join(' ').slice(0,900))};
 const c=(method,params={})=>new Promise(r=>{wait[++n]=r;ws.send(JSON.stringify({id:n,method,params}))});
 await c('Runtime.enable');await c('Emulation.setDeviceMetricsOverride',{width:w,height:h,deviceScaleFactor:1,mobile:false});await c('Page.navigate',{url:`http://127.0.0.1:${srv.address().port}/${p.get("page")||"index"}.html?${a[i+1]}`});
 let ok=0;for(let k=0;k<600&&!logs.length;k++){const r=await c('Runtime.evaluate',{expression:'window.done?JSON.stringify(window.metrics||1):0',returnByValue:true});if(r.result?.value){ok=r.result.value;break}await new Promise(r=>setTimeout(r,200))}
 if(ok){const r=await c('Page.captureScreenshot',{format:'png'});await writeFile(a[i],Buffer.from(r.data,'base64'))}else bad=1;console.log(a[i],ok||'ECHEC',logs.join('\n'));ws.close();await fetch(base+'/json/close/'+t.id)}}
finally{ch.kill();srv.close()}process.exit(bad);
