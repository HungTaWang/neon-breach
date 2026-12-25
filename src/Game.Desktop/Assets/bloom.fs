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

    // Chromatic split intensifies during Breach Time
    float shift = 0.0007 + breachAmount * 0.0026;
    float r = texture(texture0, fragTexCoord + vec2(shift, 0.0)).r;
    float g = texture(texture0, fragTexCoord).g;
    float b = texture(texture0, fragTexCoord - vec2(shift, 0.0)).b;
    vec3 base = vec3(r, g, b);

    // 8-tap vibrant neon bloom over bright cyan/magenta/amber highlights
    vec3 bloom = vec3(0.0);
    vec2 offsets[8] = vec2[](
        vec2(-2.0, -2.0), vec2(2.0, -2.0), vec2(-2.0, 2.0), vec2(2.0, 2.0),
        vec2(-4.5, 0.0),  vec2(4.5, 0.0),  vec2(0.0, -4.5), vec2(0.0, 4.5)
    );

    for (int i = 0; i < 8; i++)
    {
        vec3 s = texture(texture0, fragTexCoord + offsets[i] * texel * 1.5).rgb;
        float lum = dot(s, vec3(0.2126, 0.7152, 0.0722));
        float w = smoothstep(0.42, 0.96, lum);
        bloom += s * w;
    }
    bloom /= 8.0;

    vec3 color = base + bloom * (0.85 + breachAmount * 0.35);

    // Subtle cyberpunk scanlines during Breach Time
    if (breachAmount > 0.01)
    {
        float scan = sin(fragTexCoord.y * resolution.y * 1.15 + timeSec * 12.0) * 0.5 + 0.5;
        color *= 1.0 - (breachAmount * 0.14 * scan);
        color = mix(color, color * vec3(0.75, 1.08, 1.22), breachAmount * 0.45);
    }

    // Soft cinematic edge vignette
    vec2 uv = fragTexCoord * 2.0 - 1.0;
    float vignette = 1.0 - dot(uv * vec2(0.55, 0.65), uv * vec2(0.55, 0.65)) * 0.32;
    color *= clamp(vignette, 0.58, 1.0);

    finalColor = vec4(color, 1.0) * fragColor;
}
