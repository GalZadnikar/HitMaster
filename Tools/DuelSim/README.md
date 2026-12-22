# Duel simulator

A fast copy of the duel rules (throws, ammo, boxes, bots, boosts), used for balancing. It plays about 150 duels per second and needs no Unity. Map hazards are not in it.

- Build: `gcc -O3 -march=native -ffast-math -o duelsim DuelSim.c -lm`
- `duelsim table 600`: win rate, length and hit rate of every hero at three bot skills
- `duelsim full 2800 0.6`: heroes with all boosts, first options against second options
- `duelsim tree 2400 0 7`: what each boost option is worth, in percent more wins
- `duelsim boxes 3000 0 7`: what each set of three box bonuses is worth against special + healing + speed (about 20 minutes; run 0 3 and 3 7 side by side)
- `duelsim level 1400` and `duelsim mix 5600`: how much hero levels count against skill

- `duelsim opt 3000 2 1 0.5`: one step of one hero (Boomer's second step), both options against having neither
- `duelsim ult 3000 4 0.5`: what a hero's ulti is worth
- `duelsim one 3000 3 0.6`: the win rate of one hero

It knows the thrown trap, the mega bomb, giant / tiny / double damage, pierce and lucky boxes. Heroes are counted 0 Chopper, 1 Blaze, 2 Boomer, 3 Prism, 4 Bombo, 5 Frost, 6 Gulp; the last number is the skill of the bots (0 to 1).

The numbers are in `cfg.h`. They are typed in by hand: when the roster, `Boosts.cs`, `BoxBonuses.cs` or `EnemyAI.cs` change, change them here too.
