shader_type spatial;
render_mode unshaded,depth_draw_never,shadows_disabled,cull_disabled;
uniform vec4 axles=vec4(1.485,.972,.809,.809);
uniform vec3 shell=vec3(2.52,2.14,1.898);
void fragment(){
 // Plane dimensions are metres. The body pivot is the vehicle CG.
 vec2 p=(UV-.5)*vec2(2.85,5.66);
 float axle=min(abs(p.y+axles.x),abs(p.y-axles.y));
 vec2 local=vec2(abs(p.x)-(p.y<0.?axles.z:axles.w),axle);
 vec2 body=max(abs(p+vec2(0.,.305*(shell.x-shell.y)))-vec2(shell.z*.256,.362*(shell.x+shell.y)),vec2(0.));
 float floorAO=1.-smoothstep(.061,1.014,length(body));
 float falloff=exp(-dot(local*vec2(4.4,2.7),local*vec2(4.4,2.7)));
 float tyre=1.-smoothstep(.066,.212,length(local*vec2(1.,.91)));
 ALBEDO=vec3(.001,.0014,.002);
 ALPHA=min(.974,.733*floorAO+.216*falloff+.52*tyre);
}
