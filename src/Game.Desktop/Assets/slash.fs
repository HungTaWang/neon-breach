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

    // Layer 3: Multi-tier cyan plasma body filling crescent cleanly without hollow center
    float outerEdgeMask = smoothstep(1.0, 0.88, v);
    float innerFade = smoothstep(0.0, 0.42, v);
    float plasmaBody = innerFade * outerEdgeMask * energyThreads;

    // Layer 2: Blinding white high-energy cutting core concentrated toward front outer edge
    float whiteCore = smoothstep(0.62, 0.86, v) * smoothstep(1.0, 0.935, v) * smoothstep(0.14, 0.72, u);

    // Layer 4: Iridescent spectral dispersion (#FF007F magenta & neon violet ribbons along outer rim + trailing mid shell)
    vec3 violetColor = vec3(0.56, 0.24, 1.0);
    float outerMagentaBand = smoothstep(0.84, 0.94, v) * smoothstep(1.0, 0.97, v) * smoothstep(0.18, 0.85, u);
    float midSpectralBand = smoothstep(0.18, 0.46, v) * smoothstep(0.76, 0.48, v) * (0.55 + 0.45 * ribbonWaveB);
    float chromaIntensity = 1.0 - smoothstep(0.55, 0.95, progress);

    // Pure digital plasma dissolution along tail: flowing data lines + soft fading mist (zero discrete dot sparks)
    float flowLines = 0.60 + 0.40 * sin((v * 48.0) + (u * 12.0) - (timeSec * 16.0));
    float dataStreakNoise = hash21(vec2(floor(u * 14.0), floor(v * 34.0 + timeSec * 10.0)));
    float tailRamp = smoothstep(0.0, 0.56, u);
    float tailMist = smoothstep(0.08, 0.82, tailRamp + (dataStreakNoise - 0.5) * 0.26) * mix(flowLines, 1.0, smoothstep(0.35, 0.80, u));

    float endFade = 1.0 - smoothstep(0.65, 1.0, progress);

    vec3 rgb = primaryColor * (plasmaBody * 0.92);
    rgb += violetColor * (midSpectralBand * chromaIntensity * 0.58);
    rgb += fringeColor * (outerMagentaBand * chromaIntensity * 1.05);
    rgb = mix(rgb, whiteColor * 1.62, whiteCore);

    float lumAlpha = max(plasmaBody * 0.78, max(whiteCore, max(outerMagentaBand, midSpectralBand * 0.52) * chromaIntensity));
    float alpha = baseTex * fragColor.a * lumAlpha * tailMist * endFade;
    if (alpha < 0.008)
    {
        discard;
    }

    finalColor = vec4(rgb, clamp(alpha, 0.0, 1.0));
}
