// The living sky behind a legendary hero: on his cards (UiCosmic.shader) and on his page (MenuStage.shader).
// q: 0 in the middle, 1 = half of the shorter side of a card's window. stars: 1 = as large as on a card, 2 = half of that. The clouds are Art/Breakwater/CardClouds.png.
#ifndef HITMASTER_CARD_SKY
#define HITMASTER_CARD_SKY
float SkyHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float2 SkyTurn(float2 p, float a) { float s = sin(a), c = cos(a); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }
// four-pointed stars, one in every second cell, each with its own size and rhythm
float SkyStars(float2 p, float t, float px) {
    float2 cell = floor(p), f = frac(p) - .5;
    float seed = SkyHash(cell + 3.7), size = SkyHash(cell + 5.3);
    size = lerp(.12, .36, size * size);
    f -= (float2(SkyHash(cell), SkyHash(cell + 9.1)) - .5) * (1 - 2 * size);
    size *= .55 + .45 * sin(t * (1.6 + seed * 3) + seed * 40);
    float v = size * size * .13 - abs(f.x) * abs(f.y);
    return step(.42, seed) * saturate(v / max(px * size * .6, .0004) + .5) * step(max(abs(f.x), abs(f.y)), size);
}

half3 CardSky(float2 q, float t, float stars, half3 night, half3 violet, half3 warm, half3 cold, TEXTURE2D_PARAM(clouds, sampler_clouds)) {
    float r = length(q), px = max(fwidth(q.x), .0005);
    // the sky turns like water around a drain: the picture is wound up towards the middle, and all of it goes round
    float2 w = SkyTurn(q, 1.7 / (r + .55) - t * .42);
    half2 cloud = SAMPLE_TEXTURE2D(clouds, sampler_clouds, w * .34 + .5).rg;
    half fine = SAMPLE_TEXTURE2D(clouds, sampler_clouds, SkyTurn(q, 1.1 / (r + .5) - t * .27) * .85 + .3).g;
    // all mixing happens on the square root of the light, close to how a painter's colours mix
    half core = exp(-r * r * 1.5) * (1 + .18 * sin(t * 2.1));
    half pinks = saturate((cloud.r * .74 + fine * .26 - .43) * 3.7), blues = saturate((cloud.g * .74 + fine * .26 - .45) * 3.7);
    half3 col = lerp(sqrt(night), sqrt(violet), core * .62 + .10);
    col = lerp(col, sqrt(cold), blues * .80);
    col = lerp(col, sqrt(warm), pinks * .78);
    col += core * .12;
    // a ring of light runs outwards, over and over
    float ring = frac(t * .36);
    col = lerp(col, 1, smoothstep(.17, 0, abs(r - .25 - ring * 1.9)) * (1 - ring) * .30);
    // streaks of light like on the other cards, but these turn
    float turn = atan2(q.y, q.x) * (26 / 6.2831853) + 26 + t * .55, n = floor(turn);
    float3 own = frac(sin(fmod(n, 26.0) * float3(12.9898, 78.233, 37.719) + 1.7) * float3(437.5453, 291.731, 613.17));
    float reach = r - lerp(.80, 1.2, own.z);
    float wide = reach * lerp(.016, .055, own.y), off = abs(turn - n - .5 - (own.x - .5) * .5) * r * (6.2831853 / 26);
    col = lerp(col, half3(1, .93, .72), saturate((wide - off) / px + .5) * step(0, reach) * .50);
    // stars that stand still and twinkle, and gold dust that rises
    col = lerp(col, half3(1, .98, .94), SkyStars(q * 3.3 * stars + 1.3, t, px * 3.3 * stars));
    col = lerp(col, half3(1, .86, .45), SkyStars(q * 5.6 * stars + float2(7, -t * .2), t * 1.5, px * 5.6 * stars));
    // a shooting star every few seconds, never on the same way twice
    float lap = t / 2.7, age = frac(lap) * 2.6;
    float2 way = normalize(float2(-1, -.42 - .3 * SkyHash(floor(lap) + .3)));
    float2 from = float2(1.5, 1.35 - 1.5 * SkyHash(floor(lap) + 7.1)), d = q - from - way * age * 3.4;
    float along = dot(d, -way), side = abs(d.x * way.y - d.y * way.x);
    col += smoothstep(.034 * saturate(1 - along / .9), 0, side) * step(0, along) * saturate(1 - along / .9) * step(age, 1.2);
    return col * col;
}
#endif
