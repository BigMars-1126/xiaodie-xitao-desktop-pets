#version 120
uniform float mat;
uniform vec4 source,dest,motion,layer,expression,gaze,character;
varying vec2 uv;
varying float shade;
float sq(float a){return a*a;}
float g(vec2 q,vec2 s){vec2 u=q/s;return exp(-dot(u,u));}
void main(){
 vec2 p=gl_Vertex.xy;
 uv=source.xy+p*source.zw;
 vec3 v=vec3(dest.xy+p*dest.zw,0.);
 float t=motion.x,wind=motion.y,tap=motion.w;
 float side=layer.w;
 shade=1.;
 if(mat==0.){
  vec2 d=uv-vec2(625.,297.);
  float r=sq(d.x/350.)+sq(d.y/311.);
  v.z=184.*sqrt(max(.03,1.-r*.81));
  v.z+=13.*g(d-vec2(0.,148.),vec2(37.,53.));
  float fringe=g(uv-vec2(591.,246.),vec2(152.,179.));
  v.x+=fringe*(2.6*sin(2.15*t)+.17*wind);
  float fly=smoothstep(230.,334.,abs(d.x))*smoothstep(220.,310.,uv.y);
  v.x+=fly*(6.*sin(t*2.5)+.35*wind+7.*tap*sin(t*10.));
  v.y+=fly*(6.*sin(t*3.2)-tap*(12.+6.*sin(12.*t))+9.*character.x);
  float curl=smoothstep(506.,848.,uv.y);
  v.x+=curl*(14.*sin(t*2.57+sign(d.x))+.91*wind+20.*sign(d.x)*tap+12.*sign(d.x)*character.w);
  v.y+=curl*(7.*cos(t*2.45)-6.*tap);
  if(side>0.){
    // Sweep the two locks away from the working hands, keeping their roots fixed.
    float open=smoothstep(510.,704.,uv.y);
    float sh=side==4.?110.:side==3.?100.:94.;
    v.x+=sign(d.x)*open*(sh+.27*wind+17.*sin(t*2.7+sign(d.x)));
    v.y-=open*30.;
  }
  v.z+=curl*111.;
  shade+=.018*sin(t*1.39)*d.x/335.;
 }else if(mat==1.){
  float strand=sin(t*2.1-p.y*3.7+p.x*3.25);
  v.x+=p.y*p.y*(21.*strand+1.48*wind);
  v.y+=p.y*p.y*(9.*cos(t*1.92+p.x*5.)-6.*tap);
  v.z=-93.+221.*sq(2.*p.x-1.)+p.y*43.*strand;
  shade=.822+.168*p.y+.037*strand;
 }else if(mat==3.){
  vec2 d=p-vec2(.5,.385);
  float frill=smoothstep(.53,.951,p.y);
  v.x+=frill*(8.*sin(t*2.6)-wind*.5);
  v.y+=frill*(3.2*sin(3.*t+6.*p.x)+3.*tap*sin(9.*t));
  v.z+=58.-172.*d.x*d.x+frill*14.*sin(p.x*35.);
  float arm;
  if(side==1.){
   arm=g(vec2(abs(d.x)-.135,p.y-.25),vec2(.127,.19));
   v.y+=arm*(9.*sin(8.1*t)-16.);
   v.x+=arm*sign(d.x)*(6.*cos(t*8.1));
   v.z+=49.*arm;
  }else if(side==2.){
   arm=g(vec2(d.x,p.y-.32),vec2(.282,.242));
   v.y+=arm*(-19.+18.*sin(t*5.));
   v.z+=68.*arm;
  }else if(side==3.){
   arm=g(vec2(abs(d.x)-.093,p.y-.423),vec2(.062,.059));
   v.y+=7.*arm*sin(t*19.+sign(d.x)*1.57);
   v.z+=65.*g(d,vec2(.215,.256));
  }else if(side==4.){
   arm=g(d,vec2(.276,.268));
   v.y+=arm*(9.*sin(t*2.87)+d.x*46.*sin(t*1.9));
   v.z+=67.*arm;
  }else{
   arm=g(vec2(abs(d.x)-.3,p.y-.46),vec2(.095,.145));
   v.x+=arm*sign(d.x)*5.*sin(t*3.1);
   v.y+=arm*3.6*cos(t*3.1);
  }
  shade=.913+.087*smoothstep(.0,.24,p.y);
 }else if(mat==5.){
  v.x+=(p.x-.5)*122.*smoothstep(.61,.87,p.y);
  v.z=18.;
 }else{
  v.z=22.*sin(3.14159*p.x);
 }
 gl_Position=gl_ModelViewProjectionMatrix*vec4(v,1.);
}