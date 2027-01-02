# A script API for Weldable Subgrids that costs less to support

A proposal for the author of [Weldable Subgrids](https://steamcommunity.com/sharedfiles/filedetails/?id=3862422374),
with an example mod, tests and measurements. Written against Weldable Subgrids 1.2.0 and Space Engineers
1.211.019.

**The idea in one sentence:** if the mod's properties answered exactly as the projector's own members do, at
every read and for the whole build, a script could support the mod with about half the code it needs today.

The proposal comes in five steps, each useful without the ones after it. Version 1 can stay as it is, and
every stopping point is supported. The further the mod goes, the more of it scripts can afford to use.

If you are an agent, start with [AGENTS.md](AGENTS.md).

## The example mod

It provides the proposed properties beside Weldable Subgrids 1.2.0 and answers at the read, and parts of it
are written to be copied. It is built from outside the mod, so most of its code only rebuilds what the mod
already knows. Its limits are in [its README](mod/WSAPI_mod/README.md).

## Contents

| Path | What it is |
|---|---|
| [AGENTS.md](AGENTS.md) | The case in short: the example mod's limits, the two rules, the five steps with reasons for and against, the sizes, how to measure a script |
| [docs/API_PROPOSAL.md](docs/API_PROPOSAL.md) | The proposal in full |
| [docs/TEST_RESULTS.md](docs/TEST_RESULTS.md) | What was run in the game, with results, what was not, and how sizes were measured |
| [samples/](samples/) | Three scripts with the same behavior: unmodded game only, version 1, proposed |
| [mod/WSAPI_mod/](mod/WSAPI_mod/) | The example mod; see its README |
| [tests/](tests/) | Off-line checks |
| [gametest/](gametest/) | Code used for the in-game checks |

## The proposed properties

| Property | Type | Answers |
|---|---|---|
| `WS.TotalBlocks` | int | as `IMyProjector.TotalBlocks`, for the whole build |
| `WS.RemainingBlocks` | int | as `IMyProjector.RemainingBlocks` |
| `WS.BuildableBlocksCount` | int | as `IMyProjector.BuildableBlocksCount` |
| `WS.RemainingArmorBlocks` | int | of the remaining, the blocks without a `FatBlock` |
| `WS.RemainingBlocksPerType` | `Dictionary<MyDefinitionBase, int>` | as `IMyProjector.RemainingBlocksPerType` |
| `WS.IsFinished` | bool | total above 0 and remaining 0 |
| `WS.Hash` (optional) | string | identifies the blueprint as it will be built |

The prefix is a placeholder, and the name is the author's. Its length matters little: a script spells it once.

## What it saves

The three sample scripts, as the game counts them after packing:

| Script | MDK2 alone | + Mother Core `dev` optimizer | + post-pack optimizer |
|---|---|---|---|
| Unmodded game only | 482 | 472 | 464 |
| Also supports version 1 | 910 | 896 | 874 |
| Also supports the proposed properties | 653 | 643 | 635 |

In Printed by Mother itself, after all three stages: 534 to 608 characters for version 1, 313 to 319 for the
proposed properties. Optimizers shorten how code is spelled; they cannot remove the decisions a script has to
make. The details, and one caveat about the version 1 sample, are in [docs/API_PROPOSAL.md](docs/API_PROPOSAL.md).

## Trying the example mod

Copy `mod/WSAPI_mod` into the game's `Mods` folder and add it to a world together with Weldable Subgrids.
It also loads alone; for a blueprint of one grid its values then equal the game's.

## Running the off-line checks

Windows, with the .NET SDK and the game installed:

```
SEBin="<Space Engineers>\Bin64" sh tests/check.sh
```

It compiles the mod as plain C# 6, compiles it again with the game's own mod compiler and whitelist,
compiles the sample script as a programmable block script, and runs the unit tests (88 at the time of
writing). Nothing from the game is included here; the checks load it from your installation.

## Permission

Vilius, the author of Weldable Subgrids, may use, copy, change and distribute any and all code in this repository, in
Weldable Subgrids or anywhere else. No further permission is needed.

The repository carries no license beyond that.

## Status

The example mod ran in the game in single player, beside Weldable Subgrids 1.2.0 and alone. What was and was
not tested is in [docs/TEST_RESULTS.md](docs/TEST_RESULTS.md). No code of Weldable Subgrids is included.
