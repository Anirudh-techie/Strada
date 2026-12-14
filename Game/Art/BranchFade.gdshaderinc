// Complementary spatial coverage. All the branches and the replacement see
// the same threshold for a given sample, including in the shadow passes.
float switch_distance(vec3 eye,vec3 trunk,float native_height){
    float s=fract(dot(trunk.xz,vec2(.1731,.4217)));
    float d=distance(eye,trunk);
    return native_height<10.?smoothstep(17.+6.*s,35.+6.*s,d)
                            :smoothstep(35.+6.*s,55.+6.*s,d);
}
float branch_order(vec2 pixel){
    return fract(52.982*fract(dot(floor(pixel),vec2(.06711056,.00583715))));
}
