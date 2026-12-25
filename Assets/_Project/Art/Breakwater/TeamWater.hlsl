// For the ground around the islands (Lagoon, Caldera, Glade): in a 2v2 the shores are those of two wide courts.
// 1 = two wide courts are there, 0 = the duel's islands. Set by TeamCourt.Lay for all shaders.
float _TeamCourt;

// The second battle of the Arena mode is fought 60 m to the right of the first one: there everything is the same once more.
float2 TeamPlace(float2 p)
{
    if (_TeamCourt > .5 && p.x > 30) p.x -= 60;
    return p;
}

// Metres from the rim of the nearer court (15.6 x 12 m, corners of 1.55 m, their middles 6.9 m from the middle of the arena).
float TeamShore(float2 p)
{
    float2 q = abs(float2(p.x, abs(p.y) - 6.9)) - float2(6.25, 4.45);
    return length(max(q, 0)) + min(max(q.x, q.y), 0) - 1.55;
}
