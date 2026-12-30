#version 120
uniform sampler2D art,stencil;
uniform float mat;
uniform vec4 motion,layer,expression,gaze,character;
varying vec2 uv;
varying float shade;
float sat(float a){return clamp(a,0.,1.);}
float sq(float a){return a*a;}
float spot(vec2 p,vec2 s){vec2 v=p/s;return exp(-dot(v,v));}
float stroke(float a,float r){return 1.-smoothstep(r-1.1,r+1.1,abs(a));}
vec3 skin(vec2 p){
 float s=p.x<607.?-1.:1.;
 vec2 cheek=p-vec2(601.+130.*s,619.);
 float a=.30*spot(cheek,vec2(56.,37.));
 vec3 k=mix(vec3(1.,.91,.839),vec3(1.,.811,.725),sat((p.y-519.)/212.));
 k=mix(k,vec3(.91,.54,.42),.403*(1.-smoothstep(476.,566.,p.y)));
 return mix(k,vec3(1.,.45,.457),a);
}
vec3 eyes(vec3 base,vec2 p,float mask){
 float s=p.x<606.?-1.:1.;
 vec2 q=p-(s<0.?vec2(494.,550.):vec2(707.,545.));
 float eye=max(expression.x,s>0.?gaze.z:0.);
 vec3 ink=vec3(.137,.065,.112);
 float happy=expression.y;
 float lid=1.-smoothstep(.08,.82,eye);
 vec3 tint=skin(p);
 float f=abs(q.x);
 float x=q.x*s;
 float y=q.y;
 float curve=sq(q.x/67.);
 float smileY=10.-happy*11.+(2.*happy-1.)*24.*curve;
 float edge=mix(smileY,-64.+35.*curve,lid);
 float cover=1.-smoothstep(-2.,2.,y-edge);
 float close=smoothstep(.21,.64,eye);
 vec3 color=mix(base,tint,mask*max(close,cover*smoothstep(.04,.25,eye)));
 float bound=1.-smoothstep(55.,70.,f);
 float line=stroke(y-edge,2.+7.*(1.-sat(curve)))*bound;
 line=max(line,stroke(y-(edge+3.-(x-53.)*.44),3.3)*smoothstep(46.,55.,x)*(1.-smoothstep(66.,77.,x)));
 line=max(line,stroke(y-edge-(x-51.)*.35,2.5)*smoothstep(47.,54.,x)*(1.-smoothstep(59.,69.,x)));
 color=mix(color,ink,line*smoothstep(.085,.6,eye));
 float brow=1.-smoothstep(27.,39.,abs(x+2.));
 float yy=-57.+(11.*gaze.w-8.)*x/44.+.004*x*x;
 color=mix(color,vec3(.32,.176,.21),stroke(y-yy,2.25)*brow*close*happy*.69);
 float edgeX=81.-.004*sq(y-2.)+.075*y;
 float overlap=smoothstep(edgeX-1.6,edgeX+1.,x)*(1.-smoothstep(37.,54.,abs(y)));
 vec3 hair=texture2D(art,vec2(s<0.?382.:821.,p.y)/layer.xy).rgb;
 color=mix(color,hair,overlap*close);
 color=mix(color,vec3(.125,.108,.235),stroke(x-edgeX,1.8)*close*(1.-smoothstep(26.,41.,abs(y))));
 return color;
}
vec3 mouth(vec3 rgb,vec2 p,float mask){
 float a=expression.z;
 float eating=character.w,nap=character.x;
 float show=smoothstep(.045,.24,a+eating+gaze.w);
 if(show<.003)return rgb;
 vec2 q=p-vec2(609.,619.);
 rgb=mix(rgb,skin(p),mask*show);
 float w=9.+a*24.+expression.y*6.;
 float k=q.x/w;
 float top=-2.-4.*k*k;
 float bottom=top+max(0.,(1.-k*k))*(a*27.+8.);
 float f=max(abs(q.x)-w,max(top-q.y,q.y-bottom));
 vec3 r=mix(vec3(.553,.173,.23),vec3(1.,.514,.53),smoothstep(.3,.76,q.y/(bottom+.1)));
 float tooth=1.-smoothstep(3.5,5.6,abs(abs(q.x)-w*.66)+q.y*.85);
 r=mix(r,vec3(1.,.976,.933),tooth*expression.y);
 vec3 line=vec3(.44,.158,.146);
 r=mix(r,line,smoothstep(-1.9,.32,f));
 float alpha=1.-smoothstep(.5,2.,f);
 if(nap>.4||gaze.w>.52){
  float b=length((q-vec2(0.,1.))/vec2(7.,5.+a*14.));
  alpha=1.-smoothstep(.91,1.1,b);
  r=mix(vec3(.94,.49,.436),line,smoothstep(.6,.93,b));
 }
 if(eating>.38){
  float b=q.y+2.6*cos(q.x*.28)-1.;
  alpha=stroke(b,1.63)*(1.-smoothstep(15.,19.,abs(q.x)));
  r=line;
 }
 return mix(rgb,r,alpha*show);
}
void main(){
 vec2 q=uv;
 if(mat==5.){gl_FragColor=vec4(mix(vec3(.43,.199,.187),vec3(1.,.823,.717),smoothstep(.32,.86,uv.y)),1.);return;}
 float clip=1.;
 vec3 m=vec3(1.);
 if(mat==0.||mat==4.||(mat==3.&&layer.w==0.)){
  m=texture2D(stencil,uv/1254.).rgb;
  clip=mat==0.?m.r:mat==3.?m.g:m.b;
 }
 if(clip<.008)discard;
 bool face=mat==0.&&uv.y>426.&&uv.y<683.&&uv.x>378.&&uv.x<828.;
 if(face){
  vec2 d=uv-(uv.x<607.?vec2(495.,550.):vec2(709.,545.));
  float lock=(1.-smoothstep(45.,78.,abs(d.x)))*(1.-smoothstep(25.,50.,abs(d.y)));
  q+=vec2(-11.*gaze.x,8.*gaze.y)*lock;
 }
 vec4 tex=texture2D(art,q/layer.xy);
 float a=smoothstep(.111,.88,tex.a)*clip*layer.z;
 if(a<.004)discard;
 vec3 rgb=tex.rgb;
 if(face){
  if(uv.y<599.||uv.x<561.||uv.x>656.)rgb=eyes(rgb,uv,m.b);
  else if(uv.y>589.)rgb=mouth(rgb,uv,m.b);
  vec2 cheek=vec2(abs(uv.x-605.)-131.,uv.y-620.);
  rgb=mix(rgb,vec3(1.,.394,.453),.351*expression.w*spot(cheek,vec2(48.,25.)));
 }
 gl_FragColor=vec4(rgb*shade*a,a);
}