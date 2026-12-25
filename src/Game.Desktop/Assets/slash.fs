#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform float progress;
uniform float timeSec;
uniform vec3 primaryColor;
uniform vec3 whiteColor;
uniform vec3 fringeColor;

out vec4 finalColor;

float hash21(vec2 p)
{
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

void main()
{
    float baseTex = texture(texture0, fragTexCoord).a;
    float u = clamp(fragTexCoord.x, 0.0, 1.0); // 0 = trailing mist tail, 1 = leading blade tip
    float v = clamp(fragTexCoord.y, 0.0, 1.0); // 0 = inner wake, 1 = outer cutting edge

    // Multi-layered overlapping luminous energy ribbons flowing smoothly along arc
    float ribbonWaveA = 0.5 + 0.5 * sin((v * 22.0) - (u * 5.5) - (timeSec * 20.0));
    float ribbonWaveB = 0.5 + 0.5 * sin((v * 34.0) + (u * 3.5) - (timeSec * 28.0));
    float energyThreads = mix(0.68, 1.18, ribbonWaveA * 0.65 + ribbonWaveB * 0.35);

    // Layer 3: Multi-tier plasma body with flowing energy ribbons
    float outerEdgeMask = smoothstep(1.0, 0.88, v);
    float innerFade = smoothstep(0.0, 0.36, v);
    float plasmaBody = innerFade * outerEdgeMask * energyThreads;

    // Layer 2: Crisp blinding white high-energy cutting core concentrated toward outer front rim
    float whiteCore = smoothstep(0.74, 0.89, v) * smoothstep(0.985, 0.92, v) * smoothstep(0.16, 0.72, u);

    // Layer 4: Vivid magenta-crimson & neon-violet iridescence (for player magenta fringe; preserves crimson-orange for enemies)
    vec3 spectralShift = mix(fringeColor * vec3(1.0, 0.45, 0.10), vec3(0.76, 0.08, 1.0), smoothstep(0.15, 0.45, fringeColor.b));
    vec3 redPurple = mix(fringeColor, spectralShift, 0.48 + 0.32 * sin(v * 14.0 - u * 6.0));
    float innerSwirl = smoothstep(0.68, 0.10, v) * (0.58 + 0.42 * ribbonWaveB);
    float trailChroma = (1.0 - smoothstep(0.18, 0.82, u)) * smoothstep(0.06, 0.55, v);
    float outerChromaRim = smoothstep(0.86, 0.96, v) * smoothstep(1.0, 0.97, v) * smoothstep(0.10, 0.88, u);
    float chromaFade = 1.0 - smoothstep(0.68, 0.98, progress);

    // Pure digital plasma dissolution along tail: flowing data lines + soft fading mist (zero discrete dot sparks)
    float flowLines = 0.60 + 0.40 * sin((v * 48.0) + (u * 12.0) - (timeSec * 16.0));
    float dataStreakNoise = hash21(vec2(floor(u * 14.0), floor(v * 34.0 + timeSec * 10.0)));
    float tailRamp = smoothstep(0.0, 0.56, u);
    float tailMist = smoothstep(0.08, 0.82, tailRamp + (dataStreakNoise - 0.5) * 0.26) * mix(flowLines, 1.0, smoothstep(0.35, 0.80, u));

    float endFade = 1.0 - smoothstep(0.65, 1.0, progress);

    float chromaMix = clamp((innerSwirl * 0.62 + trailChroma * 0.52) * chromaFade, 0.0, 0.82);
    vec3 bodyColor = mix(primaryColor * 0.94, redPurple * 1.24, chromaMix);
    vec3 rgb = bodyColor * plasmaBody;
    rgb += redPurple * (innerSwirl * chromaFade * 0.46);
    rgb += fringeColor * (outerChromaRim * chromaFade * 1.45);
    rgb = mix(rgb, whiteColor * 1.65, whiteCore);

    float lumAlpha = max(plasmaBody * 0.82, max(whiteCore, max(outerChromaRim, innerSwirl * 0.62) * chromaFade));
    float alpha = baseTex * fragColor.a * lumAlpha * tailMist * endFade;
    if (alpha < 0.008)
    {
        discard;
    }

    finalColor = vec4(rgb, clamp(alpha, 0.0, 1.0));
}
