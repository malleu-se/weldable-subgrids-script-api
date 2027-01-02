# WSAPI: the projector's own members, for the whole build

A companion mod for Weldable Subgrids (written against 1.2.0). It adds seven properties to every projector. Six have the
name, type and meaning of the projector's own member, but count every grid that is being built, not only the first. The
seventh, `WS.Hash`, is optional and has no counterpart in the game.

| Property | Type | What it is |
|---|---|---|
| `WS.TotalBlocks` | int | Blocks of all grids that are built |
| `WS.RemainingBlocks` | int | Of those, not placed: the cell is empty or holds another block type |
| `WS.BuildableBlocksCount` | int | Of those, can be placed now |
| `WS.RemainingArmorBlocks` | int | Of the remaining, blocks without a FatBlock |
| `WS.RemainingBlocksPerType` | `Dictionary<MyDefinitionBase, int>` | The other remaining blocks by type. A new copy for every read; types with nothing left are absent |
| `WS.IsFinished` | bool | `TotalBlocks > 0 && RemainingBlocks == 0`. Welding is not looked at, as in the game |
| `WS.Hash` | string | Eight hex digits that identify the blueprint, over the blocks `WS.TotalBlocks` counts. The same whatever is built already |

The six are counted here, from the holograms and the real grids; the hash comes from the blueprint the projector holds. The properties of Weldable Subgrids are not read, and
the game's first-grid numbers are never used in their place. For a blueprint of one grid the count gives the game's numbers.

## Limits

The `API` and `Hash` folders are written to be copied. The rest is what an outside mod needs and a version inside Weldable
Subgrids does not:

- **Only the first count of a projection is made at the read.** Later changes are counted in the background, at most once a
  second, so a read can be up to a second behind the blocks. The game's own members lag by up to two.
- **The six need a shown projection.** They are counted from the holograms. `WS.Hash` comes from the stored blueprint and
  needs none.
- **It counts from outside.** "Where the outside count can be wrong" lists the cases.

## What a read gives

| Phase | The six | `WS.Hash` |
|---|---|---|
| No blueprint, never projected | 0, false, an empty list, as the game's | `""` |
| A blueprint, but no holograms and never counted: projector off, or a world just loaded | The same | The hash |
| The holograms are there | A count of this projection, from the first read on, also in the frame the holograms come in | The hash |
| Projection finished, removed or switched off | The last count stays, as the game's does. Blocks placed right before the end are still counted | The hash |
| Next blueprint, its holograms not there yet | The last count, of the blueprint before | The hash of the new one |
| A count failed | 0 and false until the next projection, and one line in the game's log | The hash |

The game makes holograms in the background, a few frames after a world load, a new blueprint or switching on. Until they are there
nothing can be counted, and the total is not taken from the stored blueprint: with nothing remaining, that would read as finished.

**When a count runs.** The first count of a projection runs inside the first read, on the main thread. If no script reads in the
frame the holograms come in, it runs in the background at the end of that frame, and a read that comes before it is done counts by
itself. All later counts run in the background: that keeps their cost off the main thread, and the last changes before a finished
projection goes away are counted although nobody may be reading. All values read in one run of a script come from the same count,
because a background count is handed over between two frames.

A joint that got or lost its head, or a projection that was moved, starts a count at the end of the same frame. Any other change does when
the last count is a second old, at once or as soon as that second is over (the game: two). Nothing is saved with the world.

**The hash** is worked out at the first read of a blueprint and kept until the projector holds another one (or the world's
supergridding setting changes). When a projection is shown, its count is compared with the stored answer, once per blueprint. If they
differ, the counted one is used, since that is what is being built, and a line goes to the game's log. In a few cases the stored
blueprint does not settle what the game will make of it. Then the hash of the counted projection is used, and `""` while there is
none, with the reason in the log:

- a grid without a block list, or a block that is null;
- a block with an invalid orientation, or one of several cells with a cube definition (none in the unmodded game);
- two blocks of one grid with the same entity id;
- an old ladder, or a block without a subtype, for which there is no definition any more;
- with several grids: a grid without a valid stored position, or an unfinished joint part that the game turns at random.

A doubtful block matters only on the first grid, or on a grid that a joint on the way from it might lead to. Doubt about a position, or
a missing block list, matters on any grid.

**No search runs without an end.** The searches through the joints stop at a limit that no blueprint can reach. Reaching it is a failed count, or
for the hash `""`, with a line in the game's log.

A script cannot name `MyDefinitionBase`, so it reads the list with the game's own member as the pattern:

```
T Read<T>(string name, T without)
{
    var property = projector.GetProperty("WS." + name)?.As<T>();
    return property != null ? property.GetValue(projector) : without;
}
...
var types = Read("RemainingBlocksPerType", projector.RemainingBlocksPerType);
foreach (var item in types) Echo(item.Key + ": " + item.Value);
```

## The two layers

| Folder in `Data/Scripts/WSAPI` | What it is |
|---|---|
| `API` | The properties and when to register them. Knows nothing about counting. |
| `Companion` | Counts from outside. Only this mod needs it. |
| `Hash` | Not a layer: `WS.Hash` alone, optional. Reads the stored blueprint. Needs `API` and not `Companion`; nothing there needs it. |

The two layers meet in `API/IWholeBuild.cs`: one method that returns the `BuildCount` of a projector, and is asked
at every read.

`Hash` has three files: `WSHash` (the property, the formula, which answer is used), `StoredBlueprint` (which stored blocks the game
keeps) and `StoredJoints` (which stored grids joints lead to). The last two come from the integration mod for Printed by Mother.
`StoredJoints` repeats the rule of `Companion/JointPairs` for stored blocks, so that the folder can be taken alone.

## Importing it into Weldable Subgrids

1. Copy the `API` folder unchanged. Leave `Companion` out.
2. Fill a `BuildCount` where `Progress` goes over the holograms (`Look`). The numbers there are already the right ones. Two
   are new: for each hologram counted as remaining, add its `BlockDefinition` to `RemainingPerType` if it has a `FatBlock`,
   else add one to `RemainingArmor`. Hand over a new object when a count is complete, and keep the last one after the
   projection has ended.
3. Implement `IWholeBuild.Latest` with it. It is asked at every read, so count there when there is no count of the projection yet,
   as version 1 does. Call `WSProperties.Load` in `ProjectorSession.BeforeStart`, on the server.
4. Call `WSProperties.Unload` in `ProjectorSession.UnloadData`.

`WS.Hash` is separate. With it: copy the `Hash` folder too, pass `WSHash.Register` as the second argument of `WSProperties.Load`,
and that is enough: the hash then comes from the stored blueprint alone. For the comparison with the projection, and for the cases
the stored blueprint does not settle, also set `BuildCount.First` to the projector's `ProjectedGrid`, and add every block with a
`FatBlock` that you count in `Total`, placed or not, to `BuildCount.PerType`. Without the hash: leave the folder and the argument out,
and those two fields empty. To take it out of this mod, delete the folder and that argument in
`Companion/CompanionSession.cs`.

One thing to decide: `Progress` counts only while someone reads, and stops after 30 s. The game's members are always current. For
the same here, count without a reader, or finish a count inside the first read after a pause.

Your version 1 properties stay as they are. To rename the prefix, change `Prefix` in `API/WSProperties.cs`.

## How the outside count works, and what it relies on

- **Which holograms belong to a projector.** The game writes the projector on every hologram (`MyCubeGrid.Projector`) in the
  call that adds them, before the frame's first session update. Scripts run in the game's own session update (800), before this
  mod's (2000), so a script's read looks for new holograms by itself, and `UpdateBeforeSimulation` does when no script asked. Weldable
  Subgrids clears the projector in `UpdateAfterSimulation`, which is always later in the frame, whatever the order of the mods.
- **Where new holograms are.** The game puts them in place at the end of the frame they came in, so a read in that frame works the
  place out from the projector's offset and rotation, by the game's rule. At the end of the frame the real place is looked at, and if
  it differs there is a new count at once. Only a projector with a scale, which shows and does not weld, can differ.
- **Which grids are built.** Those reached from the first grid through rotors, hinges and pistons, in either direction. Bases
  and heads are paired by their place in the blueprint, with the tolerances of `Core/JointMatch`. A docked ship is not reached.
  Wheels come with their suspension and are not counted.
- **Which real grid a hologram is built on.** The one at the other end of the real joint, if that end has the blueprint's cell,
  turn and side up. Poses are not compared, so a hanging or turned arm is found. No such joint yet: everything on that grid is
  remaining.
- **What is buildable.** The first grid: the rule of the game's `CanBuild`, without the physics test, as the game counts. Other
  grids: the rule of `Shared/Cells`. While there is no real grid yet but the head stands free, the joint's base.

## Where the outside count can be wrong

Only `WS.BuildableBlocksCount`, unless noted. Each is exact once the count comes from inside.

- **A head alone on an unfinished rotor or hinge, not at the blueprint's angle.** Weldable Subgrids turns it before anything goes
  on it, so 0 is counted there. It gives up after five tries, and leaves a joint alone that stood before the world was loaded;
  then blocks can be placed and the count is too low by those that touch the head, until the joint is finished. The state is
  in `HeadRule` and cannot be seen.
- **A few frames** while a head is swapped or turned, or a base is being placed on a free head: too high or too low by the blocks
  that touch that joint.
- **Two unbuilt grids in a loop of joints.** Which joint leads and which closes the loop can be chosen differently: off by one head.
- **Placement that is refused** for something in the way, block limits or DLC is still counted, as in the game.
- **Right after a load** a joint can take a few frames to find its head. Until then the grid behind it counts as missing, in all values.
  This never reads as finished too early.
- **A saved blueprint of several grids, but Weldable Subgrids is not installed.** All grids are counted, and nobody builds the others.
  `WS.Hash` covers them too.

If a later version pairs joints differently, `Companion` and `Hash` have to follow.

## When the properties are registered

The game makes the projector's own controls when the first projector is made, and skips that if their list already exists.
A property added before then would cost every projector its controls. So `ProjectorWatch`, a component on each projector,
notes that one exists, and the properties are added at the next safe moment on the main thread:

- World with a projector: in `BeforeStart`. No script has run by then.
- First projector placed later: before that projector's first update, which is ahead of all script updates of that frame.

## What is checked

Checked off line against game version 1.211.019: all files compile with the game's own mod compiler and whitelist. The tests
run on grids and blocks of the game's own classes, filled by hand. For one grid, the results are compared with the game's own counting
code on the same blocks. Joints are attached by hand in the tests, and physics, the frame loop and Weldable Subgrids are played by
the tests.

Cost, measured there with half of the blocks placed, for a blueprint of 5,000 blocks:

| | Time | Where |
|---|---|---|
| The first read of the six, with the copy of the holograms | about 4 to 5 ms, up to about 6 ms with nothing placed | main thread, once per projection |
| The hash from the stored blueprint | about 1 ms | main thread, once per blueprint |
| A later count | about 3 to 5 ms | background, under 0.1 ms on the main thread |

It grows with the number of blocks: about 1 microsecond per block for the first read and 0.25 for the hash. The blocks in these tests are
simple ones, and the game itself was not running, so expect more in a real world.

Run in the game (1.211.019, single player) beside Weldable Subgrids 1.2.0 and alone. The six counts matched the real grids, the
game's own numbers for one grid, and Weldable Subgrids' version 1 numbers at every step checked. A script reading every value
from its constructor and on every tick got the hash at once, 0 for the six until the holograms were there, and from that tick
on counts equal to version 1, a tick before the game's own counters. `WS.Hash` equaled a separately computed value in every
case, also for a blueprint given to a projector that was off. The results, and what was not tested, are in
`docs/TEST_RESULTS.md` of the repository.
