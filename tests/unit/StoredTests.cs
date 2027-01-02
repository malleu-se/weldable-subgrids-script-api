using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRageMath;
using WSAPI;
using WSAPI.Companion;

// The answer at the read, and the hash from the stored blueprint.
partial class Tests
{
    BuildCount Now => ((IWholeBuild)session).Latest(projector as IMyProjector);

    // ---- the count at the read
    public void The_first_read_counts_in_the_frame_the_holograms_come()
    {
        Project(Hull("Armor", "Rotor"), Arm(At(0, 1.2, 0), "RotorTop", "Armor", "Gyro")); // nothing of the session has run yet
        Expect(5, 5, 1); Equal("Gyro=1 Rotor=1 RotorTop=1", Text(PerType));
        var first = Now; slow = true; Frame(); Equal(0, jobs.Count); Equal(true, ReferenceEquals(first, Now)); // and it was right: no second count
        slow = false; ship.Put("Armor", 0, 1, 0); Frame(60); Expect(5, 4, 1); // the arm is still known
    }
    public void The_first_read_finds_what_stands_although_the_holograms_are_not_in_place_yet()
    {
        ship.Put("Armor", 0, 1, 0);
        var hologram = World.Grid(At(70, 3, 3)); hologram.Put("Armor", 5, 2, 1); hologram.Put("Gyro", 5, 3, 1); hologram.Put("Lamp", 6, 2, 1);
        Project(At(-5, -1, -1), hologram); // the first block one cell above the projector
        Expect(3, 2, 2); slow = true; Frame(); Equal(0, jobs.Count); SameAsTheGame(); Expect(3, 2, 2);
    }
    public void The_first_read_of_a_turned_projection()
    {
        ship.Put("Armor", 0, 1, 0);
        World.Set(projector, "m_projectionRotation", new Vector3I(1, 2, -1));
        var turn = MatrixD.CreateFromQuaternion(projector.ProjectionRotationQuaternion); turn.Translation = new Vector3D(0, World.Cell, 0);
        var hologram = Hull("Armor", "Gyro"); hologram.Put("Lamp", 1, 0, 0); hologram.Put("Long", 0, 0, 1);
        Project(turn, hologram); Expect(4, 3, 3); slow = true; Frame(); Equal(0, jobs.Count); SameAsTheGame(); Expect(4, 3, 3);
    }
    public void Holograms_go_where_the_game_puts_them()
    {
        // The game's own placing on the same objects, for random offsets, turns, first blocks and ships.
        var random = new Random(3); Func<int> some = () => random.Next(-5, 6);
        for (int run = 0; run < 50; run++)
        {
            SetUp(); ship.Move(MatrixD.CreateFromYawPitchRoll(run, 2 * run, 3 * run) * MatrixD.CreateTranslation(100 * some(), some(), some()));
            var hologram = World.Grid(MatrixD.CreateFromYawPitchRoll(some(), some(), some()) * At(some(), some(), some()));
            hologram.Put("Armor", some(), some(), some()); hologram.Put("Gyro", 9, 0, 0);
            Project(hologram); place = null;
            World.Set(projector, "m_projectionOffset", new Vector3I(some(), some(), some())); World.Set(projector, "m_projectionRotation", new Vector3I(random.Next(-2, 3), random.Next(-2, 3), random.Next(-2, 3)));
            Equal(2, WS<int>("TotalBlocks"));
            var p = ((Dictionary<long, Projection>)World.Get(session, "projections"))[7]; var ours = (MatrixD)World.Get(p, "firstPose");
            var game = World.GamePose(projector);
            Equal(true, Vector3D.Distance(ours.Translation, game.Translation) < 0.01 && ours.Forward.Dot(game.Forward) > 0.99999 && ours.Up.Dot(game.Up) > 0.99999);
        }
    }
    public void The_next_blueprint_is_counted_at_the_first_read()
    {
        Project(Hull("Armor")); ship.Put("Armor", 0, 1, 0); Frame(60); Expect(1, 0, 0);
        Unproject(); Expect(1, 0, 0); // no holograms yet: the last count, as the game's
        Project(At(0, 0, 1), Hull("Gyro", "Gyro")); Expect(2, 2, 2);
    }
    public void A_read_does_not_wait_for_a_count_that_is_on_its_way()
    {
        slow = true; Project(Hull("Armor", "Gyro")); Frame(); Equal(1, jobs.Count); Expect(2, 2, 1);
        var first = Now; RunJobs(); Equal(true, ReferenceEquals(first, Now)); // the other one comes too late
    }
    public void All_values_of_one_run_are_of_one_count()
    {
        Project(Hull("Armor", "Gyro")); Equal(2, WS<int>("TotalBlocks")); ship.Put("Armor", 0, 1, 0); Expect(2, 2, 1); // changed between two reads
        Frame(60); Expect(2, 1, 1);
    }
    public void A_paste_preview_does_not_disturb_a_read()
    {
        var paste = Hull("Gyro"); World.Set(paste, "m_isPreview", true); entityAdded(paste); Expect(0, 0, 0);
        Project(Hull("Armor")); Expect(1, 1, 1); Frame(); Expect(1, 1, 1);
        Equal(0, ((System.Collections.ICollection)World.Get(session, "added")).Count);
    }
    public void A_count_that_fails_at_the_read_is_not_tried_again()
    {
        Project(Hull("Armor", "Gyro")); var cells = World.Get(ship, "m_cubes"); World.Set(ship, "m_cubes", null); Expect(0, 0, 0);
        World.Set(ship, "m_cubes", cells); Expect(0, 0, 0); Frame(100); Expect(0, 0, 0);
        Project(Hull("Armor")); Expect(1, 1, 1);
    }
    public void A_blueprint_that_was_never_shown_counts_nothing()
    {
        projector.Hold(World.Store(Hull("Armor", "Gyro"))); Frame(5); Expect(0, 0, 0); Equal(false, WS<bool>("IsFinished")); ExpectHashOnly(2, "Gyro=1");
    }

    // ---- the hash from the stored blueprint
    string StoredHash()
    {
        if (projector.Held() == null) return "";
        int total; var types = new Dictionary<MyDefinitionBase, int>();
        string why = new StoredBlueprint().Count((IMyProjector)projector, projector.Held(), settings.EnableSupergridding, types, out total);
        return why ?? WSHash.Format("Large", total, types);
    }
    static MyObjectBuilder_CubeBlock Block(string name, int x, int y = 0, int z = 0) => World.Store(World.Definition(name).Id, new Vector3I(x, y, z));
    static MyObjectBuilder_CubeGrid Stored(params MyObjectBuilder_CubeBlock[] blocks) => new MyObjectBuilder_CubeGrid { CubeBlocks = blocks.ToList(), PositionAndOrientation = MyPositionAndOrientation.Default };
    string HashOf(params MyObjectBuilder_CubeGrid[] blueprint) { projector.Hold(blueprint); frame++; return WS<string>("Hash"); }
    static string Hashed(int total, string types) => Reference.Format("Large", total, Types(types));

    public void Hash_of_a_projector_that_is_off_follows_its_blueprint()
    {
        Equal(Hashed(2, "Gyro=1"), HashOf(Stored(Block("Armor", 0), Block("Gyro", 1))));
        Equal(Hashed(1, "Lamp=1"), HashOf(Stored(Block("Lamp", 0))));
        projector.Hold(Stored(Block("Gyro", 0))); Equal(Hashed(1, "Lamp=1"), WS<string>("Hash")); // looked up once per frame
        frame++; Equal(Hashed(1, "Gyro=1"), WS<string>("Hash"));
        Equal("", HashOf()); projector.Hold(null); frame++; Equal("", WS<string>("Hash"));
    }
    public void Hash_after_a_projection_is_the_next_blueprint_s()
    {
        Project(Hull("Armor", "Gyro")); Frame(); ExpectHash(2, "Gyro=1"); Unproject(); Frame();
        projector.Hold(World.Store(Hull("Lamp"))); Frame(); ExpectHashOnly(1, "Lamp=1"); Expect(2, 2, 1); // the six stay with what was counted
    }
    public void Hash_reads_the_stored_joints()
    {
        Project(Hull("Piston"), Arm(At(0, 4.5, 0), "PistonTop", "Hinge"), Arm(At(0, 5.5, 0), "HingeTop", "Gyro")); ExpectHash(5, "Piston=1 PistonTop=1 Hinge=1 HingeTop=1 Gyro=1");
        Project(Hull("Armor", "HingeTop"), Arm(At(0, 1, 0), "Hinge", "Gyro")); ExpectHash(4, "HingeTop=1 Hinge=1 Gyro=1"); // from the head to its base
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0)), Arm(At(0, 0.2, 0))); ExpectHash(1, "Rotor=1");
    }
    public void Hash_of_the_projection_wins_where_the_two_differ()
    {
        Project(Hull("Armor", "Gyro")); projector.Hold(World.Store(Hull("Lamp"))); // as a mod can do it
        Equal(Hashed(2, "Gyro=1"), WS<string>("Hash")); Frame(); Equal(Hashed(2, "Gyro=1"), WS<string>("Hash"));
    }
    public void Hash_that_is_not_certain_needs_a_projection()
    {
        Action<MyObjectBuilder_CubeGrid[]> unknown = blueprint =>
        {
            SetUp(); Equal("", HashOf(blueprint));
            Project(Hull("Armor", "Gyro")); projector.Hold(blueprint); Equal(Hashed(2, "Gyro=1"), WS<string>("Hash"));
            Unproject(); Frame(); Equal(Hashed(2, "Gyro=1"), WS<string>("Hash")); // remembered for this blueprint
        };
        unknown(new[] { Stored(Block("Armor", 0), null) });
        unknown(new MyObjectBuilder_CubeGrid[] { null });
        var twins = Stored(Block("Gyro", 0), Block("Lamp", 1)); foreach (var block in twins.CubeBlocks) block.EntityId = 9; unknown(new[] { twins });
        var lost = Stored(Block("RotorTop", 0)); lost.PositionAndOrientation = null; unknown(new[] { Stored(Block("Rotor", 0)), lost });
        unknown(new[] { Stored(new MyObjectBuilder_Ladder { SubtypeName = "Old", BlockOrientation = MyBlockOrientation.Identity }) });
        // A doubtful grid that no joint can lead to does not matter.
        Equal(Hashed(1, "Rotor=1"), HashOf(Stored(Block("Rotor", 0)), Stored(Block("Gyro", 0), null)));
        Equal("", HashOf(Stored(Block("Rotor", 0)), Stored(Block("RotorTop", 0), null)));
    }
    public void Hash_leaves_out_what_the_game_drops()
    {
        Equal(Hashed(2, "Lamp=1"), HashOf(Stored(Block("Long", 0), Block("Gyro", 0, 0, 2), Block("Lamp", 0, 0, 3))));  // in a cell that is taken
        Equal(Hashed(1, ""), HashOf(Stored(Block("Armor", 0), World.Store(new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), "Unknown"), Vector3I.One))));
        var small = Stored(Block("Armor", 0), Block("Gyro", 1)); small.GridSizeEnum = MyCubeSize.Small;
        Equal("", HashOf(small)); settings.EnableSupergridding = true; Equal(Hashed(2, "Gyro=1"), WS<string>("Hash")); // no new blueprint, but the setting
    }
    public void Hash_of_blocks_the_game_replaces()
    {
        var plain = (MyObjectBuilder_CubeBlock)new MyObjectBuilder_MotorStator { SubtypeName = "Gyro", BlockOrientation = MyBlockOrientation.Identity };
        Equal(Hashed(1, "Gyro=1"), HashOf(Stored(plain)));                          // the subtype under another type
        Equal(Hashed(1, "Lamp=1"), HashOf(Stored(World.Store(new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), "LampRed"), Vector3I.Zero))));
    }
    public void Hash_of_armor_that_is_not_built_up()
    {
        var staged = new MyCubeBlockDefinition
        {
            Id = new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), "Staged"), Size = Vector3I.One, MaxIntegrity = 100, BlockTopology = MyBlockTopology.Cube,
            BuildProgressModels = new[] { new MyCubeBlockDefinition.BuildProgressModel { BuildRatioUpperBound = 0.5f } }
        };
        World.LoadDefinitions(staged);
        Func<float, string> built = percent => { var block = World.Store(staged.Id, Vector3I.Zero); block.BuildPercent = percent; return HashOf(Stored(block)); };
        string armor = Hashed(1, ""), model = Reference.Format("Large", 1, new Dictionary<MyDefinitionBase, int> { { staged, 1 } });
        Equal(armor, built(1)); Equal(armor, built(0.5f)); Equal(model, built(0.49f));
    }

    // ---- which stored grids joints lead to. Places in meters on a large grid, axes straight up unless given.
    static StoredJoints.Grid G() => new StoredJoints.Grid { World = MatrixD.Identity };
    static StoredJoints.Grid With(StoredJoints.Grid grid, bool head, bool piston, double y, double x, Vector3D? up)
    {
        (head ? grid.Heads : grid.Joints).Add(new StoredJoints.End { Piston = piston, Position = new Vector3D(x, y, 0), Up = up ?? Vector3D.Up, Reach = head ? 0 : (piston ? 10 : 0) + 2 * World.Cell });
        return grid;
    }
    static StoredJoints.Grid Motor(StoredJoints.Grid grid, double y, double x = 0, Vector3D? up = null) => With(grid, false, false, y, x, up);
    static StoredJoints.Grid Piston(StoredJoints.Grid grid, double y) => With(grid, false, true, y, 0, null);
    static StoredJoints.Grid Head(StoredJoints.Grid grid, double y, double x = 0, Vector3D? up = null) => With(grid, true, false, y, x, up);
    static StoredJoints.Grid PistonHead(StoredJoints.Grid grid, double y, Vector3D? up = null) => With(grid, true, true, y, 0, up);
    static StoredJoints.Grid Doubtful(StoredJoints.Grid grid) { grid.Why = "doubt"; return grid; }
    static void Reached(string expected, params StoredJoints.Grid[] grids)
    {
        string why = StoredJoints.FindReached(grids.ToList(), World.Cell);
        Equal(expected, why ?? string.Join(" ", Enumerable.Range(0, grids.Length).Where(i => grids[i].Reached)));
    }
    public void Stored_heads_along_and_beside_the_axis()
    {
        foreach (double y in new[] { 0, 0.42, 4.99, -1.24 }) Reached("0 1", Motor(G(), 0), Head(G(), y));
        foreach (double y in new[] { 5.01, -1.26 }) Reached("0", Motor(G(), 0), Head(G(), y));
        foreach (double y in new[] { 0, 10, 14.99 }) Reached("0 1", Piston(G(), 0), PistonHead(G(), y));
        Reached("0", Piston(G(), 0), PistonHead(G(), 15.01));
        Reached("0 1", Motor(G(), 0), Head(G(), 1, 0.249)); Reached("0", Motor(G(), 0), Head(G(), 1, 0.251));
        var grids = new List<StoredJoints.Grid> { Motor(G(), 0), Head(G(), 0, 0.1) }; StoredJoints.FindReached(grids, 0.5); Equal(false, grids[1].Reached); // a small projector
    }
    public void Stored_heads_tilted_and_upside_down()
    {
        Func<double, Vector3D> tilted = dot => new Vector3D(Math.Sqrt(1 - dot * dot), dot, 0);
        foreach (double dot in new[] { 0.9951, -0.9951 }) Reached("0 1", Motor(G(), 0), Head(G(), 0, 0, tilted(dot)));
        foreach (double dot in new[] { 0.9949, -0.9949 }) Reached("0", Motor(G(), 0), Head(G(), 0, 0, tilted(dot)));
        Reached("0", Piston(G(), 0), PistonHead(G(), 0.4, Vector3D.Down));
        Reached("0 2", Motor(G(), 0), Head(G(), 0.1, 0, Vector3D.Down), Head(G(), 2)); // an upright one goes first
    }
    public void Stored_kinds_and_own_heads_do_not_pair()
    {
        Reached("0", Motor(G(), 0), PistonHead(G(), 0)); Reached("0", Piston(G(), 0), Head(G(), 0));
        Reached("0 1", Head(Motor(G(), 0), 0), Head(G(), 1)); Reached("0", G(), Head(Motor(G(), 0), 0));
    }
    public void Stored_joints_on_one_axis()
    {
        Reached("0 1 2", Motor(G(), 0), Motor(Head(G(), 0.4), 2.5), Head(G(), 2.9));
        Reached("0 1 2", Motor(Motor(G(), 0), 2), Head(G(), 2.1), Head(G(), 4.5));
        Reached("0", Motor(G(), 0), Head(G(), 1), Head(G(), 1.12)); Reached("0 1", Motor(G(), 0), Head(G(), 1), Head(G(), 1.13)); // the tie
        Reached("0", Motor(G(), 0), Head(G(), 1), Motor(G(), 0.05)); Reached("0", Motor(G(), 0), Head(G(), 1), Motor(G(), 0.9));
        Reached("0", Motor(G(), 0), Head(G(), 1), Head(G(), 1.05), Head(G(), 0.2, 0, Vector3D.Down)); // unclear: not tried upside down
        Reached("0", Motor(G(), 0), Head(G(), 2), Head(G(), 2.1)); Reached("0 1 2", Motor(G(), 0), Motor(Head(G(), 2), 2.15), Head(G(), 2.1)); // a head less
    }
    public void Stored_ways_through_the_grids()
    {
        Reached("0 1 2 3", Motor(G(), 0), Head(G(), 20), Motor(PistonHead(G(), 12), 20), Piston(Head(G(), 0), 5), G());
        Reached("0 1 2", Head(G(), 0), Motor(Motor(G(), 0), 0, 30), Head(G(), 0, 30));
        Reached("0 1", Motor(Motor(G(), 0), 0, 30), Head(Head(G(), 0), 0, 30)); // a loop
        Reached("0", G(), Motor(G(), 0), Head(G(), 0)); // joined to each other, not to the first
        var first = Motor(G(), 0); var second = Head(G(), 0);
        first.World = MatrixD.CreateRotationZ(1) * MatrixD.CreateTranslation(5, 6, 7); second.World = MatrixD.CreateTranslation(0, 1, 0) * first.World; Reached("0 1", first, second);
        second.World = MatrixD.CreateTranslation(0, 9, 0) * first.World; Reached("0", first, second);
    }
    public void Stored_places_that_are_not_known()
    {
        var lost = G(); StoredJoints.Place(lost, null); Reached("grid 3 of 3: no stored position", Motor(G(), 0), Head(G(), 0), lost); Reached("0", lost);
        var broken = G(); StoredJoints.Place(broken, new MyPositionAndOrientation(new Vector3D(double.NaN, 0, 0), Vector3.Forward, Vector3.Up)); Equal("an invalid stored position", broken.NoPlace);
        Reached("grid 2 of 3: doubt", Motor(G(), 0), Doubtful(Head(G(), 0)), G()); Reached("0 1", Motor(G(), 0), Head(G(), 0), Doubtful(Head(G(), 50)));
        Reached("grid 3 of 3: doubt", Motor(G(), 0), Head(G(), 0.4), Doubtful(Head(G(), 0.45))); // it takes the clear choice away
        Reached("grid 1 of 2: doubt", Doubtful(Motor(G(), 0)), Head(G(), 0)); Reached("0", Doubtful(Motor(G(), 0)), Head(G(), 50));
    }
    public void Stored_place_of_a_block_is_the_middle_of_its_cells_and_the_model_offset()
    {
        var grid = G(); // a large rotor base of two cells
        StoredJoints.Add(grid, StoredJoints.Kind.Motor, new Vector3I(1, 2, 3), new Vector3I(1, 3, 3), MyBlockOrientation.Identity, new Vector3(0, -1.25f, 0), 2.5f, 0);
        // On its side, its up toward +X: the offset turns with it.
        StoredJoints.Add(grid, StoredJoints.Kind.Piston, Vector3I.Zero, new Vector3I(2, 0, 0), new MyBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Right), new Vector3(0, -0.25f, 0), 0.5f, 2);
        Action<Vector3D, double, double, double> near = (v, x, y, z) => Equal(true, Vector3D.Distance(v, new Vector3D(x, y, z)) < 1e-5);
        near(grid.Joints[0].Position, 2.5, 5, 7.5); near(grid.Joints[0].Up, 0, 1, 0); near(grid.Joints[1].Position, 0.25, 0, 0); near(grid.Joints[1].Up, 1, 0, 0);
        Equal(5.0, grid.Joints[0].Reach); Equal(3.0, grid.Joints[1].Reach); Equal(0, grid.Heads.Count); Equal(true, grid.Joints[1].Piston && !grid.Joints[0].Piston);
    }
    public void Stored_suspensions_and_wheels_are_no_joint_parts()
    {
        Action<StoredJoints.Kind, Type[]> are = (kind, types) => { foreach (var type in types) Equal(kind, StoredJoints.KindOf(type)); };
        are(StoredJoints.Kind.Motor, new[] { typeof(MyObjectBuilder_MotorStator), typeof(MyObjectBuilder_MotorAdvancedStator) });
        are(StoredJoints.Kind.Piston, new[] { typeof(MyObjectBuilder_PistonBase), typeof(MyObjectBuilder_ExtendedPistonBase) });
        are(StoredJoints.Kind.MotorHead, new[] { typeof(MyObjectBuilder_MotorRotor), typeof(MyObjectBuilder_MotorAdvancedRotor), typeof(MyObjectBuilder_RealWheel) });
        are(StoredJoints.Kind.PistonHead, new[] { typeof(MyObjectBuilder_PistonTop) });
        are(StoredJoints.Kind.None, new[] { typeof(MyObjectBuilder_MotorSuspension), typeof(MyObjectBuilder_Wheel), typeof(MyObjectBuilder_CubeBlock) });
    }

    // ---- nothing here may ever hold up the game
    // Runs it on a thread of its own, so that a loop without an end fails the test and does not stop the others.
    static void Within(int seconds, Action run)
    {
        Exception error = null;
        var thread = new Thread(() => { try { run(); } catch (ThreadAbortException) { } catch (Exception e) { error = e; } }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(seconds * 1000)) { thread.Abort(); throw new Exception("still running after " + seconds + " s"); }
        if (error != null) throw new Exception(error.Message, error);
    }
    string ReadAll() // all seven, in the order a script read them in
    {
        int typed = PerType.Values.Sum();
        return WS<int>("TotalBlocks") + " " + WS<int>("RemainingBlocks") + " " + WS<int>("BuildableBlocksCount") + " " + WS<int>("RemainingArmorBlocks") + " " + typed + " " + WS<bool>("IsFinished") + " " + WS<string>("Hash");
    }
    public void A_script_reads_everything_on_every_tick_after_a_load()
    {
        foreach (int arrives in new[] { 0, 1, 7, 90 }) // the tick the holograms come in; 0: before the script's constructor
            foreach (bool late in new[] { false, true }) // background counts on a real thread of their own, handed over frames later
                Within(60, () =>
                {
                    SetUp(); slow = late;
                    var hull = Hull("Armor", "Rotor"); var arm = Arm(At(0, 1.2, 0), "RotorTop", "Armor", "Gyro");
                    Action come = () => Project(hull, arm);
                    projector.Hold(World.Store(hull), World.Store(arm)); // what a loaded world's projector holds before there are holograms
                    string hash = Hashed(5, "Gyro=1 Rotor=1 RotorTop=1"), none = "0 0 0 0 0 False " + hash;
                    if (arrives == 0) come();
                    Equal(arrives == 0 ? "5 5 1 2 3 False " + hash : none, ReadAll());
                    Action[] job = null; System.Threading.Tasks.Task work = null; int started = 0, due = 0;
                    for (int tick = 1; tick <= 600; tick++)
                    {
                        if (tick == arrives) come();
                        if (tick == 200) ship.Put("Armor", 0, 1, 0);
                        if (tick == 300) ship.Put("Rotor", 0, 2, 0);
                        if (tick == 400) Unproject();
                        if (tick == 401) Project(hull, arm); // switched off and on
                        if (tick < arrives) Equal(none, ReadAll());
                        else if (tick < 200) Equal("5 5 1 2 3 False " + hash, ReadAll());
                        else ReadAll();
                        if (late && job == null && jobs.Count > 0) { job = jobs.Dequeue(); work = System.Threading.Tasks.Task.Run(job[0]); started++; due = tick + 5; }
                        Frame();
                        if (job != null && tick >= due) { work.Wait(); job[1](); job = null; }
                    }
                    if (started > 600 / 60 + 5) throw new Exception(started + " background counts in 600 frames");
                    Equal("5 3 0 1 2 False " + hash, ReadAll());
                });
    }
    public void Hash_of_blocks_at_the_last_cell_there_is()
    {
        // The largest number a cell can have: counting up to it has no end.
        foreach (int end in new[] { int.MaxValue, int.MinValue })
            Within(10, () => Equal(Hashed(3, "Gyro=1"), HashOf(Stored(Block("Armor", end), Block("Gyro", 0, end), Block("Long", 0, 0, end), Block("Armor", end)))));
    }
    public void Chains_that_take_a_round_for_every_joint()
    {
        Within(20, () =>
        {
            const int n = 40;
            var chain = Enumerable.Range(0, n).Select(i => G()).ToArray(); // 0 leads to the last, and every other one to the one before it
            for (int i = 0; i < n; i++)
            {
                if (i != 1) Motor(chain[i], 100 * i);
                if (i > 0) Head(chain[i], i == n - 1 ? 0.5 : 100 * (i + 1) + 0.5);
            }
            Reached(string.Join(" ", Enumerable.Range(0, n)), chain);
            Project(new[] { Hull("Armor", "Rotor") }.Concat(Enumerable.Range(1, n - 1).Select(i => Arm(At(0, 1.2 * i, 0), "RotorTop", "Rotor"))).ToArray());
            Expect(2 * n, 2 * n, 1); ExpectHashOnly(2 * n, "Rotor=" + n + " RotorTop=" + (n - 1));
        });
    }
    public void Joints_in_impossible_places_come_to_an_end()
    {
        // Places, axes, lengths and cells with no number, without end, or equal. What is found does not matter.
        var random = new Random(11);
        var values = new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, double.MaxValue, 0, 0, 0, 0.1, 0.5, 1, -1, 2.5 };
        Func<double> some = () => values[random.Next(values.Length)];
        Func<Vector3D> axis = () => random.Next(3) > 0 ? Vector3D.Up : new Vector3D(some(), some(), some());
        Within(60, () =>
        {
            for (int run = 0; run < 3000; run++)
            {
                var grids = Enumerable.Range(0, random.Next(2, 7)).Select(i => G()).ToList();
                var bases = new List<JointEnd>(); var heads = new List<JointEnd>();
                foreach (var grid in grids)
                {
                    if (random.Next(8) == 0) grid.World = MatrixD.CreateTranslation(some(), some(), some());
                    var side = new Hologram();
                    for (int i = random.Next(5); i > 0; i--)
                    {
                        bool head = random.Next(2) == 0, piston = random.Next(3) == 0;
                        var at = new Vector3D(0, some(), 0); var up = axis(); double reach = some();
                        (head ? grid.Heads : grid.Joints).Add(new StoredJoints.End { Piston = piston, Position = at, Up = up, Reach = reach });
                        (head ? heads : bases).Add(new JointEnd { Side = side, Piston = piston, Position = at, Up = up, Reach = reach });
                    }
                }
                double cell = random.Next(4) == 0 ? some() : World.Cell;
                StoredJoints.FindReached(grids, cell);
                if (JointPairs.Find(bases, heads, cell).Count > bases.Count) throw new Exception("a base twice");
            }
        });
    }
}
