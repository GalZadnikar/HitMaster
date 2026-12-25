# Duel simulator

A fast copy of the duel rules (throws, ammo, boxes, bots, boosts), used for balancing. It plays about 150 duels per second and needs no Unity. Map hazards are not in it.

- Build: `gcc -O3 -march=native -ffast-math -o duelsim DuelSim.c -lm`
- `duelsim table 600`: win rate, length and hit rate of every hero at three bot skills
- `duelsim full 2800 0.6`: heroes with all boosts, first options against second options
- `duelsim tree 2400 0 7`: what each boost option is worth, in percent more wins
- `duelsim boxes 3000 0 7`: what each set of three box bonuses is worth against special + healing + speed (about 20 minutes; run 0 3 and 3 7 side by side)
- `duelsim level 1400` and `duelsim mix 5600`: how much hero levels count against skill
- `duelsim stages 300`: the win rate of every hero at three moments (level 1, level 6 with ulti, level 10) with Bronze, Gold and Diamond bots, plus how long a duel lasts
- `duelsim cols 400 511`: the same for the seven heroes of the game, every pair once (quicker; 511 = all nine columns, 1 = only the first, 256 = only the last), with the mean of a hero in the last column
- `duelsim row 1 400 511`: only one hero, here Blaze
- `duelsim ranks 3000`: every rank against every other, with the same hero level and with the hero levels they have at that rank
- `duelsim steps 4000`: only Gold against Bronze, Diamond against Gold, Diamond against Bronze

- `duelsim opt 3000 2 1 0.5`: one step of one hero (Boomer's second step), both options against having neither
- `duelsim ult 3000 4 0.5`: what a hero's ulti is worth
- `duelsim one 3000 3 0.6`: the win rate of one hero
- `duelsim new 700 7 11`: heroes 7 to 10 against the first seven, at three bot skills
- `./try.sh 7 1050 "-DQD=13" "-DQD=12 -DQR=1.6f"`: the same for one hero with other numbers, one line for each set (the names are the `#define`s at the top of `cfg.h`)

It knows Quill's handful, Rollo's mud bomb on a clock, Buzzy's five bees in a row and her big sister, Volt's three bolts, the thrown trap, the mega bomb, giant / tiny / double damage, pierce and lucky boxes. Heroes are counted 0 Chopper, 1 Blaze, 2 Boomer, 3 Prism, 4 Bombo, 5 Frost, 6 Gulp, 7 Quill, 8 Rollo, 9 Buzzy, 10 Volt; the last number is the skill of the bots (0 to 1).

Buzzy's second ulti (the big sister, a guard with health that hunts the opponent): `Bk=5 Bg=0 Bu=1.3 ./duelsim new 700 9 10`; the last line says how often she stings and how often she is beaten.

It also knows Blaze's fire (only the first shot of a full hand and the ulti set the ground on fire) and Frost's ulti (freezes for 2 seconds, the next hit breaks the ice).

Most numbers can be tried without a new build, as `NAME=value` in front of the command (the names are in `run.h`), for example `BDMG=30 BRL=2 ./duelsim row 1 400 511`.

The numbers are in `cfg.h`. They are typed in by hand: when the roster, `Boosts.cs`, `BoxBonuses.cs` or `EnemyAI.cs` change, change them here too.
