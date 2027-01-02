using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Entities.Blocks;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Gui;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Interfaces;
using Sandbox.ModAPI.Interfaces.Terminal;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;
using WSAPI;
using WSAPI.Companion;
using Ingame = Sandbox.ModAPI.Ingame;

class FakeBuild : IWholeBuild
{
    public BuildCount Now;
    public BuildCount Latest(IMyProjector projector) => Now;
}

partial class Tests
{
    const BindingFlags Any = World.Any;
    static readonly MyBlockOrientation Down = new MyBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Down);
    MyCubeGrid ship;            // the projector's grid
    MyProjectorBase projector;
    CompanionSession session;
    Action<IMyEntity> entityAdded;
    string shown = "";
    readonly Queue<Action[]> jobs = new Queue<Action[]>(); // background work not done yet
    bool slow;                                             // it takes longer than a frame
    int frame;
    Action place;                                          // the game's: new holograms are put in place at the end of their first frame
    readonly MyObjectBuilder_SessionSettings settings = new MyObjectBuilder_SessionSettings();

    public void SetUp()
    {
        if (VRage.MyVRage.Platform == null) typeof(VRage.MyVRage).GetProperty("Platform", Any).SetValue(null, Fake.Loose(typeof(VRage.IVRagePlatform)));
        typeof(VRageRender.MyRenderProxy).GetField("m_render", Any).SetValue(null, Fake.Loose(typeof(VRageRender.IMyRender)));
        if (VRage.Utils.MyLog.Default == null) VRage.Utils.MyLog.Default = World.New<VRage.Utils.MyLog>();
        World.LoadDefinitions();
        WSProperties.Unload();
        MyTerminalControlFactory.Unload();
        var controls = World.New<MyTerminalControls>();
        World.Set(controls, "m_interfaceCache", new Dictionary<Type, Type> { { typeof(IMyProjector), typeof(MySpaceProjector) }, { typeof(Ingame.IMyProjector), typeof(MySpaceProjector) } });
        MyAPIGateway.TerminalControls = controls;
        MyAPIGateway.Session = Fake.Of<IMySession>(f => f.On("IsServer", () => true).On("GameplayFrameCounter", () => frame).On("SessionSettings", () => settings));
        jobs.Clear(); slow = false; entityAdded = null;
        MyAPIGateway.Parallel = Fake.Of<IMyParallelTask>(f => f.On("Start", (m, a) => { jobs.Enqueue(new[] { (Action)a[0], (Action)a[1] }); return default(ParallelTasks.Task); }));
        MyAPIGateway.Entities = Fake.Of<IMyEntities>(f => f
            .On("add_OnEntityAdd", (m, a) => { entityAdded += (Action<IMyEntity>)a[0]; return null; })
            .On("remove_OnEntityAdd", (m, a) => { entityAdded -= (Action<IMyEntity>)a[0]; return null; }));
        ship = World.Grid(MatrixD.CreateTranslation(1000, 50, -300));
        projector = World.Projector(ship, 7);
        session = new CompanionSession();
        WSProperties.ProjectorMade();
        session.BeforeStart();
    }

    // ---- helpers
    static ITerminalProperty Find(string name) => MyTerminalControlFactoryHelper.Static.GetProperty(name, typeof(MySpaceProjector));
    T WS<T>(string name) => Find("WS." + name).As<T>().GetValue(projector);
    Dictionary<MyDefinitionBase, int> PerType => WS<Dictionary<MyDefinitionBase, int>>("RemainingBlocksPerType");
    static void Equal<T>(T expected, T actual) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception("expected " + expected + ", was " + actual); }
    void Expect(int total, int remaining, int buildable)
    {
        Equal(total + " total, " + remaining + " left, " + buildable + " buildable", WS<int>("TotalBlocks") + " total, " + WS<int>("RemainingBlocks") + " left, " + WS<int>("BuildableBlocksCount") + " buildable");
        Equal(total > 0 && remaining == 0, WS<bool>("IsFinished"));
        Equal(remaining, WS<int>("RemainingArmorBlocks") + PerType.Values.Sum());
        Equal(false, PerType.ContainsValue(0));
    }
    static string Text(Dictionary<MyDefinitionBase, int> types) => string.Join(" ", types.OrderBy(t => t.Key.Id.SubtypeName).Select(t => t.Key.Id.SubtypeName + "=" + t.Value));

    // As the game does it: the projector holds the blueprint; every hologram is added, then named, in one call, and stands in the
    // blueprint's layout until the projector puts it in place. "offset": where the first one goes, seen from the projector's grid.
    void Project(params MyCubeGrid[] holograms)
    {
        Project(MatrixD.CreateTranslation(0, World.Cell, 0), holograms);
    }
    void Project(MatrixD offset, params MyCubeGrid[] holograms)
    {
        Unproject();
        projector.Hold(holograms.Select(World.Store).ToArray());
        var anchor = Vector3D.TransformNormal((Vector3D)holograms[0].CubeBlocks.First().Position, offset);
        World.Set(projector, "m_projectionOffset", -Vector3I.Round(offset.Translation / World.Cell + anchor));
        place = () =>
        {
            var step = MatrixD.Invert(holograms[0].WorldMatrix) * offset * ship.WorldMatrix;
            foreach (var hologram in holograms) hologram.Move(hologram.WorldMatrix * step);
        };
        foreach (var hologram in holograms)
        {
            World.Set(hologram, "m_isPreview", true);
            projector.Previews().Add(hologram);
            entityAdded?.Invoke(hologram);
        }
        foreach (var hologram in holograms) hologram.Projector = projector;
    }
    void Unproject() { place = null; foreach (var old in projector.Previews()) World.Close(old); projector.Previews().Clear(); }

    // One frame. The other mod's part: it takes the projector's name off the children and moves them wherever it likes.
    void Frame(int frames = 1)
    {
        for (int i = 0; i < frames; i++)
        {
            session.UpdateBeforeSimulation();
            place?.Invoke(); place = null;
            foreach (var hologram in projector.Previews().Skip(1)) { hologram.Projector = null; hologram.Move(MatrixD.CreateTranslation(i, 9999, 7)); }
            session.UpdateAfterSimulation();
            if (!slow) RunJobs();
            frame++;
        }
    }
    void RunJobs() { while (jobs.Count > 0) { var job = jobs.Dequeue(); job[0](); job[1](); } } // the game runs the second one before the next frame
    // The game's own counting of the first grid against ours of the whole build.
    void SameAsTheGame()
    {
        projector.GameCounts();
        var game = (Ingame.IMyProjector)projector;
        Expect(game.TotalBlocks, game.RemainingBlocks, game.BuildableBlocksCount);
        Equal(game.RemainingArmorBlocks, WS<int>("RemainingArmorBlocks"));
        Equal(Text(game.RemainingBlocksPerType), Text(PerType));
    }

    // ---- blueprints. In the blueprint's layout, all with the first grid at 0.
    static MyCubeGrid Hull(params string[] blocks) // a column, one cell above the projector once projected
    {
        var grid = World.Grid();
        for (int i = 0; i < blocks.Length; i++) grid.Put(blocks[i], 0, i, 0);
        return grid;
    }
    static MatrixD At(double x, double y, double z) => MatrixD.CreateTranslation(x * World.Cell, y * World.Cell, z * World.Cell);
    static MyCubeGrid Arm(MatrixD at, string head = "RotorTop", params string[] more)
    {
        var grid = World.Grid(at);
        grid.Put(head, 0, 0, 0);
        for (int i = 0; i < more.Length; i++) grid.Put(more[i], 0, i + 1, 0);
        return grid;
    }

    // ---- one grid: the game's numbers, from the game's own code on the same objects
    public void One_grid_is_the_game_s_number_at_every_step()
    {
        var hologram = Hull("Armor", "Armor", "Gyro", "Lamp", "Gyro");
        hologram.Put("Armor", 1, 1, 0); hologram.Put("Long", 3, 0, 0);
        Project(hologram); Frame(); SameAsTheGame(); Expect(7, 7, 1);
        ship.Put("Armor", 0, 1, 0); Frame(60); SameAsTheGame(); Expect(7, 6, 1);
        ship.Put("Armor", 0, 2, 0); Frame(60); SameAsTheGame(); Expect(7, 5, 2);
        ship.Put("Lamp", 0, 3, 0); Frame(60); SameAsTheGame(); Expect(7, 5, 2); // another type where a gyro belongs
        ship.Remove(0, 3, 0); ship.Put("Gyro", 0, 3, 0); Frame(60); SameAsTheGame(); Expect(7, 4, 2);
        ship.Put("Lamp", 0, 4, 0); ship.Put("Gyro", 0, 5, 0); ship.Put("Armor", 1, 2, 0); ship.Put("Long", 3, 1, 0); Frame(60); SameAsTheGame(); Expect(7, 0, 0);
        ship.Remove(0, 5, 0); Frame(60); SameAsTheGame(); Expect(7, 1, 1);
    }
    public void One_grid_projected_with_an_offset_and_turned()
    {
        World.Set(projector, "m_projectionRotation", new Vector3I(1, 0, 0));
        var turn = MatrixD.CreateFromQuaternion(projector.ProjectionRotationQuaternion); turn.Translation = new Vector3D(0, World.Cell, 0);
        var hologram = Hull("Armor", "Gyro"); hologram.Put("Lamp", 1, 0, 0); hologram.Put("Long", 0, 0, 1);
        Project(turn, hologram); Frame(); SameAsTheGame(); Expect(4, 4, 1);
        ship.Put("Armor", 0, 1, 0); Frame(60); SameAsTheGame(); Expect(4, 3, 3);
    }
    public void Many_random_one_grid_builds_are_the_game_s_number()
    {
        var random = new Random(5); string[] names = { "Armor", "Gyro", "Lamp", "Long" };
        for (int run = 0; run < 40; run++)
        {
            var hologram = World.Grid();
            foreach (var cell in Enumerable.Range(0, 64)) { var name = names[random.Next(3)]; if (random.Next(3) > 0) hologram.Put(name, cell % 4, cell / 4 % 4, cell / 16); }
            if (hologram.CubeBlocks.Count == 0) continue;
            Project(hologram);
            foreach (var cell in Enumerable.Range(0, 64)) if (random.Next(3) == 0 && ship.GetCubeBlock(new Vector3I(cell % 4, cell / 4 % 4 + 1, cell / 16)) == null) ship.Put(names[random.Next(3)], cell % 4, cell / 4 % 4 + 1, cell / 16);
            Frame(); SameAsTheGame();
        }
    }
    public void A_projector_that_does_not_weld_counts_the_first_grid_as_the_game_does()
    {
        var definition = (MyProjectorDefinition)World.Definition("Projector");
        definition.AllowWelding = false;
        try { Project(Hull("Armor", "Rotor"), Arm(At(0, 1, 0))); Frame(); SameAsTheGame(); Expect(2, 2, 0); } finally { definition.AllowWelding = true; }
    }

    // ---- several grids
    public void A_rotor_arm_from_nothing_to_done()
    {
        Project(Hull("Armor", "Rotor"), Arm(At(0, 1.2, 0), "RotorTop", "Armor", "Gyro"));
        Frame(); Expect(5, 5, 1); Equal("Gyro=1 Rotor=1 RotorTop=1", Text(PerType));
        ship.Put("Armor", 0, 1, 0); Frame(60); Expect(5, 4, 1);
        var rotor = ship.Put("Rotor", 0, 2, 0); Frame(60); Expect(5, 3, 0); // no head yet
        var arm = World.Grid(At(3, 3, 3)); World.Attach(rotor, arm.Put("RotorTop", 0, 0, 0)); // hanging somewhere, unlike the blueprint
        Frame(); Expect(5, 2, 1);                              // the joint is enough to know the grid, in the same frame
        arm.Put("Armor", 0, 1, 0); Frame(60); Expect(5, 1, 1);
        arm.Put("Gyro", 0, 2, 0); Frame(60); Expect(5, 0, 0);
        arm.Remove(0, 2, 0); Frame(60); Expect(5, 1, 1);
    }
    public void The_default_head_in_another_cell_is_not_the_blueprint_s()
    {
        var blueprint = World.Grid(At(0, 0, 0)); blueprint.Put("RotorTop", 0, 1, 0); blueprint.Put("Armor", 0, 2, 0);
        Project(Hull("Rotor"), blueprint);
        var rotor = ship.Put("Rotor", 0, 1, 0);
        var wrong = World.Grid(); World.Attach(rotor, wrong.Put("RotorTop", 0, 0, 0));
        Frame(); Expect(3, 2, 0);
        var right = World.Grid(); World.Attach(rotor, right.Put("RotorTop", 0, 1, 0));
        Frame(); Expect(3, 1, 1);
    }
    public void A_head_on_an_unfinished_rotor_waits_until_it_is_turned()
    {
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0), "RotorTop", "Armor"));
        var rotor = ship.Put("Rotor", 0, 1, 0, built: 0.1f);
        var pose = At(0, 1.2, 0) * ship.WorldMatrix;
        var arm = World.Grid(MatrixD.CreateRotationY(1) * pose); World.Attach(rotor, arm.Put("RotorTop", 0, 0, 0));
        Frame(); Expect(3, 1, 0);
        arm.Move(pose); Frame(60); Expect(3, 1, 1);
        arm.Move(MatrixD.CreateRotationY(1) * pose); Frame(60); Expect(3, 1, 0);
        rotor.Weld(1); Frame(60); Expect(3, 1, 1); // the player's from now on
    }
    public void A_docked_ship_is_not_built()
    {
        var docked = World.Grid(At(1, 0, 0)); docked.Put("Connector", 0, 0, 0); docked.Put("Rotor", 0, 1, 0); docked.Put("Gyro", 0, 2, 0);
        var turret = Arm(At(1, 1, 0), "RotorTop", "Armor"); // on the docked ship: not built either
        Project(Hull("Connector", "Armor"), docked, turret);
        Frame(); Expect(2, 2, 1);
        ship.Put("Connector", 0, 1, 0); ship.Put("Armor", 0, 2, 0); Frame(60); Expect(2, 0, 0);
    }
    public void A_wheel_comes_with_its_suspension()
    {
        var wheel = World.Grid(At(0, 1, 0)); wheel.Put("Wheel", 0, 0, 0);
        Project(Hull("Armor", "Suspension"), wheel);
        Frame(); Expect(2, 2, 1);
        ship.Put("Armor", 0, 1, 0); ship.Put("Suspension", 0, 2, 0); Frame(60); Expect(2, 0, 0);
    }
    public void A_chain_of_two_joints()
    {
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0), "RotorTop", "Hinge"), Arm(At(0, 1.2, 0), "HingeTop", "Gyro"));
        Frame(); Expect(5, 5, 1);
        var rotor = ship.Put("Rotor", 0, 1, 0);
        var first = World.Grid(At(9, 0, 0)); World.Attach(rotor, first.Put("RotorTop", 0, 0, 0)); Frame(60); Expect(5, 3, 1);
        var hinge = first.Put("Hinge", 0, 1, 0); Frame(60); Expect(5, 2, 0);
        var second = World.Grid(At(0, 9, 0)); World.Attach(hinge, second.Put("HingeTop", 0, 0, 0)); Frame(); Expect(5, 1, 1);
        second.Put("Gyro", 0, 1, 0); Frame(60); Expect(5, 0, 0);
        World.Set(rotor.FatBlock, "m_topBlock", null); Frame(); Expect(5, 4, 0); // the arm is gone, with all on it
    }
    public void A_hinge_whose_head_is_built_first()
    {
        // The projector's grid has the head; the hinge itself is on the other grid.
        var other = World.Grid(At(0, 1, 0)); other.Put("Hinge", 0, 0, 0); other.Put("Armor", 1, 0, 0); other.Put("Gyro", 2, 0, 0);
        Project(Hull("Armor", "HingeTop"), other);
        Frame(); Expect(5, 5, 1);
        ship.Put("Armor", 0, 1, 0); Frame(60); Expect(5, 4, 1);
        var head = ship.Put("HingeTop", 0, 2, 0); Frame(60); Expect(5, 3, 1); // the hinge can be placed on the free head, nothing else
        var real = World.Grid(At(4, 4, 4)); World.Attach(real.Put("Hinge", 0, 0, 0), head); Frame(); Expect(5, 2, 1);
        real.Put("Armor", 1, 0, 0); Frame(60); Expect(5, 1, 1);
        real.Put("Gyro", 2, 0, 0); Frame(60); Expect(5, 0, 0);
    }
    public void Upside_down_heads_and_the_wrong_side_up()
    {
        var arm = World.Grid(At(0, 0.2, 0)); arm.Put("RotorTop", 0, 0, 0, Down); arm.Put("Armor", 1, 0, 0);
        Project(Hull("Rotor"), arm);
        var rotor = ship.Put("Rotor", 0, 1, 0);
        var real = World.Grid(); World.Attach(rotor, real.Put("RotorTop", 0, 0, 0, Down)); Frame(); Expect(3, 1, 1);
        real.Move(MatrixD.CreateRotationZ(Math.PI)); ship.Put("Armor", 5, 5, 5); Frame(60); Expect(3, 2, 0);
    }
    public void Two_equal_arms_side_by_side_keep_apart()
    {
        var hull = Hull("Rotor"); hull.Put("Rotor", 2, 0, 0); hull.Put("Armor", 1, 0, 0);
        Project(hull, Arm(At(2, 0.2, 0), "RotorTop", "Gyro"), Arm(At(0, 0.2, 0), "RotorTop", "Gyro", "Lamp"));
        ship.Put("Rotor", 0, 1, 0); ship.Put("Armor", 1, 1, 0); var right = ship.Put("Rotor", 2, 1, 0);
        var arm = World.Grid(); World.Attach(right, arm.Put("RotorTop", 0, 0, 0)); arm.Put("Gyro", 0, 1, 0);
        Frame(); Expect(8, 3, 0); Equal("Gyro=1 Lamp=1 RotorTop=1", Text(PerType));
    }
    public void A_loop_closes_only_where_the_second_joint_can_take_the_head()
    {
        var hull = Hull("Piston"); hull.Put("Armor", 1, 0, 0); hull.Put("Piston", 2, 0, 0);
        var bridge = Arm(At(0, 1, 0), "PistonTop"); bridge.Put("Armor", 1, 0, 0); bridge.Put("PistonTop", 2, 0, 0);
        Project(hull, bridge);
        Frame(); Expect(6, 6, 1);
        var left = ship.Put("Piston", 0, 1, 0); ship.Put("Armor", 1, 1, 0);
        var pose = At(0, 2, 0) * ship.WorldMatrix;
        var real = World.Grid(pose); World.Attach(left, real.Put("PistonTop", 0, 0, 0)); real.Put("Armor", 1, 0, 0);
        Frame(60); Expect(6, 2, 1);                               // the right piston; not the head, its piston is missing
        var right = ship.Put("Piston", 2, 1, 0); Frame(60); Expect(6, 1, 1);
        World.Set(right.FatBlock, "m_currentPos", 2f); Frame(60); Expect(6, 1, 0);
        World.Set(right.FatBlock, "m_currentPos", 0f); Frame(60); Expect(6, 1, 1);
        World.Attach(right, real.Put("PistonTop", 2, 0, 0)); Frame(60); Expect(6, 0, 0);
    }
    public void Stacked_joints_take_the_nearer_head()
    {
        // Two rotors on one axis, two cells apart: each head is the nearer one's.
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0), "RotorTop", "Rotor"), Arm(At(0, 1.4, 0), "RotorTop", "Gyro"));
        Frame(); Expect(5, 5, 1);
    }
    public void Two_heads_that_fit_equally_well_are_not_built()
    {
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0)), Arm(At(0, 0.2, 0))); Frame(); Expect(1, 1, 1);
    }

    // ---- which holograms, and when
    public void Holograms_of_two_projectors_and_a_paste_preview_do_not_mix()
    {
        var other = World.Projector(World.Grid(At(50, 0, 0)), 8);
        var paste = Hull("Gyro"); World.Set(paste, "m_isPreview", true);
        var foreign = Hull("Gyro", "Gyro"); World.Set(foreign, "m_isPreview", true); other.Previews().Add(foreign);
        entityAdded(paste); entityAdded(foreign); foreign.Projector = other;
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0)));
        Frame(); Expect(2, 2, 1);
        Equal(2, Find("WS.TotalBlocks").As<int>().GetValue(other));
    }
    public void Holograms_that_leave_and_come_back_stay_counted()
    {
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0))); Frame(); Expect(2, 2, 1);
        foreach (var hologram in projector.Previews()) entityAdded(hologram); // out of view and back; the child has no name now
        Frame(60); Expect(2, 2, 1); ship.Put("Rotor", 0, 1, 0); Frame(); Frame(60); Expect(2, 1, 0);
    }
    public void The_projector_s_grid_moves()
    {
        var hologram = Hull("Armor", "Gyro"); Project(hologram); Frame(); ship.Put("Armor", 0, 1, 0); Frame(60); Expect(2, 1, 1);
        var step = MatrixD.CreateRotationX(0.7) * MatrixD.CreateTranslation(-400, 3, 8);
        ship.Move(ship.WorldMatrix * step); hologram.Move(hologram.WorldMatrix * step); Frame(60); SameAsTheGame(); Expect(2, 1, 1);
    }

    // ---- each phase
    public void Nothing_ever_projected() { Frame(5); SameAsTheGameUnprojected(); Expect(0, 0, 0); Equal(0, PerType.Count); }
    void SameAsTheGameUnprojected() { var game = (Ingame.IMyProjector)projector; Equal(game.TotalBlocks, WS<int>("TotalBlocks")); Equal(game.RemainingBlocksPerType.Count, PerType.Count); }
    public void Just_loaded_reads_zero_until_there_are_holograms() { Expect(0, 0, 0); Equal(0, PerType.Count); Project(Hull("Armor", "Gyro")); Expect(2, 2, 1); Equal("Gyro=1", Text(PerType)); }
    public void Removed_in_the_middle_keeps_the_last_counts_as_the_game_does()
    {
        Project(Hull("Armor", "Gyro")); Frame(); SameAsTheGame();
        Unproject(); Frame(200);
        ship.Put("Armor", 0, 1, 0); Frame(200);
        var game = (Ingame.IMyProjector)projector;
        Expect(game.TotalBlocks, game.RemainingBlocks, game.BuildableBlocksCount); Expect(2, 2, 1); Equal("Gyro=1", Text(PerType)); Equal("Gyro=1", Text(game.RemainingBlocksPerType));
    }
    public void Removed_when_done_stays_finished()
    {
        Project(Hull("Armor", "Gyro")); Frame(); ship.Put("Armor", 0, 1, 0); Frame(60);
        ship.Put("Gyro", 0, 2, 0); Frame(); Unproject(); Frame(); // taken down by the game before our second was over
        Expect(2, 0, 0); Equal(0, PerType.Count); ship.Remove(0, 2, 0); Frame(200); Expect(2, 0, 0);
    }
    public void Removed_when_done_while_an_older_count_still_runs()
    {
        slow = true; Project(Hull("Armor", "Gyro")); Frame(); ship.Put("Armor", 0, 1, 0); ship.Put("Gyro", 0, 2, 0); Unproject(); Frame(); Equal(2, jobs.Count);
        ship = World.Grid(); RunJobs(); Expect(2, 0, 0);
    }
    public void Removed_with_nothing_new_while_a_count_runs() { slow = true; Project(Hull("Armor")); Frame(); Unproject(); Frame(); Equal(1, jobs.Count); RunJobs(); Expect(1, 1, 1); }
    public void The_last_joint_and_its_head_finish_the_build()
    {
        Project(Hull("Armor", "Rotor"), Arm(At(0, 1.2, 0))); Frame(); ship.Put("Armor", 0, 1, 0); Frame(60); Expect(3, 2, 1);
        World.Attach(ship.Put("Rotor", 0, 2, 0), World.Grid(At(1, 1, 1)).Put("RotorTop", 0, 0, 0)); Unproject(); Frame(); Expect(3, 0, 0);
    }
    public void One_count_at_a_time()
    {
        slow = true; var hologram = Hull("Armor", "Gyro"); Project(hologram);
        Frame(3); hologram.Move(MatrixD.CreateTranslation(0, 2 * World.Cell, 0) * ship.WorldMatrix); Frame(100); Equal(1, jobs.Count);
        RunJobs(); Expect(2, 2, 1); Frame(); Equal(1, jobs.Count); RunJobs(); Expect(2, 2, 0);
    }
    public void The_next_blueprint_starts_over()
    {
        Project(Hull("Armor")); ship.Put("Armor", 0, 1, 0); Frame(60); Expect(1, 0, 0);
        Project(MatrixD.CreateTranslation(0, 0, World.Cell), Hull("Gyro", "Gyro")); Frame(); Expect(2, 2, 2);
    }
    public void A_moved_projection_is_counted_in_the_same_frame()
    {
        var hologram = Hull("Armor"); Project(hologram); Frame(); Expect(1, 1, 1);
        hologram.Move(MatrixD.CreateTranslation(0, 2 * World.Cell, 0) * ship.WorldMatrix); Frame(); SameAsTheGame(); Expect(1, 1, 0);
    }
    public void The_projector_is_gone() { Project(Hull("Armor")); Frame(); World.Close(projector); Frame(60); Expect(0, 0, 0); ship.Put("Armor", 0, 1, 0); Frame(); }

    // ---- one count for everything, never older than a second
    public void Values_change_together_and_within_a_second()
    {
        Project(Hull("Armor", "Gyro", "Lamp", "Lamp")); Frame();
        ship.Put("Armor", 0, 1, 0); Frame(); Expect(4, 4, 1); // not yet, and none of them
        Frame(58); Expect(4, 4, 1); Frame(); Expect(4, 3, 1); Equal(1, WS<int>("BuildableBlocksCount"));
    }
    public void No_change_no_count()
    {
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0))); Frame(); var first = ((IWholeBuild)session).Latest(projector as IMyProjector);
        Frame(500); Equal(true, ReferenceEquals(first, ((IWholeBuild)session).Latest(projector as IMyProjector)));
    }
    public void A_failed_count_reads_as_never_counted()
    {
        Project(Hull("Armor")); Frame(); ship.Put("Armor", 0, 1, 0); Frame(60); Expect(1, 0, 0);
        ship.Remove(0, 1, 0); World.Set(ship, "m_cubes", null); Frame(60);
        Equal(false, WS<bool>("IsFinished")); Equal(0, WS<int>("TotalBlocks"));
    }

    // ---- the per-type list against the game's
    public void Per_type_is_the_game_s_type_and_a_new_copy_every_time()
    {
        Project(Hull("Armor", "Gyro", "Gyro")); Frame(); projector.GameCounts();
        var game = ((Ingame.IMyProjector)projector).RemainingBlocksPerType; var ours = PerType;
        Equal(game.GetType(), ours.GetType()); Equal(true, game.Keys.SequenceEqual(ours.Keys)); // the same definition objects
        ours.Clear(); Equal("Gyro=2", Text(PerType));
    }
    public void Per_type_leaves_out_armor_and_finished_types()
    {
        Project(Hull("Armor", "Gyro", "Lamp")); Frame(); Equal("Gyro=1 Lamp=1", Text(PerType)); Equal(1, WS<int>("RemainingArmorBlocks"));
        ship.Put("Gyro", 0, 2, 0); Frame(60); Equal("Lamp=1", Text(PerType)); SameAsTheGame();
    }
    public void Per_type_adds_up_over_the_grids()
    {
        Project(Hull("Rotor", "Gyro"), Arm(At(0, 0.2, 0), "RotorTop", "Armor", "Gyro")); Frame();
        Equal("Gyro=2 Rotor=1 RotorTop=1", Text(PerType)); Equal(1, WS<int>("RemainingArmorBlocks"));
    }

    // ---- the hash. The expected value is the reference's, over counts written down by hand.
    static Dictionary<MyDefinitionBase, int> Types(string types) => types.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Split('=')).ToDictionary(t => (MyDefinitionBase)World.Definition(t[0]), t => int.Parse(t[1]));
    void ExpectHash(int total, string types)
    {
        Equal(total, WS<int>("TotalBlocks"));
        ExpectHashOnly(total, types);
    }
    // And the same from the stored blueprint by itself, whatever was counted.
    void ExpectHashOnly(int total, string types)
    {
        string expected = total == 0 ? "" : Reference.Format("Large", total, Types(types));
        Equal(expected, WS<string>("Hash")); Equal(expected, StoredHash());
    }
    public void Hash_formula_against_fixed_values()
    {
        // From a run of the reference file itself; the last one has names that a sort by language would order differently.
        Func<string, Dictionary<MyDefinitionBase, int>> plain = types => Types(types).ToDictionary(t => (MyDefinitionBase)new MyCubeBlockDefinition { Id = new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), t.Key.Id.SubtypeName) }, t => t.Value);
        Action<string, string, int, string> check = (hash, size, total, types) => { Equal(hash, WSHash.Format(size, total, plain(types))); Equal(hash, Reference.Format(size, total, plain(types))); };
        check("6b0bccd3", "Small", 1, "");
        check("786f8971", "Large", 5, "RotorTop=1 Gyro=1 Rotor=1");
        check("fa87b870", "Large", 1234, "b=7 a_=12 aB=3 \u00c4\u4e2d=2 B=40");
    }
    public void Hash_of_one_grid_does_not_change_as_it_is_built()
    {
        Project(Hull("Armor", "Gyro", "Lamp", "Gyro")); Frame(); ExpectHash(4, "Gyro=2 Lamp=1");
        projector.GameCounts(); var game = (Ingame.IMyProjector)projector; // nothing is placed: the game's own numbers give the same
        Equal(Reference.Format("Large", game.TotalBlocks, game.RemainingBlocksPerType), WS<string>("Hash"));
        ship.Put("Armor", 0, 1, 0); Frame(60); Expect(4, 3, 1); ExpectHash(4, "Gyro=2 Lamp=1");
        ship.Put("Gyro", 0, 2, 0); Frame(60); Expect(4, 2, 1); ExpectHash(4, "Gyro=2 Lamp=1");
        ship.Put("Lamp", 0, 3, 0); ship.Put("Gyro", 0, 4, 0); Frame(60); Expect(4, 0, 0); ExpectHash(4, "Gyro=2 Lamp=1");
    }
    public void Hash_has_the_projector_s_grid_size()
    {
        World.Set(ship, "m_gridSizeEnum", MyCubeSize.Small); Project(Hull("Armor", "Gyro")); Frame();
        Equal(Reference.Format("Small", 2, Types("Gyro=1")), WS<string>("Hash")); Equal(2, WS<int>("TotalBlocks"));
    }
    public void Hash_has_the_arm_at_every_step()
    {
        const string all = "Rotor=1 RotorTop=1 Gyro=1";
        Project(Hull("Armor", "Rotor"), Arm(At(0, 1.2, 0), "RotorTop", "Armor", "Gyro")); Frame(); ExpectHash(5, all);
        ship.Put("Armor", 0, 1, 0); var rotor = ship.Put("Rotor", 0, 2, 0); Frame(60); ExpectHash(5, all);
        var arm = World.Grid(At(3, 3, 3)); World.Attach(rotor, arm.Put("RotorTop", 0, 0, 0)); Frame(); ExpectHash(5, all);
        arm.Put("Armor", 0, 1, 0); arm.Put("Gyro", 0, 2, 0); Frame(60); Expect(5, 0, 0); ExpectHash(5, all);
        World.Set(rotor.FatBlock, "m_topBlock", null); Frame(); Expect(5, 3, 0); ExpectHash(5, all); // lost again
    }
    public void Hash_leaves_out_wheels()
    {
        var wheel = World.Grid(At(0, 1, 0)); wheel.Put("Wheel", 0, 0, 0);
        Project(Hull("Armor", "Suspension"), wheel); Frame(); ExpectHash(2, "Suspension=1");
    }
    public void Hash_leaves_out_a_docked_ship()
    {
        var docked = World.Grid(At(1, 0, 0)); docked.Put("Connector", 0, 0, 0); docked.Put("Rotor", 0, 1, 0); docked.Put("Gyro", 0, 2, 0);
        Project(Hull("Connector", "Armor"), docked, Arm(At(1, 1, 0), "RotorTop", "Armor")); Frame(); ExpectHash(2, "Connector=1");
    }
    public void Hash_of_a_projector_that_does_not_weld_is_the_first_grid_s()
    {
        var definition = (MyProjectorDefinition)World.Definition("Projector");
        definition.AllowWelding = false;
        try { Project(Hull("Armor", "Rotor"), Arm(At(0, 1.2, 0))); Frame(); ExpectHash(2, "Rotor=1"); } finally { definition.AllowWelding = true; }
    }
    public void Hash_before_during_and_after_a_projection()
    {
        Frame(5); ExpectHash(0, ""); Equal("", WS<string>("Hash"));
        Project(Hull("Armor", "Gyro")); ExpectHash(2, "Gyro=1"); Frame(); ExpectHash(2, "Gyro=1"); // at once
        Unproject(); Frame(200); ExpectHash(2, "Gyro=1");
        slow = true; Project(Hull("Lamp")); Frame(); ExpectHash(1, "Lamp=1"); RunJobs(); ExpectHash(1, "Lamp=1");
    }
    public void Hash_outlives_a_failed_count()
    {
        Project(Hull("Armor", "Gyro")); Frame(); ExpectHash(2, "Gyro=1"); ship.Put("Armor", 0, 1, 0); Frame(60);
        ship.Remove(0, 1, 0); World.Set(ship, "m_cubes", null); Frame(60); Equal(0, WS<int>("TotalBlocks")); ExpectHashOnly(2, "Gyro=1");
    }
    public void Hash_cannot_be_set() { Project(Hull("Gyro")); Frame(); Find("WS.Hash").As<string>().SetValue(projector, "x"); ExpectHash(1, "Gyro=1"); }
    public void Hash_is_registered_only_when_asked_for_and_never_too_early()
    {
        Fresh(); WSProperties.Load(new FakeBuild()); WSProperties.ProjectorMade(); WSProperties.Register(); Expect(0, 0, 0); Equal(true, Find("WS.Hash") == null);
        Fresh(); WSProperties.Load(new FakeBuild(), WSHash.Register); Equal(false, ListExists);
        WSProperties.ProjectorMade(); WSProperties.Register(); ExpectHash(0, "");
    }

    // ---- registration, on the game's own factory
    void Fresh() { WSProperties.Unload(); MyTerminalControlFactory.Unload(); }
    static bool ListExists => MyTerminalControlFactory.AreControlsCreated<MySpaceProjector>();
    public void Nothing_is_touched_before_the_first_projector()
    {
        Fresh(); WSProperties.Load(new FakeBuild()); Equal(false, ListExists);
        WSProperties.ProjectorMade(); Equal(false, ListExists); // that call can be on another thread
        WSProperties.Register(); Expect(0, 0, 0);
    }
    public void The_hazard_is_real_adding_too_early_creates_the_list()
    {
        Fresh(); MyAPIGateway.TerminalControls.AddControl<IMyProjector>(MyAPIGateway.TerminalControls.CreateProperty<int, IMyProjector>("x")); Equal(true, ListExists);
    }
    public void The_projector_component_registers()
    {
        Fresh(); WSProperties.Load(new FakeBuild()); var watch = new ProjectorWatch();
        watch.Init(null); Equal(false, ListExists); watch.UpdateOnceBeforeFrame(); Expect(0, 0, 0);
    }
    public void Registered_once() { WSProperties.Register(); WSProperties.Load(session, WSHash.Register); WSProperties.Register(); Equal(7, MyTerminalControlFactory.GetControls(typeof(MySpaceProjector)).Count(c => c.Id.StartsWith("WS."))); }
    public void A_second_world_waits_for_its_own_projector() { Fresh(); WSProperties.Load(new FakeBuild()); Equal(false, ListExists); }
    public void The_client_registers_and_counts_nothing()
    {
        Fresh(); entityAdded = null; MyAPIGateway.Session = Fake.Of<IMySession>(f => f.On("IsServer", () => false));
        WSProperties.ProjectorMade(); session = new CompanionSession(); session.BeforeStart(); WSProperties.Register(); Frame();
        Equal(false, ListExists); Equal(true, entityAdded == null);
    }
    public void Setting_a_value_does_nothing() { Find("WS.TotalBlocks").As<int>().SetValue(projector, 3); Expect(0, 0, 0); }
    public void The_api_layer_alone_answers_from_any_source()
    {
        Fresh(); var build = new FakeBuild { Now = new BuildCount { Total = 50, Remaining = 3, Buildable = 2, RemainingArmor = 1 } };
        build.Now.RemainingPerType.Add(World.Definition("Gyro"), 2);
        WSProperties.ProjectorMade(); WSProperties.Load(build); Expect(50, 3, 2); build.Now = new BuildCount { Total = 50 }; Expect(50, 0, 0); build.Now = null; Expect(0, 0, 0);
    }

    // ---- scripts
    T Script<T>(Func<string, object> find) where T : Ingame.MyGridProgram
    {
        var script = World.New<T>();
        void Give(string name, object value) => typeof(Ingame.MyGridProgram).GetProperty(name, Any).SetValue(script, value);
        Give("GridTerminalSystem", Fake.Of<Ingame.IMyGridTerminalSystem>(f => f.On("GetBlockWithName", (m, a) => find((string)a[0]))));
        Give("Runtime", Fake.Of<Ingame.IMyGridProgramRuntimeInfo>(f => f.On("set_UpdateFrequency", () => null)));
        Give("Storage", ""); Give("Echo", (Action<string>)(s => shown += s + "\n"));
        typeof(T).GetConstructor(Type.EmptyTypes).Invoke(script, null);
        return script;
    }
    public void The_sample_script_runs_on_it()
    {
        int triggers = 0;
        var timer = Fake.Of<SpaceEngineers.Game.ModAPI.Ingame.IMyTimerBlock>(f => f.On("Trigger", () => { triggers++; return null; }));
        var script = Script<Consumer>(name => name == "Projector" ? (object)projector : timer);
        Action<string> run = text => { shown = ""; script.Main(); Equal(text + "\n", shown); };
        run("0 of 0 left, 0 can be placed");
        Project(Hull("Rotor"), Arm(At(0, 0.2, 0), "RotorTop", "Armor")); Frame(); run("3 of 3 left, 1 can be placed");
        var rotor = ship.Put("Rotor", 0, 1, 0); Frame(60); projector.GameCounts(); Equal(0, ((Ingame.IMyProjector)projector).RemainingBlocks); // the game: done
        run("2 of 3 left, 0 can be placed"); Equal(0, triggers);
        var arm = World.Grid(); World.Attach(rotor, arm.Put("RotorTop", 0, 0, 0)); arm.Put("Armor", 0, 1, 0); Frame(60);
        script.Main(); Equal(1, triggers); script.Main(); Equal(1, triggers);
    }
    public void A_script_reads_the_per_type_list_as_the_game_s()
    {
        Project(Hull("Rotor", "Gyro", "Armor"), Arm(At(0, 0.2, 0), "RotorTop", "Gyro")); Frame();
        Script<PerType>(name => projector).Main();
        const string t = "MyObjectBuilder_";
        Equal(t + "MotorStator/Rotor=1\n" + t + "CubeBlock/Gyro=2\n" + t + "MotorRotor/RotorTop=1\nsum 0, types 3, left 5, armor 1\n", shown);
    }

    // ---- cost
    public void Cost_of_one_full_count()
    {
        foreach (int size in new[] { 1000, 5000, 20000 })
            foreach (double done in new[] { 0, 0.5, 1 })
            {
                SetUp();
                var hull = World.Grid(); var arm = World.Grid(At(0, 0.2, 0)); var realArm = World.Grid();
                hull.Put("Rotor", 0, 0, 0); arm.Put("RotorTop", 0, 0, 0);
                var rotor = ship.Put("Rotor", 0, 1, 0); World.Attach(rotor, realArm.Put("RotorTop", 0, 0, 0));
                string[] names = { "Armor", "Armor", "Gyro", "Lamp" };
                for (int i = 0; i < size / 2; i++)
                {
                    int x = i % 20 + 1, y = i / 20 % 20, z = i / 400;
                    hull.Put(names[i % 4], x, y, z); arm.Put(names[i % 4], x, y, z);
                    if (i < size / 2 * done) { ship.Put(names[i % 4], x, y + 1, z); realArm.Put(names[i % 4], x, y, z); }
                }
                Project(hull, arm); GC.Collect(); var start = Stopwatch.StartNew(); WS<int>("TotalBlocks"); double begin = start.Elapsed.TotalMilliseconds; slow = true; Frame(1);
                var p = ((Dictionary<long, Projection>)World.Get(session, "projections"))[7];
                var times = new List<double>(); var main = new List<double>();
                for (int i = 0; i < 60; i++)
                {
                    World.Set(p, "countedAt", 0);
                    var watch = Stopwatch.StartNew(); p.Update(1000 + i); main.Add(watch.Elapsed.TotalMilliseconds);
                    var job = jobs.Dequeue(); watch.Restart(); job[0](); times.Add(watch.Elapsed.TotalMilliseconds); job[1]();
                }
                var idle = Stopwatch.StartNew(); for (int i = 0; i < 10000; i++) p.Update(1059); idle.Stop(); main.Sort();
                times.Sort();
                var hash = new List<double>();
                for (int i = 0; i < 20; i++) { var watch = Stopwatch.StartNew(); StoredHash(); hash.Add(watch.Elapsed.TotalMilliseconds); }
                hash.Sort();
                WS<string>("Hash"); var read = Stopwatch.StartNew(); for (int i = 0; i < 1000; i++) WS<string>("Hash"); read.Stop();
                Console.WriteLine("        " + (size + 2) + " blocks, " + done * 100 + "% placed: background median " + times[30].ToString("0.00") + " ms, worst " + times[59].ToString("0.00") + " ms; main thread " + main[30].ToString("0.000") + " ms; a frame without a count " + (idle.Elapsed.TotalMilliseconds / 10).ToString("0.00") + " us; first read, copy and count, " + begin.ToString("0.0") + " ms; hash from the stored blueprint " + hash[10].ToString("0.0") + " ms; one more read of the hash " + read.Elapsed.TotalMilliseconds.ToString("0.0") + " us");
            }
    }
}
