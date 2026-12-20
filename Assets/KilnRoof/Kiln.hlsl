#ifndef VT_KILN_INCLUDED
#define VT_KILN_INCLUDED
TEXTURE2D(_KilnMap); SAMPLER(sampler_KilnMap);
half4 KilnLot(float2 uv) {
    float2 cells=uv*8.;
    float lip=2.*frac(cells.x)-1.;
    cells.y-= (.054/.245)*lip*lip;
    float2 p=cells-.5;
    float2 center=floor(p)+.5+smoothstep(.46,.54,frac(p));
    // Use the physical UV gradient, not the abrupt jump to another tile texel.
    return SAMPLE_TEXTURE2D_GRAD(_KilnMap,sampler_KilnMap,center/256.,ddx(uv)/32.,ddy(uv)/32.);
}
#endif
