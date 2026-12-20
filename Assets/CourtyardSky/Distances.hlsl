 float longitude(float2 ray){return atan2(ray.x,ray.y)*.159154943+.5;}
 half4 terrain(float3 ray,float radius,float band){
    float2 e=_WorldSpaceCameraPos.xz-float2(0,-28),n=normalize(ray.xz);
    float s=dot(e,n);float travel=-s+sqrt(max(0,s*s+radius*radius-dot(e,e)));
    float height=(_WorldSpaceCameraPos.y+travel*ray.y/max(.001,length(ray.xz)))/radius;
    float v=(band*168+8+152*saturate((height+.038)/.182))/512;
    return SAMPLE_TEXTURE2D_LOD(_Land,sampler_Land,float2(longitude(e+travel*n),v),0);
 }
