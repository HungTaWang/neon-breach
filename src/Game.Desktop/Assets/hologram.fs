#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform float timeSec;
uniform float seedPhase;

out vec4 finalColor;

void main()
{
    vec2 uv = fragTexCoord;

    // Subtle periodic signal glitch horizontal jitter
    float glitchBurst = step(0.955, sin(timeSec * 2.3 + seedPhase));
    float bandNoise = sin(uv.y * 42.0 + timeSec * 48.0);
    uv.x += glitchBurst * bandNoise * 0.018;

    vec4 tex = texture(texture0, uv);

    // Classic cyberpunk horizontal hologram scanlines
    float scan = 0.70 + 0.30 * sin((uv.y * 135.0) - (timeSec * 11.0));

    // Soft top/bottom atmospheric fade so giant holograms integrate cleanly in fog
    float edgeFade = smoothstep(0.0, 0.14, uv.y) * smoothstep(1.0, 0.86, uv.y);

    // Subtle signal flicker capped below harsh bloom overexposure
    float flicker = 0.90 + 0.10 * sin(timeSec * 17.0 + seedPhase);

    vec3 col = tex.rgb * fragColor.rgb * scan * flicker;
    float alpha = tex.a * fragColor.a * edgeFade * scan;
    finalColor = vec4(col, clamp(alpha, 0.0, 1.0));
}
