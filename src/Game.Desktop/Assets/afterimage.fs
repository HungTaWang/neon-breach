#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform vec2 texelSize;
uniform float timeSec;

out vec4 finalColor;

void main()
{
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.02)
    {
        discard;
    }

    vec2 stepUv = texelSize * 2.2;
    float minNeighborAlpha = min(
        min(texture(texture0, fragTexCoord + vec2(stepUv.x, 0.0)).a,
            texture(texture0, fragTexCoord - vec2(stepUv.x, 0.0)).a),
        min(texture(texture0, fragTexCoord + vec2(0.0, stepUv.y)).a,
            texture(texture0, fragTexCoord - vec2(0.0, stepUv.y)).a));

    float rim = clamp(tex.a - minNeighborAlpha, 0.0, 1.0);
    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

    // Crisp horizontal cyber-scanlines scrolling smoothly across the Sandevistan holographic silhouette
    float scan = 0.74 + 0.26 * sin((gl_FragCoord.y * 0.90) + (timeSec * 4.5));

    float intensity = (0.48 + (luma * 0.65) + (rim * 1.40)) * scan;
    vec3 rimWhiteCore = vec3(1.0) * (rim * 0.42);
    vec3 neonColor = (fragColor.rgb * intensity) + rimWhiteCore;

    float alpha = tex.a * fragColor.a * clamp(0.72 + rim * 0.40, 0.0, 1.0);
    finalColor = vec4(neonColor, alpha);
}
