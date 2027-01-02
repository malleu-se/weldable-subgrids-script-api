# In-game test code

The code behind `docs/TEST_RESULTS.md`. It is a record of what was run, not a test suite that runs by itself.

- `scripts/`: programmable block scripts that log every `WS.` value beside the game's own on each run, into
  their Custom Data. `logger_hash.cs` also logs `WS.Hash`. These work in any world.
- `counts/` and `hash/`: fragments of C# that were executed inside the running game through a developer
  console plugin, as the body of a coroutine (hence `yield break`). They use the game's internal classes, so
  they do not work as a mod or a script. To reuse them you need a way to run C# in the game's process.
  - `counts/hdr.cs` goes in front of every other fragment of `counts/`; it finds the test rig and defines
    the read helpers. `counts/rig.cs` builds the rig.
  - The `counts/s_*.cs` fragments are from the first run and stand alone; they address that run's rig by
    entity id, so the ids have to be replaced.
  - `hash/hx.cs` goes after `hdr.cs` and in front of the fragments of `hash/`; it defines the separately
    computed expected hash (`hx`). `g1.cs` to `g5.cs` are the comparison with `PbM_Hash`.
- `read/`: `a.cs` reads everything and the logging script's record after a load; `g7.cs` reads in
  the frame a blueprint is set and the frames after, with the projection moved; `g8.cs` gives a blueprint to a
  projector that is off. `hash/g6.cs` is the docked-grid case with the projection moved and turned. They go
  after `counts/hdr.cs` and `hash/hx.cs`. `scripts/logger_read.cs` logs every change of the seven values,
  from the constructor on, on every tick.
- `GAMETEST_DIR` in a fragment stands for this folder.

The test worlds and exported grids are not included: they hold player identities.
