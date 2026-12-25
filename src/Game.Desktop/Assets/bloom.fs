#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform vec2 resolution;
uniform float breachAmount;
uniform float neuralHeat;
uniform float timeSec;

out vec4 finalColor;

float hash21(vec2 p)
{
    p = fract(p * vec2(234.34, 435.345));
    p += dot(p, p + 34.23);
    return fract(p.x * p.y);
}

void main()
{
    vec2 texel = 1.0 / max(resolution, vec2(1.0));
    vec2 centeredUv = fragTexCoord - vec2(0.5);
    float edgeDist = length(centeredUv);

    vec2 sampleUv = fragTexCoord;
    if (neuralHeat > 0.01)
    {
        float jitterTick = floor(timeSec * 48.0);
        vec2 uvJitter = (vec2(hash21(vec2(jitterTick, 1.7)), hash21(vec2(jitterTick, 4.3))) - 0.5) * 0.009 * neuralHeat;
        float blockPx = mix(1.5, 4.8, neuralHeat);
        vec2 grid = max(resolution / blockPx, vec2(110.0));
        vec2 pixUv = (floor((sampleUv + uvJitter) * grid) + 0.5) / grid;
        sampleUv = clamp(mix(sampleUv + uvJitter, pixUv, 0.72 * neuralHeat), vec2(0.0), vec2(1.0));
    }

    // Edge-weighted chromatic aberration, intensified during Breach Time & Neural Heat
    float shift = (0.00048 + breachAmount * 0.0030 + neuralHeat * 0.0038) * (0.45 + edgeDist * 1.15);
    vec2 dir = edgeDist > 0.001 ? normalize(centeredUv) : vec2(1.0, 0.0);

    float r = texture(texture0, clamp(sampleUv + dir * shift, vec2(0.0), vec2(1.0))).r;
    float g = texture(texture0, sampleUv).g;
    float b = texture(texture0, clamp(sampleUv - dir * shift, vec2(0.0), vec2(1.0))).b;
    vec3 base = vec3(r, g, b);

    // Full-screen multi-tap pixel blur when Neural Heat approaches critical limit
    if (neuralHeat > 0.01)
    {
        vec2 blurStep = texel * (1.8 + 4.0 * neuralHeat);
        vec3 b0 = texture(texture0, clamp(sampleUv + vec2( blurStep.x,  blurStep.y), vec2(0.0), vec2(1.0))).rgb;
        vec3 b1 = texture(texture0, clamp(sampleUv + vec2(-blurStep.x,  blurStep.y), vec2(0.0), vec2(1.0))).rgb;
        vec3 b2 = texture(texture0, clamp(sampleUv + vec2( blurStep.x, -blurStep.y), vec2(0.0), vec2(1.0))).rgb;
        vec3 b3 = texture(texture0, clamp(sampleUv + vec2(-blurStep.x, -blurStep.y), vec2(0.0), vec2(1.0))).rgb;
        vec3 blurred = (base + b0 + b1 + b2 + b3) * 0.2;
        base = mix(base, blurred, 0.85 * neuralHeat);
    }

    // High-threshold dual-ring optical bloom targeting katana, plasma bolts, lasers & Cyan platform trims
    vec2 ringOffsets[8] = vec2[](
        vec2( 1.0,  0.0), vec2(-1.0,  0.0), vec2( 0.0,  1.0), vec2( 0.0, -1.0),
        vec2( 0.707,  0.707), vec2(-0.707,  0.707), vec2( 0.707, -0.707), vec2(-0.707, -0.707)
    );

    vec3 tightBloom = vec3(0.0);
    vec3 wideBloom = vec3(0.0);

    for (int i = 0; i < 8; i++)
    {
        vec3 sNear = texture(texture0, fragTexCoord + ringOffsets[i] * texel * 2.2).rgb;
        float lumNear = dot(sNear, vec3(0.2126, 0.7152, 0.0722));
        tightBloom += sNear * smoothstep(0.56, 0.96, lumNear);

        vec3 sFar = texture(texture0, fragTexCoord + ringOffsets[i] * texel * 6.8).rgb;
        float lumFar = dot(sFar, vec3(0.2126, 0.7152, 0.0722));
        wideBloom += sFar * smoothstep(0.60, 0.98, lumFar);
    }

    tightBloom /= 8.0;
    wideBloom /= 8.0;

    vec3 color = base + tightBloom * (0.78 + breachAmount * 0.28) + wideBloom * (0.62 + breachAmount * 0.30);

    if (breachAmount > 0.01)
    {
        float scan = sin(fragTexCoord.y * resolution.y * 1.15 + timeSec * 14.0) * 0.5 + 0.5;
        color *= 1.0 - (breachAmount * 0.11 * scan);
        vec3 overdriveTint = vec3(0.76, 1.08, 1.24);
        color = mix(color, color * overdriveTint, breachAmount * 0.40);
    }

    // Edge-weighted purple cyber-glitch static during Neural Heat overdrive
    if (neuralHeat > 0.01)
    {
        float borderMask = smoothstep(0.28, 0.90, max(abs(centeredUv.x) * 1.14, abs(centeredUv.y) * 1.24));
        float rowSlice = floor(fragTexCoord.y * 54.0);
        float timeTick = floor(timeSec * 24.0);
        float glitchGate = step(0.72 - neuralHeat * 0.20, hash21(vec2(rowSlice, timeTick)));
        float tearOffset = (hash21(vec2(rowSlice + 7.0, timeTick)) - 0.5) * 0.036 * neuralHeat * borderMask * glitchGate;

        vec3 tearSample = vec3(
            texture(texture0, vec2(clamp(fragTexCoord.x + tearOffset, 0.0, 1.0), fragTexCoord.y)).r,
            color.g,
            texture(texture0, vec2(clamp(fragTexCoord.x - tearOffset, 0.0, 1.0), fragTexCoord.y)).b);
        color = mix(color, tearSample, 0.75 * borderMask * glitchGate);

        float grain = hash21(floor(fragTexCoord * resolution * 0.45) + timeTick);
        float scanJitter = 0.5 + 0.5 * sin(fragTexCoord.y * resolution.y * 0.85 - timeSec * 32.0);
        vec3 neonViolet = mix(vec3(0.62, 0.10, 1.0), vec3(0.96, 0.14, 0.82), grain);
        float staticPulse = borderMask * neuralHeat * (0.28 + 0.42 * scanJitter * glitchGate + 0.30 * grain);
        color += neonViolet * (staticPulse * 0.55);
    }

    vec2 uv = fragTexCoord * 2.0 - 1.0;
    float vignette = 1.0 - dot(uv * vec2(0.52, 0.62), uv * vec2(0.52, 0.62)) * 0.32;
    color *= clamp(vignette, 0.58, 1.0);

    finalColor = vec4(color, 1.0) * fragColor;
}
