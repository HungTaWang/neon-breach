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
    // Sample white 1x1 base texture to keep default sampler bound cleanly
    float baseTex = texture(texture0, fragTexCoord).a;
    float u = clamp(fragTexCoord.x, 0.0, 1.0); // 0 = trailing tail, 1 = leading blade tip
    float v = clamp(fragTexCoord.y, 0.0, 1.0); // 0 = inner wake edge, 1 = outer cutting edge

    // Smooth blade taper along v + crisp white-hot monomolecular cutting edge
    float bodyProfile = smoothstep(0.0, 0.34, v) * smoothstep(1.0, 0.90, v);
    float whiteCore = smoothstep(0.74, 0.91, v) * smoothstep(1.0, 0.945, v) * smoothstep(0.18, 0.72, u);

    // Subtle 1-2px #FF007F chromatic fringe outside the white edge during peak first half (t < 0.5)
    float chromaActive = smoothstep(0.54, 0.04, progress);
    float outerChromaBand = smoothstep(0.89, 0.955, v) * smoothstep(1.0, 0.975, v) * smoothstep(0.28, 0.85, u);

    // Cyber digital erosion + horizontal scanline slicing toward the trailing tail (small u)
    float cell = hash21(vec2(floor(u * 38.0), floor(v * 20.0 + timeSec * 14.0)));
    float scan = 0.66 + 0.34 * sin((gl_FragCoord.y * 1.45) - (timeSec * 24.0));
    float wakeBudget = smoothstep(0.02, 0.68, u) * (1.0 - progress * 0.42);
    float dissolve = smoothstep(0.14, 0.84, wakeBudget + (cell - 0.5) * 0.44);
    float tailGate = mix(dissolve * scan, 1.0, smoothstep(0.62, 0.88, u));

    float endFade = 1.0 - smoothstep(0.68, 1.0, progress);

    vec3 rgb = primaryColor * (0.85 * bodyProfile);
    rgb = mix(rgb, whiteColor * 1.38, whiteCore);
    rgb += fringeColor * (outerChromaBand * chromaActive * 0.95);

    float alpha = baseTex * fragColor.a * max(bodyProfile * 0.82, max(whiteCore, outerChromaBand * chromaActive)) * tailGate * endFade;
    if (alpha < 0.01)
    {
        discard;
    }

    finalColor = vec4(rgb, clamp(alpha, 0.0, 1.0));
}
