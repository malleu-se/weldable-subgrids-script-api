# Weldable Subgrids: a script API that costs less to support

Draft, 2027-01-01, written against Weldable Subgrids 1.2.0 (API version 1). For the mod's author. The short
version, the steps and the reasons for and against each of them are in `AGENTS.md`; this is the detail.

## The point

A script that must also work without the mod cannot just read the mod's properties. With API version 1 it has
to decide when the mod's numbers may be used, combine three values to know a build is finished, and remember
across a world load that the mod was counting. All of that is knowledge about the mod's inner state, written
again in every script, inside the 100,000 characters a script has.

If each property answered the way the projector's own member does, at every read, for the whole build, that
knowledge would live in the mod, once. A script would then read the mod's property where it exists and the
game's member where it does not, and nothing more.

Version 1 can stay as it is; everything here can be added beside it. The parts are in order of how much they
matter, and each is useful without the ones after it. How far to take it is the author's choice. The further
it goes, the more of the mod a script can afford to use.

## About the example mod

`WSAPI_mod`, in this repository, provides the proposed properties beside Weldable Subgrids 1.2.0 and answers
at the read. It is built from outside the mod, so most of its code only rebuilds what the mod already knows.
Its own README has its limits.

## Two scripts, same behavior

Both report a projector's progress and start a timer once when the build is complete, and both work without
the mod. `0_vanilla_only.cs` is the script before it knows about the mod.

| Script | Source | MDK2 alone | + Mother Core `dev` optimizer | + post-pack optimizer |
|---|---|---|---|---|
| `0_vanilla_only.cs` | 658 | 482 | 472 | 464 |
| `1_current_api.cs` (API version 1) | 1,322 | 910 | 896 | 874 |
| `2_proposed_api.cs` (proposal below) | 919 | 653 | 643 | 635 |
| Added for version 1 | 664 | 428 | 424 | 410 |
| Added for the proposal | 261 | 171 | 171 | 171 |

- Source: characters of code as written, with comments, blank lines and indentation left out.
- The other columns: the whole script as the game counts it. Packed by MDK2 (PbPackager 2.2.11,
  `minify=full`), then by the ScriptOptimizer of Mother Core's `dev` branch (commit 869eff6, with keyword
  removal), then by a post-pack optimizer that is not public yet, using only rules after which the game's
  compiler produces the identical program. `AGENTS.md` says how to reproduce the first two.
- All three scripts compile against the game's script references (C# 6, off line). None was run in the game.
  The proposed properties exist in the example mod.
- One caveat: where the mod is present, the version 1 script also waits for joints and welding (`IsComplete`,
  `UnfinishedBlocks`), which the other two do not. Without that check it packs to 854, 841 and 819, so the
  fairest reading of "added for version 1" is 372, 369 and 355.

Where the added characters go, in source characters:

| Part | API version 1 | Proposed | What it is |
|---|---|---|---|
| Reading a property that may not exist | 203 | 165 | the same helper; the 38 are the longer prefix, spelled once |
| The three counts | 184 | 96 | version 1: decide "known" first, then take every count from one side |
| Complete | 115 | 0 | version 1: `IsComplete`, plus `UnfinishedBlocks`, which can stay -1 (the caveat above) |
| World load | 162 | 0 | version 1: a saved flag, so a build the mod was counting cannot end on the game's first-grid counts |
| Total | 664 | 261 | |

The helper is a one-time cost. What a script pays per value it reads is the rest, and that part grows with
every further count a script uses.

## What a version 1 script has to know

1. `RemainingBlocks` is -1 when the build is not known: the holograms are gone and nobody had read the
   projector in the 30 seconds before. `TotalBlocks` can be known while it is -1. So the counts may only be
   used together, after a check.
2. A projector the mod does not handle (a display-only one) reads 0 everywhere, which looks like "nothing to
   build". So the check also needs a total above 0.
3. `IsComplete` means placed and joined, not welded. Finished also needs `UnfinishedBlocks`, which is -1 if
   nobody read it before the projection went away.
4. The properties appear up to a second after a world loads. A script that resumes then sees no mod, reads the
   game's counts, and finds the build complete as soon as the first grid is.

## The proposed properties

A second set of properties under its own prefix, with version 1 left as it is, since its names and meanings
are promised to stay. (Whether -1 could be dropped from version 1 itself instead is the next section.)

The prefix is the author's to choose. The samples use `WS.` on the assumption that nothing else will claim
it. Its length matters little: a script spells a prefix once (38 characters more for `WeldableSubgrids.` in
the sample), and a post-pack optimizer folds a repeated part of string literals by itself.

Each property has the name, type and meaning of the projector's own member, counted over every grid of the
build instead of the first.

| Property | Type | Answers |
|---|---|---|
| `WS.TotalBlocks` | int | as `IMyProjector.TotalBlocks`, for the whole build |
| `WS.RemainingBlocks` | int | as `IMyProjector.RemainingBlocks`: the cell is empty or holds another block |
| `WS.BuildableBlocksCount` | int | as `IMyProjector.BuildableBlocksCount`: can be placed now |
| `WS.RemainingArmorBlocks` | int | of the remaining, the blocks without a `FatBlock` |
| `WS.RemainingBlocksPerType` | `Dictionary<MyDefinitionBase, int>` | of the remaining, the others, by type |
| `WS.IsFinished` | bool | total above 0 and remaining 0; welding is not looked at, as in the game |

The rules, each taken from how the game treats its own members:

1. **Answered at the read.** Version 1 counts at once when a script first reads a projector, and keeps that
   count fresh while it is read. That is the behavior to keep: what a script reads is a count of the world
   as it is, not one that is on its way.
2. **Never a special value.** Where there is a count, the count. Where there is none, what the projector's
   own member reads when the game has none: 0, false and an empty list before the first count, and the last
   count once a projection is finished, removed or switched off. Version 1's -1 comes from the one state it
   does not count: the holograms are gone, and nobody had read in the 30 seconds before. Either that state
   gets a count too (from the stored blueprint, or by keeping a count for every shown projection as the game
   does), or it answers as the game does when it has none.
3. **One count for all values.** Every value a script reads in one run comes from the same count, and typed
   blocks plus armor blocks equal remaining.
4. **The per-type list as the game gives it:** the same definition objects as keys, a new dictionary on every
   read, a type with nothing remaining is absent. A script cannot write the name `MyDefinitionBase`, but it
   can take the dictionary through `var`.
5. **Only what is built is counted.** A grid no joint leads to (a docked ship) and a wheel that comes with
   its suspension are not in any number, or remaining would never reach 0.
6. **There before the first script runs.** Version 1 registers after simulation on every 60th tick, so a
   script always runs at least once without it after a world load. Register from the session's `BeforeStart`
   if the world has a projector, else in the first projector's first update. Not earlier: the game makes the
   projector's own controls with the first projector, and only if their list does not exist yet.

## Could version 1 itself drop -1?

It looks possible, and it may be less work than a second set.

- **Replaced by a real count,** -1 cannot be missed by a script written against version 1. Such a script
  handles every count already; its "not known" branch just stops running.
- **Replaced by 0,** it can hurt one kind of script: one that tests `RemainingBlocks == 0` by itself and
  relies on -1 to keep that from reading as finished while the projector is off. `TotalBlocks` stays known
  in that state today, so a script that also checks the total is not protected by it. Reporting the total as
  0 there too, as the game does, protects every script that checks the total, but changes what version 1
  says about the total.

So counting in that state is safe for everyone, and answering 0 there is a small change of meaning inside
names that were promised to stay. A second set avoids the question, and two sets are no burden on anyone.

## What optimizers change, and what they do not

Script authors increasingly pack their scripts with more than MDK2's minifier. On the whole of Printed by
Mother, as the game counts it:

| Printed by Mother | MDK2 alone | + Mother Core `dev` optimizer | + post-pack optimizer | Saved |
|---|---|---|---|---|
| The 0.2.0 candidate as it is built today, post-pack at its default rules | 104,966 | 97,323 | 95,621 | 9,345 (8.9%) |
| An earlier source (2026-12-23), post-pack at the furthest rules used with confidence | 104,280 | 96,640 | 92,632 | 11,648 (11.2%) |

Without the two later stages the script would not fit in a programmable block. So an optimizer is worth
about a tenth of a large script, and tools like these are likely to be common before long.

What they do is shorten how code is spelled: names, keywords, literals, repeated parts of strings. What they
cannot do is remove a decision the script has to make. That is why the difference between the two sample
scripts is nearly the same in every column of the first table, and why, in Printed by Mother itself,
supporting version 1 still adds 534 to 608 characters after all three stages where the proposed properties
add 313 to 319. Names are cheap for a script. Logic is not.

## What we read these for, and `WS.Hash`

Our script uses the six values in two different ways.

Three it only passes on to its own users, as progress and as conditions they write rules on:
`RemainingBlocks`, `BuildableBlocksCount` and `IsFinished`. For those, the game's meaning is all that matters.

The rest it reads for one purpose: to recognize which blueprint a projector holds. It keeps settings per
design, and finds them by a hash of what the design contains: the projector's grid size, `TotalBlocks`, and
the count of each block type from `RemainingBlocksPerType`. A script has no other way to tell one blueprint
from another. That is why the per-type list is on the list above at all, and why it has to be the game's
list exactly, with the same keys.

Getting that hash from counts is the most expensive thing our script does with a projector. The per-type list
only describes the whole blueprint while nothing is built, so the script has to switch the projector on, wait
for the projection to settle, and read it before the first block is placed. A build that is already under way
cannot be identified at all.

The mod knows the blueprint itself, so it could give the answer directly:

| Property | Type | Answers |
|---|---|---|
| `WS.Hash` | string | identifies the blueprint as it will be built; `""` when there is none |

- **What is hashed** is exactly what `WS.TotalBlocks` counts: every grid a joint leads to, no docked ships, no
  wheels that come with a suspension. Two projectors that would build the same thing read the same hash.
- **It does not change during the build.** It describes the blueprint, not what is left of it, so a script
  can read it at any time, also after a world load in the middle of a build.
- **The formula** is 32-bit FNV-1a over the text `size|total|type=count|type=count...`, with the types that
  have a `FatBlock`, named by their definition's `ToString()` and sorted ordinally, written as eight hex
  digits. For a blueprint of one grid it is what a script computes today from the game's own members, so
  settings saved for a design keep working.

With `WS.Hash`, a script like ours would need neither `WS.TotalBlocks` for identification nor the per-type
list, and rule 4 above could be dropped. Inside Weldable Subgrids the hash could come from the stored
blueprint, at the moment a script reads it, and so also answer while the projector is switched off. The
example mod does this from outside, with code taken from the integration mod; the cost is that it has to
decide a second time, from stored data, which grids a joint leads to.

The reason to leave it out is a fair one: the formula comes from another project, and offering it means
keeping it. The per-type list is the alternative; any script can compute a hash of its own from that.

In `WSAPI_mod` the hash is a folder of its own (`Hash`), with its one property. It can be taken or left
without touching the rest.

## For other mods: which hologram belongs to which projector

The properties above are for scripts. Another mod has a different problem: it can see every hologram grid in
the world, but not which projector a subgrid hologram belongs to.

The game names the projector on each hologram when it makes them (`MyCubeGrid.Projector`), and Weldable
Subgrids takes that name off the subgrid holograms shortly after. A mod that wants the link today has to
catch the holograms in the frame they appear, before the name is gone, and can never learn about a hologram
that is rebuilt or moved later. `WSAPI_mod` does exactly that, and its README lists what it costs. The same
goes for the question of what will be built: the projector's stored blueprint holds every grid, but only
Weldable Subgrids knows which of them a joint leads to.

Both are one lookup inside the mod. The usual way to offer them is the game's mod message channel: the mod
sends a table of delegates once, under a number of its choosing, and any mod that registered a handler for
that number keeps them. Only game types cross the boundary, so neither mod needs the other's code.

| Entry | Delegate | Answers |
|---|---|---|
| `ProjectorOf` | `Func<IMyCubeGrid, IMyProjector>` | the projector a hologram grid belongs to, or null |
| `Holograms` | `Action<IMyProjector, ICollection<IMyCubeGrid>>` | adds the projector's hologram grids, the first grid first |
| `BuiltGrids` | `Action<IMyProjector, ICollection<int>>` | adds the indexes, in the projector's stored blueprint, of the grids that are built: no docked ships, no wheels |
| `Changed` | `Action<Action<IMyProjector>>` | registers a callback for when a projector's projection is set, replaced or removed |

On the mod's side this is a dictionary and one call:

```csharp
const long Channel = 3862422374; // any fixed number; the Workshop id is a common choice

var api = new Dictionary<string, Delegate>
{
    { "ProjectorOf", new Func<IMyCubeGrid, IMyProjector>(ProjectorOf) },
    { "Holograms", new Action<IMyProjector, ICollection<IMyCubeGrid>>(Holograms) },
    { "BuiltGrids", new Action<IMyProjector, ICollection<int>>(BuiltGrids) },
    { "Changed", new Action<Action<IMyProjector>>(callback => changed += callback) },
};
MyAPIGateway.Utilities.SendModMessage(Channel, api);            // once the session has started
MyAPIGateway.Utilities.RegisterMessageHandler(Channel, message => // and again for a mod that asks later
{
    if (message as string == "request") MyAPIGateway.Utilities.SendModMessage(Channel, api);
});
```

What it makes possible, with our own use as the example:

- **Identify a blueprint while the projector is off.** `BuiltGrids` plus the stored blueprint is everything
  a mod needs to compute a hash like `WS.Hash` without a projection. Without it a mod has to repeat the
  joint matching, and will disagree with Weldable Subgrids the day that rule changes.
- **Check a count against the holograms.** A mod that predicts what a blueprint turns into can compare with
  what is really shown, for subgrids as it can today for the first grid.
- **No polling.** `Changed` replaces looking at every projector on a timer to notice a new blueprint.
- **Tools that show or measure a projection** (overlays, block lists, welder helpers) can cover the whole
  build instead of the first grid.

This part is not in `WSAPI_mod`: from outside, the link is only there in the frame the holograms appear.

## A working example

`WSAPI_mod` is a small mod that provides these properties from outside, beside Weldable Subgrids 1.2.0,
without reading version 1. It is in three parts:

- `API`: the properties and their registration, about 130 lines. At every read it asks one interface for
  the projector's count and knows nothing else. This part is meant to be copied into Weldable Subgrids
  unchanged.
- `Hash`: `WS.Hash` from the stored blueprint, optional, needing only `API`.
- `Companion`: the count itself, rebuilt from what any mod can see. Inside Weldable Subgrids it is not
  needed: `Progress` already has the holograms, their real grids and which of them are built, and already
  counts at a first read.

Its README lists where a count from outside can be wrong; all of those cases come from state only
Weldable Subgrids has, and disappear once the count is made inside it. It has been compiled with the game's
mod compiler, tested off line, and run in the game beside Weldable Subgrids 1.2.0, where its numbers matched the real grids and version 1 in every check made,
`WS.Hash` included. The results are in
`TEST_RESULTS.md`.

## Still missing after this

- **Finished, then damaged.** `UnfinishedBlocks` in version 1 counts every block below full integrity, so a
  block that was welded up and later dented holds a build open for a script that waits for welding. Blocks
  that once reached full integrity during the build should not count again.
