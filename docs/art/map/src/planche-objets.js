import {T,V,S,light,mat,box,surface,type,relief,shoot,add,basic,lum} from './monde.js';import * as O from './objets.js';
light({vide:'#141C3A',cle:'#C9CCFF',ki:2.1,az:-38,el:52,ciel:'#8E97E0',sol:'#4A3C66',hi:1.5});
const pav=mat('#B3A6B4',{pat:2,ea:.35}),mur=mat('#7F7390',{pat:1,ea:.3}),t=type({m:mur,top:pav,hard:true});box(-14,13,-5,-1,-9,6,t);surface(true);surface(false);relief([0,3,.5]);
const put=(g,x,z,r=0,y=0)=>{g.position.set(x,y,z);g.rotation.y=r;S.add(g);return g};
put(O.caisse(),-4.6,.4,.3);put(O.caisse(2),-2.2,.3,.12);put(O.cloche(),.7,0);put(O.lampadaire(),3,.5,.3);
const a=V(3.9,2.55,-.6),b=V(6.3,2.2,.6);add(new T.CylinderGeometry(.018,.018,a.distanceTo(b),6),O.M.fer,a.clone().add(b).multiplyScalar(.5).toArray()).quaternion.setFromUnitVectors(V(0,1,0),b.clone().sub(a).normalize());
[[.2,O.feu],[.52,O.feu2],[.84,O.feu]].forEach(([k,f])=>{const p=a.clone().lerp(b,k);put(O.lanterne(f),p.x,p.z,0,p.y)});
for(const[x,y,z]of[[3,2.2,1.4],[5,1.9,.8]]){const l=new T.PointLight('#FFB469',9,7,1.6);l.position.set(x,y,z);S.add(l)}
shoot({yaw:-8,dist:8.2,at:[.75,.9,.1],pr:[0,0]},[],[[0,0]],[0]);
