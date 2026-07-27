// SPDX-License-Identifier: GPL-2.0-or-later

#ifndef STARSKY_SPHERICAL_SAMPLING_INCLUDED
#define STARSKY_SPHERICAL_SAMPLING_INCLUDED

// Equirectangular U is periodic. atan2() necessarily introduces a +/-pi
// branch, and implicit texture derivatives can interpret that branch as an
// almost full-width footprint. Fold the U derivatives to the shortest
// periodic delta before selecting a mip level.
float2 StelWrapEquirectangularGradient(float2 gradient)
{
    gradient.x -= floor(gradient.x + 0.5);
    return gradient;
}

float4 StelSampleEquirectangularSeamSafe(sampler2D textureSampler, float2 uv)
{
    float2 uvDx = StelWrapEquirectangularGradient(ddx(uv));
    float2 uvDy = StelWrapEquirectangularGradient(ddy(uv));
    return tex2Dgrad(textureSampler, uv, uvDx, uvDy);
}

#endif
