#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform vec2 resolution;
uniform float breachAmount;
uniform float timeSec;

out vec4 finalColor;

void main()
{
    vec2 texel = 1.0 / max(resolution, vec2(1.0));
    vec2 centeredUv = fragTexCoord - vec2(0.5);
    float edgeDist = length(centeredUv);

    // Edge-weighted chromatic aberration, intensified during Breach Time
    float shift = (0.00048 + breachAmount * 0.0030) * (0.45 + edgeDist * 1.15);
    vec2 dir = edgeDist > 0.001 ? normalize(centeredUv) : vec2(1.0, 0.0);

    float r = texture(texture0, fragTexCoord + dir * shift).r;
    float g = texture(texture0, fragTexCoord).g;
    float b = texture(texture0, fragTexCoord - dir * shift).b;
    vec3 base = vec3(r, g, b);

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

    vec2 uv = fragTexCoord * 2.0 - 1.0;
    float vignette = 1.0 - dot(uv * vec2(0.52, 0.62), uv * vec2(0.52, 0.62)) * 0.32;
    color *= clamp(vignette, 0.58, 1.0);

    finalColor = vec4(color, 1.0) * fragColor;
}
