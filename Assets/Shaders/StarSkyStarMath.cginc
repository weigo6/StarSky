#ifndef STARSKY_STAR_MATH_INCLUDED
#define STARSKY_STAR_MATH_INCLUDED

static const float PI = 3.14159265359;
static const float RCMAG_MIN_DISPLAY_RADIUS = 1.2;
static const float MAX_LINEAR_RADIUS = 8.0;

float fovToViewScalingFactor(float fovRadius)
{
    if (_StelProjectionMode < 0.5)
        return tan(fovRadius);
    if (_StelProjectionMode < 1.5)
        return 2.0 * sin(0.5 * fovRadius);
    if (_StelProjectionMode < 2.5)
        return 2.0 * tan(0.5 * fovRadius);
    return fovRadius;
}

float3 projectForward(float3 v, out bool ok)
{
    float r = length(v);
    ok = true;

    if (_StelProjectionMode < 0.5)
    {
        if (v.z < 0.0)
        {
            v.x *= -1.0 / v.z;
            v.y /= -v.z;
            v.z = r;
        }
        else
        {
            ok = false;
        }
        return v;
    }

    if (_StelProjectionMode < 1.5)
    {
        float denominator = max(1e-6, r * (r - v.z));
        float f = sqrt(2.0 / denominator);
        v.x *= f;
        v.y *= f;
        v.z = r;
        return v;
    }

    if (_StelProjectionMode < 2.5)
    {
        float h = 0.5 * (r - v.z);
        if (h <= 0.0)
        {
            ok = false;
            return v;
        }
        float f = 1.0 / h;
        v.x *= f;
        v.y *= f;
        v.z = r;
        return v;
    }

    if (_StelProjectionMode < 3.5)
    {
        float rq1 = v.x * v.x + v.y * v.y;
        if (rq1 > 0.0)
        {
            float h = sqrt(rq1);
            float f = atan2(h, -v.z) / h;
            v.x *= f;
            v.y *= f;
            v.z = sqrt(rq1 + v.z * v.z);
            return v;
        }

        if (v.z < 0.0)
        {
            v.x = 0.0;
            v.y = 0.0;
            v.z = 1.0;
            return v;
        }

        ok = false;
        return v;
    }

    float alpha = atan2(v.x, -v.z);
    float cosDelta = sqrt(max(0.0, 1.0 - v.y * v.y / max(1e-6, r * r)));
    float z = sqrt(max(1e-6, 1.0 + cosDelta * cos(alpha * 0.5)));
    v.x = 2.0 * sqrt(2.0) * cosDelta * sin(alpha * 0.5) / z;
    v.y = sqrt(2.0) * v.y / r / z;
    v.z = r;
    return v;
}

float computeRCMagRawRadius(float magnitude)
{
    float lnWorld = -0.92103 * (magnitude + 12.12331) + _StelLnFovFactor;
    float pFact = _StelRelativeStarScale * 1.40 * 0.5;
    return exp(
        ((_StelLnInputScale + lnWorld + log(PI * 0.0001)) * _StelAlphaWaOverAlphaDa +
         _StelLnTerm2 +
         _StelLnOneOverMaxDisplayLuminance) * pFact) *
        _StelStarLinearScale;
}

float computeRCMagLuminance(float rawRadius)
{
    float safeRadius = max(0.0, rawRadius);
    return safeRadius < RCMAG_MIN_DISPLAY_RADIUS
        ? safeRadius * safeRadius * safeRadius / 1.728
        : 1.0;
}

float computeLegacyRadius(float rawRadius)
{
    float safeRadius = max(0.0, rawRadius);
    if (safeRadius < RCMAG_MIN_DISPLAY_RADIUS)
        return RCMAG_MIN_DISPLAY_RADIUS;
    if (safeRadius > MAX_LINEAR_RADIUS)
        return MAX_LINEAR_RADIUS + sqrt(1.0 + safeRadius - MAX_LINEAR_RADIUS) - 1.0;
    return safeRadius;
}

float computeBoundedRadius(float magnitude)
{
    float faintMagnitude = max(_StelBoundedBrightMagnitude + 0.0001, _StelBoundedFaintMagnitude);
    float minRadius = max(0.01, _StelBoundedMinRadius);
    float maxRadius = max(minRadius, _StelBoundedMaxRadius);
    float t = saturate((magnitude - _StelBoundedBrightMagnitude) /
                       (faintMagnitude - _StelBoundedBrightMagnitude));
    t = t * t * (3.0 - 2.0 * t);
    return lerp(maxRadius, minRadius, t);
}

void applyTargetDepthFloors(inout float radius, inout float luminance)
{
    radius = max(radius, max(0.25, _StelTargetDepthMinRadius));
    luminance = saturate(max(luminance, max(0.001, _StelTargetDepthMinLuminance)));
}

float smooth01(float value)
{
    float t = saturate(value);
    return t * t * (3.0 - 2.0 * t);
}

float computeDeepZoomWeight()
{
    float fullFov = max(0.1, _StelDeepFovFull);
    float startFov = max(fullFov + 0.0001, _StelDeepFovStart);
    float fov = max(0.1, _StelFovDegrees);
    float t = saturate(log(startFov / fov) / log(startFov / fullFov));
    return smooth01(t);
}

void applyAdaptiveDeepStarAppearance(float magnitude, inout float radius, inout float luminance)
{
    if (_StelAdaptiveDeepStarsEnabled < 0.5)
        return;

    float zoomWeight = computeDeepZoomWeight();
    float sizeFullMagnitude = max(_StelDeepSizeStartMagnitude + 0.0001, _StelDeepSizeFullMagnitude);
    float sizeWeight = smooth01(
        (magnitude - _StelDeepSizeStartMagnitude) /
        (sizeFullMagnitude - _StelDeepSizeStartMagnitude));
    float baseRadius = max(0.01, radius);
    float deepMinRadius = max(0.01, _StelDeepMinRadius);
    float deepStartRadius = max(deepMinRadius, _StelDeepSizeStartRadius);
    float deepRadiusEnvelope = lerp(deepStartRadius, deepMinRadius, sizeWeight);
    float targetRadius = max(baseRadius, deepRadiusEnvelope);
    radius = max(baseRadius, lerp(baseRadius, targetRadius, zoomWeight));

    float exposureFullMagnitude = max(
        _StelDeepExposureStartMagnitude + 0.0001,
        _StelDeepExposureFullMagnitude);
    float exposureWeight = smooth01(
        (magnitude - _StelDeepExposureStartMagnitude) /
        (exposureFullMagnitude - _StelDeepExposureStartMagnitude));
    float exposureStops = max(0.0, _StelDeepExposureStops) * zoomWeight * exposureWeight;
    luminance = min(1.0, luminance * exp2(exposureStops));

    if (_StelPreserveStarHierarchy > 0.5)
    {
        float hierarchyFullMagnitude = max(
            _StelHierarchyStartMagnitude + 0.0001,
            _StelHierarchyFullMagnitude);
        float hierarchyWeight = smooth01(
            (magnitude - _StelHierarchyStartMagnitude) /
            (hierarchyFullMagnitude - _StelHierarchyStartMagnitude));
        float deepCap = lerp(1.0, saturate(_StelFaintLuminanceCap), hierarchyWeight);
        float luminanceCap = lerp(1.0, deepCap, zoomWeight);
        luminance = min(luminance, luminanceCap);
    }
}

float3 decodePackedColor(uint packedColor)
{
    return float3(
        packedColor & 255u,
        (packedColor >> 8) & 255u,
        (packedColor >> 16) & 255u) / 255.0;
}

#endif
