#ifndef VANTU_LOTUS_WIND_INCLUDED
#define VANTU_LOTUS_WIND_INCLUDED

float _VT_LotusWind;
float _VT_LotusReviewClock, _VT_LotusReviewSeconds;

float3 MoveLotus(float3 positionWS)
{
    // The pond is at y = 0. Submerged stems stay anchored.
    float height = saturate((positionWS.y - .035) * 1.65);
    float time = lerp(_Time.y, _VT_LotusReviewSeconds, _VT_LotusReviewClock);
    float phase = dot(positionWS.xz, float2(.42, .31));
    float2 gust = float2(sin(time * 1.26 + phase),
        .52 * sin(time * .94 + phase + 1.1));
    positionWS.xz += gust * (.045 * height * height * _VT_LotusWind);
    return positionWS;
}

float3 MoveLotusObject(float3 positionOS)
{
    return TransformWorldToObject(MoveLotus(TransformObjectToWorld(positionOS)));
}

#endif
