# Test results

Space Engineers 1.211.019, single player, Steam offline. Mods: Weldable Subgrids 1.2.0 and `WSAPI_mod` from
this repository, unless a section says otherwise. The game log showed no mod exceptions in any run. Single runs; nothing here was repeated for statistics.

"Version 1" means Weldable Subgrids' own `WeldableSubgrids.` properties. "The game's own" means the
projector's members, which cover the first grid only.

## Off line

`tests/check.sh`: the mod compiles with the game's own mod compiler and whitelist (10 files, no messages), the
proposed sample script compiles as a programmable block script, and 88 unit tests pass. The tests run on
grids and blocks of the game's own classes; for one grid the counts are compared with the game's own counting
code on the same blocks.

## Counts: one grid and a rotor arm

| Check | Result |
|---|---|
| World loads with both mods | Both compiled and loaded; all of the projector's own controls present, plus the `WS.` properties |
| A script reads them | A logging script found all six in its constructor and first run, and read the per-type list |
| One grid, built block by block | `WS.` equal to the game's total, remaining and buildable at every step; finished at the end, and still finished after the projection was removed |
| `WSAPI_mod` alone, without Weldable Subgrids | The same one-grid run, the same match with the game |

A 19-block build, 14 on the base and 5 on the arm. The base had already lost 6 blocks:

| Step | Expected remaining | `WS.` remaining / buildable | Version 1 | The game's own |
|---|---|---|---|---|
| Arm whole | 6 | 6 / 1 | 6 / 1 | 6 / 1 |
| Arm loses reactor and outer armor | 8 | 8 / 2 | 8 / 2 | 6 / 1 |
| Arm down to its head | 10 | 10 / 2 | 10 / 2 | 6 / 1 |
| Head gone too | 11 | 11 / 1 | 11 / 1 | 6 / 1 |

Armor plus typed blocks equaled remaining at every step, and the rotor head appeared in the per-type list
once it was gone.

## Counts: four grids, real welding, reload

A 22-block build on four grids: a base, a rotor arm, a second rotor on that arm, and a hinge.

| Check | Result |
|---|---|
| Blocks removed one at a time, down to 10 of 22 missing | `WS.` remaining and buildable equal to the real grids and to version 1 at all seven steps; armor plus typed equaled remaining each time |
| Chain of two joints | Counts stayed right with the second rotor's head gone, then the rotor itself, then the block under it |
| Rebuild by a ship welder, base block | Placed; `WS.` remaining 10 to 9 |
| Rebuild by a ship welder, arm blocks | Reactor, rotor and rotor head placed within 2 seconds; `WS.` remaining 9 to 6 |
| Unconnected grid in the blueprint (stand-in for a docked ship) | Not counted by either mod: total 16, not 19 |
| Wheel | Not counted by either mod; removing the wheel left the build finished, removing the suspension made it unfinished |
| Projection removed | The last count stays, as in the game |
| A script's first run after a world load | All six properties present in the constructor and in the first run |
| World loaded in the middle of a build | The script read 1 remaining right after the load (a missing rotor head), which was true |
| Blueprint of 2,780 blocks on 3 grids | Total and remaining 2,780; the game's own counter read 2,740 |

Observed along the way:

- **A lone missing rotor head is not rebuilt.** With the rotor present and only its head gone, the welder
  placed nothing in 6 seconds and both mods reported buildable 0. Such a build stays at 1 remaining.
- **Cost.** A tick of `WSAPI_mod` in which nothing is counted took about 0.001 ms on the main thread, worst
  0.06 ms. The tick in which a count runs was not measured in the game; off line it is in `check.sh`'s
  output.

## Answer at the read, and `WS.Hash`

With the integration mod for Printed by Mother as a third mod. The rig is a base with rotor arms; the joints
in these runs are rotors only. For each blueprint the expected hash was computed separately, from the
blueprint's grids with the same formula.

A script read all seven values in its constructor and on every tick (`gametest/scripts/logger_read.cs`) and
logged each change.

| Moment | The six | `WS.Hash` | The game's own |
|---|---|---|---|
| Constructor, after a world load | 0, false, empty | `8a4924f7`, the right one, from the stored blueprint | 0 |
| Tick 1, no holograms yet | the same | the same | 0, not projecting |
| Tick 2, holograms there | total 16, remaining 1: equal to version 1 | the same | still 0 |
| Tick 3 | unchanged | the same | total 10, its first grid |

Through every later case the log went straight from one count to the next. No tick had empty values while a
projection was shown, and on each new projection the six were right one tick before the game's own counters.

| Case, read from outside a script | Result |
|---|---|
| New blueprint (16 joined blocks and a free grid of 2), projection moved up 3 cells | In the frame it was set: the old count, hash `""` (the game had not stored it yet). One frame later: total 16, remaining 16, hash `6ee849d7`, equal to the expected value and to version 1. The game's own followed a frame after that |
| Projection moved back | Remaining 13, buildable 4: equal to version 1 |
| Projector off, then on | The count and the hash stay |
| Blueprint given to a projector that is off, never shown | Hash `c8c2753a`, equal to the expected value without the free grid. The six keep the count of the blueprint before, as the game's own do. A read in the same tick as the change still gave `""`: the stored blueprint is read once per tick |

`WS.Hash` against the integration mod's `PbM_Hash`, an array, widest first: every stored grid, then the grids
that get built (what `WS.Hash` covers), then the vanilla hash: the grid the game without the mod keeps. In
every row `WS.Hash` also equaled the separately computed value.

| Blueprint | `WS.Hash` | `PbM_Hash` | Equal to |
|---|---|---|---|
| 16 joined blocks and a stored free grid of 3 | `8a4924f7` | `0519d1a1`, `8a4924f7`, `0afee374` | entry 2 |
| Base and rotor arm (11 + 5); off, then on | `6ee849d7` | `6ee849d7`, `6ee849d7`, `c8c2753a` | entries 1 and 2 |
| Base, arm and a wheel | `da421b35` | `9e3cdce8`, `da421b35`, `c8ac767a` | entry 2 |
| Base, arm, wheel and a free grid of 2 | `da421b35` | `19be0dea`, `da421b35`, `c8ac767a` | entry 2 |
| The same, projection moved and turned; then off | `da421b35` | unchanged | entry 2 |
| One grid (12 blocks) | `c8ac767a` | `c8ac767a`, `c8ac767a`, `c8ac767a` | all three |

The last entry against the game without the mod. The same two-grid blueprint (base 11 blocks, arm 5) was
picked by the game's own routine in a world without Weldable Subgrids, and stored with all its grids in a
world with it, once in each order:

| World | Order in the blueprint | Stored | `PbM_Hash` |
|---|---|---|---|
| No subgrid mod, the game's pick | arm first | base only | `c8c2753a` |
| No subgrid mod, the game's pick | base first | base only | `c8c2753a` |
| Weldable Subgrids, all grids kept | arm first | arm and base | `6ee849d7`, `6ee849d7`, `c8c2753a` |
| Weldable Subgrids, all grids kept | base first | base and arm | `6ee849d7`, `6ee849d7`, `c8c2753a` |

The last entry equals the hash of the game without the mod in both orders.

## Not tested

- A piston or a hinge in the game; off line only.
- A dedicated server, or any multiplayer session.
- A small-grid projector in the game (off line only).
- A hinge whose head is built before its base.
- Two largest grids of equal size in the game (off line only), and a blueprint picked through the blueprint
  screen with Weldable Subgrids reordering it; the order was set by hand.
- A ship really docked with connectors; a free grid in the blueprint stood in for it.
- The main-thread cost of the tick in which a count runs, in the game.
- The three sample scripts in `samples/` in the game. They compile off line; the logging scripts in
  `gametest/scripts` use the same read helper and did run.
- The mod-to-mod interface of the proposal. It is a design; no code for it exists here.

## Sizes

Not a game test, but measured, on 2026-12-31. All sizes in this repository are the game's count: UTF-16 units, with each line
end as one character.

| Stage | Tool |
|---|---|
| MDK2 alone | PbPackager 2.2.11 with `minify=full`, references 2.2.9 |
| + Mother Core `dev` optimizer | ScriptOptimizer of Mother Core's `dev` branch at commit 869eff6, with keyword removal |
| + post-pack optimizer | Not public yet. Only rules after which the game's compiler produces the identical program, unless a table says "default rules" |

- The three sample scripts were packed at each stage in a scratch project. After each pack, a comparison of the compiled
  methods of source and pack reported the same program.
- The steps in `AGENTS.md` for the first two stages were run exactly as written, on `2_proposed_api.cs`: 653 with MDK2 alone,
  643 with the optimizer.
- The figures for Printed by Mother come from its own builds: the 0.2.0 candidate on 2026-12-31, the other row on 2026-12-23.
  Its code is not in this repository.
- The version 1 sample without its check of `IsComplete` and `UnfinishedBlocks` was packed the same way: 854, 841 and 819.
