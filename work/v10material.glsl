   uniform sampler2D workmanship;
   uniform float haveWork;
   varying vec3 restN;
   const vec3 view10=vec3(0.,0.,1.);

   // Screen footprint in the fighter's undeformed, metric frame. Evaluate
   // derivatives once, before any material, eye, or visibility branches.
   struct Frame10 {vec3 dx; vec3 dy; vec3 ux; vec3 uy; float pixel;};
   Frame10 basis10(vec3 n){
     vec3 dx=dFdx(vLocal),dy=dFdy(vLocal);
     vec3 px=dFdx(vPosition),py=dFdy(vPosition);
     vec3 u=cross(py,n),v=cross(n,px);
     float scale=sqrt((dot(px,px)+dot(py,py))/max(1.e-15,dot(dx,dx)+dot(dy,dy)));
     float invArea=scale/max(1.e-8,max(abs(dot(px,u)),.16*length(cross(px,py))));
     return Frame10(dx,dy,u*invArea,v*invArea,max(length(dx),length(dy)));
   }
   vec3 rotate10(Frame10 f,vec3 slope){
     vec3 a=dot(f.dx,slope)*f.ux+dot(f.dy,slope)*f.uy;
     return a*inversesqrt(max(1.,3.4*dot(a,a)));
   }
   // Bilinearly wrap each atlas page in isolation. Guard the larger mip
   // and blend its opposite edge in the last texel, keeping relief intact
   // across a repeat without pulling colour from the neighbouring page.
   vec3 page10(vec2 uv,float tile,float level){
     if(tile<0.)return textureLod(relief,vec2(.5+.5*uv.x,uv.y),level).rgb-vec3(.502,.502,.495);
     vec2 base=vec2(mod(tile,3.),floor(tile/3.));
     return textureLod(workmanship,(base+uv)/3.,level).rgb-vec3(.502,.502,.5294);
   }
   vec3 sample10(vec2 uv,float tile,float lod){
     float level=clamp(lod,0.,5.);
     vec2 st=fract(uv),dist=min(st,1.-st);
     float pad=exp2(level)/512.;
     vec2 edge=.5*(1.-smoothstep(vec2(0.),vec2(pad),dist));
     st=clamp(st,pad,1.-pad);
     vec3 a=page10(st,tile,level);
     if(edge.x>0.)a=mix(a,page10(vec2(1.-st.x,st.y),tile,level),edge.x);
     if(edge.y>0.){
       vec3 b=page10(vec2(st.x,1.-st.y),tile,level);
       if(edge.x>0.)b=mix(b,page10(1.-st,tile,level),edge.x);
       a=mix(a,b,edge.y);
     }
     return a*(1.-smoothstep(3.2,5.15,lod));
   }
   vec3 relief9(Frame10 f,vec3 p,vec3 normal,float tile,float meters,float amount,out float toneB){
     vec3 w=abs(restN);
     w*=w;w*=w;w/=max(1.e-6,w.x+w.y+w.z);
     float lod=log2(max(.99,f.pixel*(512./meters)));
     toneB=0.;
     if(lod>=5.15||amount<.001)return normal;
     vec3 a=p*vec3(1.,-1.,1.)/meters;
     vec3 x=sample10(a.zy,tile,lod);
     vec3 y=sample10(a.xz,tile,lod);
     vec3 z=sample10(a.xy,tile,lod);
     vec3 g=vec3(y.r*w.y+z.r*w.z,-x.g*w.x-z.g*w.z,x.r*w.x+y.g*w.y);
     toneB=dot(vec3(x.b,y.b,z.b),w)*amount;
     return normalize(normal+rotate10(f,g)*(1.82*amount));
   }

   // One broad key and a colder softbox. Direction is shared with the
   // shadow camera. Half-vector widths account for microfacet variance.
   vec3 key10(){
     if(studio>.5)return normalize(studio>1.5?vec3(-.83,.26,.35):vec3(-.31,.57,.83));
     if(environment>2.5)return normalize(vec3(-.74,.84,.38));
     if(environment>1.5)return normalize(vec3(.74,.69,.35));
     if(environment>.5)return normalize(vec3(-.48,.81,.44));
     return normalize(mix(vec3(.45*tone,.83,.43),vec3(.61,.63,.68),armory));
   }
   float fifth10(float x){float xx=x*x;return xx*xx*x;}
   vec3 highlights10(vec3 n,vec3 l,vec3 t,float aniso,float rough,vec3 f0){
     vec3 h=normalize(l+view10);
     float nl=max(0.,dot(n,l)),nv=max(.055,n.z),nh=max(0.,dot(n,h));
     float alpha=rough*rough;
     vec2 widths=vec2(alpha/(1.+aniso),alpha*(1.+aniso));
     vec2 v=vec2(dot(h,t),dot(h,cross(n,t)))/widths;
     float denom=dot(v,v)+nh*nh;
     float D=1./max(.00001,3.14159*alpha*alpha*denom*denom);
     float s=alpha*alpha;
     float vis=.5/max(.001,nl*sqrt(nv*nv*(1.-s)+s)+nv*sqrt(nl*nl*(1.-s)+s));
     vec3 fr=f0+(1.-f0)*fifth10(max(0.,1.-h.z));
     // Finite angular width of the key prevents single hot pixels on steel.
     float intensity=D*vis*nl;
     return fr*intensity/(1.+.21*intensity);
   }
   vec3 indirect10(vec3 ray,float rough,float metal){
     float sky=smoothstep(-.15-rough*.3,.21+rough*.5,ray.y);
     vec3 c=mix(vec3(.12,.085,.056),vec3(.32,.50,.77),sky);
     if(metal>.025&&reflectivity>.5){
       // A continuous reflection domain, no polar seam or screen offset.
       vec2 uv=vec2(.5,.46)+vec2(.44,-.4)*ray.xy;
       vec3 env=textureLod(courtyard,uv,2.2+rough*3.7).rgb;
       c=mix(c,env*env*1.56,.64*smoothstep(.025,.22,metal));
     }
     float stripe=ray.y-.47+.144*ray.x;
     c+=vec3(1.2,1.28,1.4)*exp(-stripe*stripe/(.003+.076*rough*rough))*(1.-rough);
     return c;
   }
   vec3 color10(vec3 albedo,vec3 geomN,vec3 n,vec3 axis,float rough,float metal,float skin,float cloth,float oil,float shade,float ao,out vec3 light){
     vec3 l=key10();
     bool gate=environment>.5&&environment<1.5,snow=environment>1.5&&environment<2.5;
     vec3 key=gate?vec3(1.04,1.21,1.51):snow?vec3(1.78,1.38,.98):environment>2.5?vec3(1.84,1.42,1.08):vec3(1.40,1.105,.84);
     vec3 fillTint=gate?vec3(.62,.31,.147):snow?vec3(.29,.51,.83):environment>2.5?vec3(.56,.36,.21):vec3(.28,.41,.6);
     if(studio>.5){key=studio>1.5?vec3(1.72,.85,.38):vec3(1.31,1.28,1.24);fillTint=vec3(.26,.42,.66);}
     vec3 f=normalize(vec3(-.73*sign(l.x),.48,.48));
     vec3 t=axis-n*dot(n,axis);
     float alignment=smoothstep(.005,.20,dot(t,t));
     if(dot(t,t)<.005)t=cross(n,abs(n.y)<.8?vec3(0.,1.,0.):view10);
     t=normalize(t);
     float ndl=dot(n,l),ndf=max(0.,dot(n,f));
     float nv=clamp(n.z,.0,1.);
     float edge=1.-nv,rim=edge*edge*edge;
     vec3 diffusion=vec3(.38,.24,.185);
     vec3 wrap=(mix(vec3(dot(geomN,l)),vec3(ndl),vec3(.32,.62,.82))+diffusion)/(1.+diffusion);
     vec3 direct=mix(vec3(max(0.,ndl*.958+.042)),clamp(wrap,0.,1.),skin);
     vec3 ambient=mix(vec3(.133,.124,.124),vec3(.23,.291,.389),.5+.5*n.y);
     ambient+=.016*armory+.68*ndf*fillTint;
     vec3 trans=mix(vec3(.135),vec3(.39,.24,.19),skin);
     light=ambient+direct*key*mix(trans,vec3(1.),shade);
     vec3 col=albedo*light*(1.-.86*metal);
     vec3 f0=mix(vec3(.034-.008*skin),albedo,metal);
     float aniso=(.29*metal+.145*cloth)*alignment;
     float r=clamp(rough,.237,.94);
     vec3 spec=highlights10(n,l,t,aniso,r,f0);
     vec3 second=highlights10(n,f,t,aniso,min(r+.13,.96),f0);
     col+=key*spec*(.21+.79*shade)*(1.32+.79*oil)+second*fillTint*.91;
     vec3 ray=reflect(-view10,n);
     vec3 env=indirect10(ray,r,metal);
     vec3 fres=f0+(max(f0,vec3(1.-r))-f0)*fifth10(edge);
     col+=env*fres*(1.-.58*r)*(.5+.5*shade)*(.31+.82*metal);
     vec3 back=normalize(vec3(-sign(l.x)*.77,.6,-.24));
     float kicker=pow(max(0.,dot(n,back)),2.25);
     vec3 accent=gate?vec3(1.,.368,.104):snow?vec3(.46,.714,1.):vec3(1.,.608,.253);
     if(armory>.5)accent=studio>1.5?vec3(.43,.62,.98):vec3(.51,.74,1.);
     float line=ray.y+.13+.125*ray.x;
     float gleam=exp(-line*line/(.001+.039*r*r));
     vec3 root=sqrt(max(vec3(0.),albedo));
     col+=accent*(kicker*(.004+.15*root+.08*metal+.025*rim)+(.11+albedo)*metal*gleam*(1.-r));
     col+=root*(rim*cloth*.075+skin*vec3(.189,.058,.023)*edge*edge*max(.0,.58+dot(geomN,l)));
     col+=rim*fillTint*root*(.032+.05*ndf);
     return col*mix(vec3(ao),mix(vec3(.26,.13,.115),vec3(1.),ao),skin);
   }
   vec3 film9(vec3 x){
     x=max(x,vec3(0.));
     float y=dot(x,vec3(.25,.665,.085));
     vec3 shadow=vec3(.83,.965,1.09),highlight=vec3(1.05,1.003,.956);
     x*=mix(shadow,highlight,smoothstep(.005,.18,y));
     x=mix(vec3(y),x,1.047);
     x=max(vec3(0.),x*1.13-.004);
     return pow(x*(1.8*x+.46)/(x*(1.83*x+1.09)+.321),vec3(.465));
   }

