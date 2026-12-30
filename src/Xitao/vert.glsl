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
  vec2 d=uv-vec2(608.,429.);
  float r=sq(d.x/428.)+sq(d.y/372.);
  v.z=184.*sqrt(max(.03,1.-r*.81));
  v.z+=13.*g(d-vec2(0.,148.),vec2(37.,53.));
  float fringe=g(uv-vec2(572.,370.),vec2(152.,179.));
  v.x+=fringe*(2.6*sin(2.15*t)+.17*wind);
  float ahoge=1.-smoothstep(12.,145.,uv.y);
  v.x+=ahoge*(12.*sin(t*3.1)+wind*1.3+12.*tap*sin(t*10.));
  v.y+=ahoge*(4.*sin(3.4*t)+8.*tap*sin(10.*t));
  float ear=smoothstep(302.,486.,abs(d.x))*smoothstep(365.,478.,uv.y);
  v.z-=48.*ear;
  v.y+=ear*(9.*sin(t*3.2)-tap*(26.+9.*sin(12.*t))+22.*character.x+14.*character.z);
  float curl=smoothstep(636.,891.,uv.y);
  v.x+=curl*(13.*sin(t*2.57+sign(d.x))+.77*wind);
  v.y+=curl*5.*cos(t*2.45);
  shade+=.018*sin(t*1.39)*d.x/335.;
 }else if(mat==1.){
  float strand=sin(t*2.1-p.y*3.7+p.x*3.25);
  v.x+=p.y*p.y*(21.*strand+1.48*wind);
  v.y+=p.y*p.y*(9.*cos(t*1.92+p.x*5.)-6.*tap);
  v.z=-93.+221.*sq(2.*p.x-1.)+p.y*43.*strand;
  shade=.822+.168*p.y+.037*strand;
 }else if(mat==2.){
  float q=1.-p.y;
  v.z+=127.*q*sin(t*2.6);
  v.x+=q*q*19.*sin(t*2.55);
  v.y+=q*q*13.*cos(t*2.55);
  shade=.926+.045*sin(t*2.17);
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
 }else{
  v.z=22.*sin(3.14159*p.x);
 }
 gl_Position=gl_ModelViewProjectionMatrix*vec4(v,1.);
}