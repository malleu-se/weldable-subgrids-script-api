# Notes for an agent reading this repository

You are probably reading this for the author of Weldable Subgrids (Steam Workshop 3862422374). It comes from
the author of Printed by Mother (PbM), a programmable block script that runs projector-based printers, and of
an optional integration mod that goes with it.

The repository makes a case for a script interface that costs scripts less to support, in five steps. Each
step is useful without the ones after it, and each matters less than the one before. Where to stop is the mod
author's decision, and every stopping point works: PbM supports Weldable Subgrids as it is today. What grows
with each step is how much of the mod a script can afford to use, in PbM and in any other script that has to
run both with and without the mod. For each step this file gives the reasoning, and also the reasons an
author might decide against it.

## Permission

Vilius, the author of Weldable Subgrids, may use, copy, change and distribute any and all code in this repository, in
Weldable Subgrids or anywhere else. No further permission is needed.
That covers the example mod, its `API` and `Hash` folders, the hash algorithm, the samples and the tests.

## The example mod

`mod/WSAPI_mod` provides the proposed properties beside Weldable Subgrids 1.2.0, and answers at the read. It
is built from outside the mod, so about 740 of its lines only rebuild what Weldable Subgrids already knows;
a version inside the mod needs the `API` folder and its own count. Its limits are in
`mod/WSAPI_mod/README.md`, and what was and was not tested is in `docs/TEST_RESULTS.md`.

What may be worth taking:

- the `API` folder: the properties and the safe moment to register them, about 130 lines, written to be
  copied unchanged;
- the `Hash` folder: the hash from the stored blueprint, separate from everything else;
- the unit tests, which compare each value with the game's own counting code on the same blocks.

## The idea, in two rules

1. **A value with the game's name has the game's meaning.** A script that must also run without the mod
   reads the mod's property where it exists and the projector's own member where it does not. If the two
   mean the same thing, that is one small helper, and nothing else in the script knows the mod exists. Every
   difference between them is code: in every script, for as long as that script is in use.
2. **A script that asks gets its answer at the read.** Not on its next run, and not as a value that means
   "ask again later". Version 1 already works this way while a projection is shown.

Version 1 can stay exactly as it is. Everything below can be added beside it.

## "Not known": -1, and what the game does instead

Version 1 answers -1 where it has no count. In 1.2.0 that is one state: the holograms are gone (the projector
was switched off, or the build finished) and nobody had read that projector in the 30 seconds before.
`UnfinishedBlocks` and `Progress` then read -1, and so do `RemainingBlocks` and `RemainingSubgrids` unless
the build had finished. `TotalBlocks` stays known. After an internal failure every number reads -1.

The game has no such value, and it already has its own way of having no count. Its members read 0 and an
empty list until the first count (after a world load, or with no blueprint), and they keep their last count
when a projection is switched off. Every script that reads a projector already copes with that: it does not
call a build finished on remaining 0 while the total is 0.

So, in order of preference:

- **No unknown at the read.** If the count can be made, or kept, for that one state, a script never has to
  ask what a value means. Whether that is worth its cost inside the mod is the author's to judge.
- **Otherwise, the game's kind of unknown.** Where the mod has no count, answer what the projector's own
  member reads when the game has none: total 0, remaining 0, an empty list, false. A script then needs no
  code for the mod's case that it does not already have for the game's.

**Could -1 be retired in version 1 itself?** It looks possible, and it may be less work than a second set of
properties:

- Replaced by a real count, it cannot hurt a script written against version 1. A script that handles -1 also
  handles every count; its "not known" branch just stops running.
- Replaced by 0, it can hurt one kind of script: one that tests `RemainingBlocks == 0` by itself and relies
  on -1 to keep that from reading as finished while the projector is off. Reporting the total as 0 in that
  state too, as the game does, protects every script that also checks the total, but it changes what
  version 1 says about the total there.

A second set of properties with the new behavior avoids the question. Two sets are no burden on anyone, and
the mod stays small either way.

## The five steps

| Step | The mod offers | What a script gains | Why an author might stop before it |
|---|---|---|---|
| 1 | Counts with the game's names and meaning, for the whole build | Support for 40 to 60 percent of the characters | A second set of properties to keep |
| 2 | An answer at every read, and never a special value | No code for "not known", none for a world load | The one state left needs counting the mod does not do today |
| 3 | A blueprint hash | A design is recognized at any time; the per-type list is no longer needed | The mod takes on a formula it then has to keep stable |
| 4 | An interface for other mods | Other mods agree with Weldable Subgrids by construction | It is a promise about the mod's inner state |
| 5 | `PbM_DLC` | A safe server restart without the integration mod | It solves another project's problem |

### Step 1: the game's names and meaning

Six properties: `TotalBlocks`, `RemainingBlocks`, `BuildableBlocksCount`, `RemainingArmorBlocks`,
`RemainingBlocksPerType` and `IsFinished`, each as the member of `IMyProjector` with that name, counted over
every grid that gets built. The table and the rules are in `docs/API_PROPOSAL.md`.

Version 1 has most of the numbers already, with names and meanings of its own: the buildable count is
`BuildableBlocks` where the game says `BuildableBlocksCount`, `IsComplete` means "placed and joined" where
the game's idea of finished is "nothing remains", and the counts may only be used after a check that they
are known. Each of those is a reasonable design by itself. Each is also a difference a script has to carry.

The per-type list, with the armor count that goes with it, is the only new counting in this step. It is here
for one purpose: without a hash from the mod, a script computes one from the total and that list. An author
who takes step 3 can leave both out.

### Step 2: an answer at every read

Version 1 is close. Two things remain:

- **The properties appear up to a second after a world load.** A script's first run then finds no mod,
  reads the game's first-grid counts, and can call a build finished. Guarding against that costs a
  version 1 script a flag it has to save (162 characters of source in the sample). Registering when the
  session starts removes it; `mod/WSAPI_mod/Data/Scripts/WSAPI/API/WSProperties.cs` shows the safe moment.
- **The one -1 state**, described above.

### Step 3: a hash

PbM keeps settings per design and finds them by a hash of the blueprint. If Weldable Subgrids offered that
hash (please name it `<something>Hash`), a script would need neither the total nor the per-type list for
identification, could recognize a build that is already under way, and would not have to switch a projector
on to look. The algorithm is in `mod/WSAPI_mod/Data/Scripts/WSAPI/Hash/WSHash.cs`, it is free to use, and its
format is stable from here on. It supersedes counting how many projections were loaded, though that count is
still a nice feature beside it.

The reason to decline is fair: the formula comes from another project, and offering it means keeping it.
The alternative is step 1's per-type list, from which any script can compute a hash of its own.

Whether or not the mod has a hash, the integration mod offers one as an array of strings under `PbM_Hash`,
widest first:

`[hash with all subgrids, Weldable Subgrids style hash (subgrids, no docked ships, no wheels), vanilla hash]`

Each entry answers a question a player has about the blueprint in the projector:

| Entry | What it covers | Why a player needs it |
|---|---|---|
| 1 | Everything the blueprint holds, docked ships and wheels included | Settings recorded for the design exactly as it was saved |
| 2 | What Weldable Subgrids builds here; equal to `WS.Hash` | Settings recorded for what this projector will actually print |
| 3 | What the game without the mod would keep of this blueprint: its largest grid | Every design recorded so far was recorded on the game without the mod. Its settings keep working the day a server adds Weldable Subgrids |

PbM loops over the array and takes the first hash it has settings for. Widest first means the most
specific record wins, and a design that has subgrids but was recorded without them is still found by the
last entry. So installing Weldable Subgrids can only add recognition; it never makes a known design unknown.

That is why the last entry is the vanilla hash and not the hash of the first stored grid. The game without
the mod keeps the grid with the most blocks, the earlier one on a tie. Weldable Subgrids puts the grid that
holds the projector first, which can be another grid. The last entry follows the game's rule, so it equals
what a projector without the mod reports for the same blueprint, in either order.

Without a subgrid mod the array has one entry. The array has no fixed length or labels on purpose: if
another mod of this kind appears with different limits, its hash can be added at the right place in the
order. The mod is free to offer the same style under a property name of its own.

### Step 4: for other mods

The integration mod is optional, and ideally nothing depends on it. It smooths over some multiplayer server
problems of the game. The part that matters here, the hash, can always be computed by the script instead,
but that is slow and noisy: the projector has to be switched on for a few seconds. With the integration mod,
on the unmodded game, a projector's hash is there at once, also while it is switched off.

With Weldable Subgrids installed and no hash from it, the integration mod has to work out by itself which
grids of a blueprint will be built and which hologram belongs to which projector. Weldable Subgrids clears
the link from a subgrid hologram to its projector. It can be rebuilt from outside, but that is slow, repeats
the mod's joint matching, and costs some main-thread time. Being able to ask would be better, and would keep
the two mods in agreement when the mod's rules change. The design is the section "For other mods" in
`docs/API_PROPOSAL.md`.

### Step 5: `PbM_DLC`

Not directly related, and the least important. The integration mod sets `PbM_DLC` on a projector: whether the
projection contains any DLC block. It works around a problem with multiplayer servers and restarts. PbM stops
a print after a server restart when the property is missing or `true`; continuing is not safe otherwise. It
is one value per projector, taken over the widest view the installed mods support. With Weldable Subgrids
that is the whole blueprint, even if the recognized part has no DLC. Full parity with the integration mod
would mean setting it too.

## Why characters decide this for a script

- A script has a hard limit of 100,000 characters, and it cannot update itself: a player has to paste a new
  version into every programmable block. A mod has neither problem.
- So knowledge about another mod is paid for in characters, in every script that supports that mod, for as
  long as the script is in use. The same knowledge inside the mod is paid for once.

**The three sample scripts** in `samples/` do the same thing: report a projector's progress and start a timer
once when the build is complete. Sizes as the game counts them, packed three ways:

| Script | MDK2 alone | + Mother Core `dev` optimizer | + post-pack optimizer |
|---|---|---|---|
| Unmodded game only | 482 | 472 | 464 |
| Also supports version 1 | 910 | 896 | 874 |
| Also supports the proposed properties | 653 | 643 | 635 |
| Added for version 1 | 428 | 424 | 410 |
| Added for the proposal | 171 | 171 | 171 |

An optimizer shortens how code is spelled. It cannot remove a decision the script has to make, so the
difference between the two interfaces is nearly the same after every stage.

One caveat, so the comparison is not read as better than it is: where the mod is present, the version 1
sample also waits for joints and welding (`IsComplete`, `UnfinishedBlocks`), which the other two do not.
Without that check it packs to 854, 841 and 819, so the fairest reading of the last two rows is 355 against
171.

**In PbM itself**, through all three stages, supporting version 1 adds 534 to 608 characters and supporting
the proposed properties adds 313 to 319. PbM has about a thousand characters for everything it does with
Weldable Subgrids, because room is kept for support of some popular scripts. Support for Weldable Subgrids
is one of three features that keep PbM from version 1.0, so it should be robust.

**How much the optimizers give**, on the whole of PbM:

| Printed by Mother | MDK2 alone | + Mother Core `dev` optimizer | + post-pack optimizer | Saved |
|---|---|---|---|---|
| The 0.2.0 candidate as it is built today, post-pack at its default rules | 104,966 | 97,323 | 95,621 | 9,345 (8.9%) |
| An earlier source (2026-12-23), post-pack at the furthest rules used with confidence | 104,280 | 96,640 | 92,632 | 11,648 (11.2%) |

- MDK2 alone is the packer with its full minifier. Without the other two stages PbM would not fit in a
  programmable block at all.
- "Used with confidence" means only rewrites after which the game's own compiler produces the identical
  program, method by method. The sample table above uses those rules too.
- Mother Core's optimizer is public; the last section says how to run it. The post-pack optimizer is not
  public yet. Optimizers like these are likely to be common before long.

**About the prefix.** The samples use `WS.` on the assumption that nothing else will claim it. The name is
the author's. Its length is not a real cost: a script spells a prefix once (38 characters more for
`WeldableSubgrids.` in the sample source), and a post-pack optimizer folds a repeated part of string literals
by itself. What costs characters is logic, not names.

## How Printed by Mother would use the API

- **Identification.** Without a hash from the mod, PbM computes one from `TotalBlocks` and
  `RemainingBlocksPerType`. That is the only reason it reads those two, and the reason they have to match
  the game's behavior exactly.
- **Pass-through.** People who use the Mother OS framework use PbM for projector logic, so PbM hands
  remaining blocks, buildable blocks and similar values to the rules they write. For those it needs the
  mod's values with the game's meaning.
- **That is the minimum** for PbM to support Weldable Subgrids: the properties used for hashing, and the
  ones passed through.
- **Not referenced:** some version 1 properties express things PbM already computes itself, such as
  completion. That is fine.
- **Wanted, if characters allow:** passing the mod's other properties through Mother as well. PbM does not
  need them itself, so this depends entirely on what the rest costs. Every character saved in steps 1 to 3
  is room for this.

Any script that supports Weldable Subgrids optionally meets the same costs. None of this is specific to PbM.

## Measuring a script yourself: MDK2 and Mother Core's optimizer

The first two size columns above can be reproduced with public tools. It needs Windows, the game installed,
and the .NET SDK, version 8 or newer.

1. Get Mother Core's `dev` branch (measured here at commit 869eff6):
   `git clone --branch dev https://github.com/lukejamesmorrison/mother-core`
2. Make the script an MDK2 project. Put its code in a file `Program.cs`, inside
   `namespace IngameScript { public partial class Program : MyGridProgram { ... } }`, under the `using`
   lines the code needs (for the samples: `System`, `Sandbox.ModAPI.Ingame`, `Sandbox.ModAPI.Interfaces` and
   `SpaceEngineers.Game.ModAPI.Ingame`).
   Beside it, a file `Sample.mdk.ini` with these lines:

   ```ini
   [mdk]
   type=programmableblock
   minify=full
   ```

   and `Sample.csproj`:

   ```xml
   <Project Sdk="Microsoft.NET.Sdk">
     <PropertyGroup>
       <TargetFramework>netframework48</TargetFramework>
       <RootNamespace>IngameScript</RootNamespace>
       <LangVersion>6</LangVersion>
       <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
       <Configurations>Release;Debug</Configurations>
       <Platforms>x64</Platforms>
       <PlatformTarget>x64</PlatformTarget>
     </PropertyGroup>
     <ItemGroup>
       <PackageReference Include="Mal.Mdk2.PbPackager" Version="2.2.11" PrivateAssets="all" />
       <PackageReference Include="Mal.Mdk2.References" Version="2.2.9" PrivateAssets="all" />
     </ItemGroup>
     <Import Project="..\mother-core\build\MotherCore.targets" />
   </Project>
   ```

   The `Import` line is all the optimizer needs. Adjust its path to where the clone is.
3. Build it into a folder of your choice:

   ```
   dotnet build Sample.csproj -c Release -p:MdkInteractive=no "-p:MdkArguments=-output <folder>" "-p:MotherCoreScriptPath=<folder>\Sample\script.cs"
   ```

   The log has a line such as `ScriptOptimizer: 653 -> 643 characters`, with the figure after each pass.
   The packed script is `<folder>\Sample\script.cs`.
4. For MDK2 alone, add `-p:MotherCoreOptimize=false -p:MotherCoreRemoveKeywords=false`.
5. Count as the game does, in UTF-16 units with each line end as one character. In PowerShell:
   ``((Get-Content -Raw script.cs) -replace "`r`n", "`n").Length``

Things to know:

- Without the two path arguments, MDK2 writes into the game's own script folder,
  `%AppData%\SpaceEngineers\IngameScripts\local\<project name>`, and the optimizer rewrites the script there.
  That is the normal way to install a script, but not what a measurement wants.
- Without `-p:MdkInteractive=no`, a build on a machine without MDK Hub opens a browser page.
- The optimizer accepts a pass when the script still compiles. It does not prove that behavior is unchanged.
  Read "Optimization safety boundaries" in `build/README.md` of Mother Core before shipping a script packed
  with it, and test the result in the game.
- The optimizer can also be run directly on a packed script and a list of references; the same README has
  the commands.

## Where things are

| Path | What it is |
|---|---|
| `docs/API_PROPOSAL.md` | The proposal in full: what a version 1 script must know, the proposed properties and rules, the hash, the interface for other mods |
| `docs/TEST_RESULTS.md` | What was run in the game and what was not, and how the sizes were measured |
| `samples/` | Three small scripts with the same behavior: the unmodded game only, version 1, proposed |
| `mod/WSAPI_mod/` | The example mod. Its README has its limits and the steps to bring its `API` folder into Weldable Subgrids |
| `tests/` | Off-line checks: the game's mod compiler and whitelist, and unit tests on the game's own classes |
| `gametest/` | The code used for the in-game checks |

## Facts to keep straight

- `WSAPI_mod` reads none of the version 1 properties and never substitutes the game's first-grid numbers. It
  counts the whole build itself, from outside. Inside Weldable Subgrids its `Companion` folder is not needed.
- The statements about version 1 come from reading Weldable Subgrids 1.2.0, and from running beside it in
  game version 1.211.019. A later version may differ.
- No code of Weldable Subgrids is in this repository.
- `PbM_Hash` is `[hash with all subgrids, Weldable Subgrids style hash, vanilla hash]`. The second entry
  equals `WS.Hash`. The third is the hash of the grid the game without the mod keeps (the largest), which is
  not always the first stored grid.
- Sizes are the game's count: UTF-16 units, line ends as one character. Packer: MDK2 PbPackager 2.2.11 with
  `minify=full`; Mother Core `dev` at 869eff6 with keyword removal; the post-pack optimizer with the rules
  each table names.
- Not tested: a dedicated server. The full list is in `docs/TEST_RESULTS.md`.
