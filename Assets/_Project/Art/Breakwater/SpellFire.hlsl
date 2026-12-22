// The burning ball of Blaze, used by HandSpell.shader (in his hand) and UiFire.shader (on the season button).
// Needs _Ink, _Deep, _Main, _Bright, _Hot, _Glow, _Align and _Long to be declared before it.
#ifndef HITMASTER_SPELL_FIRE
#define HITMASTER_SPELL_FIRE
float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise(float2 p) {
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
}
float Fbm(float2 p) { return Noise(p) * .64 + Noise(p * 2.13 + 7.7) * .36; }
// crisp cartoon step with one pixel of smoothing
float Cut(float edge, float v) { float w = max(fwidth(v), .0005); return smoothstep(edge - w, edge + w, v); }

half4 Fire(float2 q, float t) {
    const float2 c = float2(0, -.42);
    const float R = .43;
    float2 p = q - c;
    float L = _Align > .5 ? _Long : 1;
    float h = saturate(p.y / (1.3 * L));
    // the flames: wider than the ball, licking up in separate tongues
    float2 s = p;
    s.x += (Fbm(float2(p.x * 2.1 + 9, p.y * 1.6 - t * 2.1)) - .5) * 1.05 * h;
    float top = (.6 + .74 * Fbm(float2(s.x * 4.2 + 3, p.y * .7 - t * 1.35))) * L;
    float wide = R * 1.3 * pow(saturate(1 - h * .8), .8);
    float f = 1 - length(float2(s.x / wide, p.y > 0 ? p.y / top : p.y / (R * 1.24)));
    half4 col = half4(_Ink.rgb, 1) * Cut(0, f);
    col.rgb = lerp(col.rgb, _Deep.rgb, Cut(.085, f));
    col.rgb = lerp(col.rgb, _Main.rgb, Cut(.24, f));
    col.rgb = lerp(col.rgb, _Bright.rgb, Cut(.43, f));
    // the hot ball
    float2 b = p / R;
    float d = length(b);
    float z = sqrt(saturate(1 - d * d));
    float2 uv = b / (z + .75);
    float lava = Fbm(uv * 2.6 + float2(t * .28, -t * .55));
    half3 ball = lerp(_Deep.rgb, _Main.rgb, Cut(-.52, dot(b, float2(-.45, .8)) + (lava - .5) * .5));
    ball = lerp(ball, _Bright.rgb, Cut(.53, lava + z * .08));
    ball = lerp(ball, _Hot.rgb, Cut(.7, lava + z * .08));
    ball = lerp(ball, _Hot.rgb, Cut(-.17, -length((b - float2(-.36, .42)) * float2(1, 1.35))));
    col.rgb = lerp(col.rgb, lerp(_Ink.rgb, _Deep.rgb, .35), 1 - Cut(1.0, d));
    col.rgb = lerp(col.rgb, ball, 1 - Cut(.905, d));
    col.a = max(col.a, 1 - Cut(1.0, d));
    float glow = saturate(1 - length(p * float2(1, .8) - float2(0, .1)) / .95);
    col.rgb += _Main.rgb * glow * glow * _Glow * (1 - col.a);
    return col;
}
#endif
