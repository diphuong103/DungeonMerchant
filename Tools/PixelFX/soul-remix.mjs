// Game-specific presentation built with PixelFX's painter; no upstream source is modified.
export function remixSoulFx(fx,item,{hex}) {
  const C=item.options.palette.map(hex),TAU=Math.PI*2,clamp=x=>Math.max(0,Math.min(1,x));
  const ground=item.remix==='soul-ground',impact=item.remix==='soul-impact';
  const meta={...fx.meta,size:ground?[168,100]:impact?[40,40]:[28,16],
    origin:ground?[84,50]:impact?[20,20]:[18,8],duration:item.duration,loop:item.loop??false};
  function stroke(p,point,from,to,steps,color,alpha,soft=false) {
    let a=point(from);
    for(let i=1;i<=steps;i++) {const b=point(from+(to-from)*i/steps);if(soft)p.blend(...b,color,alpha);else p.line(...a,...b,color,alpha);a=b;}
  }
  return {...fx,meta,mod:{...fx.mod,meta,create(){
    let t=0;
    return {update(dt){t+=dt;},draw(p){
      const u=clamp(t/meta.duration);
      if(ground) {
        const fade=clamp((1.1-t)/0.35),pulse=Math.exp(-t*15);
        // A quiet, symmetric boundary; the central floor remains completely transparent.
        stroke(p,a=>[78*Math.cos(a),78*0.52*Math.sin(a)],0,TAU,440,C[3],(0.22+0.30*pulse)*fade,true);
        for(let i=0;i<8;i++) {
          const a=i*TAU/8;
          stroke(p,b=>[74*Math.cos(b),74*0.52*Math.sin(b)],a-0.035,a+0.035,8,C[2],fade,true);
          stroke(p,r=>[r*Math.cos(a),r*0.52*Math.sin(a)],73,78,8,C[3],fade*0.55,true);
        }
        if(t<0.16) {
          const r=44*(1-t/0.20);
          stroke(p,a=>[r*Math.cos(a),r*0.52*Math.sin(a)],0,TAU,140,C[4],(1-t/0.16)*0.85);
        }
        if(t<0.70) for(let arm=0;arm<2;arm++) {
          const strength=clamp((0.70-t)/0.30),shrink=1-0.68*clamp(t/0.7);
          const spiral=s=>{const r=(6+37*s)*shrink,a=arm*Math.PI+s*TAU*0.80+t*5;return [r*Math.cos(a),r*0.52*Math.sin(a)];};
          stroke(p,spiral,0,1,180,C[2],strength,true);
          stroke(p,spiral,0.25,0.85,120,C[3],strength,true);
          for(let i=0;i<18;i++){const point=spiral(i/18);p.glow(...point,2.5,C[2],0.08*strength);}
        }
        for(let i=0;i<8;i++) {
          const start=0.04+i*0.035,q=(t-start)/0.65;
          if(q<0||q>1) continue;
          const r=43*(1-q),a=i*TAU/8+q*1.6,x=r*Math.cos(a),y=r*0.52*Math.sin(a),alpha=Math.sin(q*Math.PI)*fade;
          p.circle(x,y,1.0,C[4],alpha);p.dot(x+2,y+1,C[2],alpha*0.55);
        }
      } else if(impact) {
        const fade=1-u,r=2+12*u;
        stroke(p,a=>[r*Math.cos(a),r*Math.sin(a)],0,TAU,80,C[3],fade*0.7);
        for(let i=0;i<4;i++){const a=i*Math.PI/2;p.line(Math.cos(a)*r*0.4,Math.sin(a)*r*0.4,Math.cos(a)*(r+3),Math.sin(a)*(r+3),C[4],fade);}
        p.circle(0,0,2.8*fade,C[5],fade);
      } else {
        const pulse=0.8+0.2*Math.sin(u*TAU);
        p.circle(0,0,1.8,C[4],pulse);p.dot(0,0,C[5]);
        p.line(-3,0,-7,1,C[3],0.8);p.line(-7,1,-12,2,C[2],0.55);
        p.glow(0,0,4,C[3],0.15);
      }
    }};
  }}};
}
