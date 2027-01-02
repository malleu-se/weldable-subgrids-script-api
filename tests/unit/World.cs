using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Cube;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.ObjectBuilders;
using VRageMath;

// Grids and blocks out of the game's own classes, never initialized: only the fields behind what the mod and the game's counting
// read are set. Cells, poses, mount points, build stages, CanBuild, CheckConnectivity and the events are then the game's own code.
static class World
{
    public const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    public const float Cell = 2.5f;

    public static T New<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));
    static FieldInfo Field(Type type, string name)
    {
        for (; type != null; type = type.BaseType)
        {
            var field = type.GetField(name, Any | BindingFlags.DeclaredOnly) ?? type.GetField("<" + name + ">k__BackingField", Any | BindingFlags.DeclaredOnly);
            if (field != null) return field;
        }
        throw new MissingFieldException(name);
    }
    public static void Set(object target, string name, object value) => Field(target.GetType(), name).SetValue(target, value);
    public static object Get(object target, string name) => Field(target.GetType(), name).GetValue(target);
    // A synced value: an object of the field's own type that holds the default.
    public static void SetSync(object target, string name) { var f = Field(target.GetType(), name); f.SetValue(target, FormatterServices.GetUninitializedObject(f.FieldType)); }

    // ---- definitions
    static readonly Dictionary<string, MyCubeBlockDefinition> definitions = new Dictionary<string, MyCubeBlockDefinition>();
    public static MyCubeBlockDefinition Definition(string name)
    {
        MyCubeBlockDefinition d;
        if (definitions.TryGetValue(name, out d)) return d;
        d = name == "Projector" ? new MyProjectorDefinition { AllowWelding = true, RotationAngleStepDeg = 90 }
            : name.StartsWith("Piston") && name != "PistonTop" ? new MyPistonBaseDefinition { Maximum = 10 }
            : name == "Rotor" || name == "Hinge" ? new MyMotorStatorDefinition() : new MyCubeBlockDefinition();
        d.Id = new MyDefinitionId(TypeOf(name), name);
        if (name != "Armor" && name != "Long") d.Model = "x"; // so a block of the plain type has a FatBlock
        d.Size = name == "Long" ? new Vector3I(1, 1, 3) : Vector3I.One;
        Set(d, "m_center", name == "Long" ? new Vector3I(0, 0, 1) : Vector3I.Zero);
        d.MaxIntegrity = 100; d.CriticalIntegrityRatio = 0.5f;
        var size = (Vector3)d.Size;
        d.MountPoints = Base6Directions.IntDirections.Select(n =>
        {
            // As SetMountPoints makes them: a thin slab in the face, a little smaller than it.
            var along = Vector3.Abs((Vector3)n); var face = Vector3.Max((Vector3)n, Vector3.Zero) * size;
            var from = face - (Vector3)n * 0.0004f + (Vector3.One - along) * 0.001f;
            var to = face + (Vector3)n * 0.0004f + (Vector3.One - along) * (size - 0.001f);
            return new MyCubeBlockDefinition.MountPoint { Normal = n, Start = from, End = to, Enabled = true };
        }).ToArray();
        return definitions[name] = d;
    }
    // Joint parts have the game's types: a stored blueprint is read by them.
    static MyObjectBuilderType TypeOf(string name)
    {
        switch (name)
        {
            case "Rotor": return typeof(MyObjectBuilder_MotorStator);
            case "RotorTop": return typeof(MyObjectBuilder_MotorRotor);
            case "Hinge": return typeof(MyObjectBuilder_MotorAdvancedStator);
            case "HingeTop": return typeof(MyObjectBuilder_MotorAdvancedRotor);
            case "Piston": return typeof(MyObjectBuilder_ExtendedPistonBase);
            case "PistonTop": return typeof(MyObjectBuilder_PistonTop);
            case "Suspension": return typeof(MyObjectBuilder_MotorSuspension);
            case "Wheel": return typeof(MyObjectBuilder_Wheel);
            default: return typeof(MyObjectBuilder_CubeBlock);
        }
    }

    // The game's definition manager with nothing but the blocks above, and what a test adds.
    public static void LoadDefinitions(params MyCubeBlockDefinition[] more)
    {
        foreach (string name in new[] { "Armor", "Long", "Gyro", "Lamp", "Connector", "Rotor", "RotorTop", "Hinge", "HingeTop", "Piston", "PistonTop", "Suspension", "Wheel" }) Definition(name);
        var set = Activator.CreateInstance(typeof(MyDefinitionManager).GetNestedType("DefinitionSet", Any), true);
        ((float[])Get(set, "m_cubeSizes"))[(int)MyCubeSize.Large] = Cell; ((float[])Get(set, "m_cubeSizes"))[(int)MyCubeSize.Small] = 0.5f;
        var byId = (IDictionary)Get(set, "m_definitionsById");
        foreach (var d in definitions.Values.Concat(more)) byId[d.Id] = d;
        var manager = New<MyDefinitionManager>();
        Set(manager, "m_definitions", set);
        Field(typeof(MyDefinitionManager).BaseType, "Static").SetValue(null, manager);
    }
    static MyCubeBlock FatBlock(string name)
    {
        switch (name)
        {
            case "Armor": case "Long": return null;
            case "Rotor": case "Hinge": return New<MyMotorStator>();
            case "RotorTop": case "HingeTop": return New<MyMotorRotor>();
            case "Piston": return New<MyPistonBase>();
            case "PistonTop": return New<MyPistonTop>();
            case "Suspension": return New<MyMotorSuspension>();
            case "Wheel": return New<MyWheel>();
            case "Connector": return New<MyShipConnector>();
            case "Projector": return New<SpaceProjector>();
            default: return New<MyCubeBlock>();
        }
    }
    // Its stored block needs more of the game than there is here; the blueprint in it is all that is read.
    class SpaceProjector : Entities.Blocks.MySpaceProjector
    {
        public List<MyObjectBuilder_CubeGrid> Blueprint;
        public override MyObjectBuilder_CubeBlock GetObjectBuilderCubeBlock(bool copy = false) => new MyObjectBuilder_Projector { ProjectedGrids = Blueprint };
    }
    public static void Hold(this MyProjectorBase projector, params MyObjectBuilder_CubeGrid[] blueprint) { ((SpaceProjector)projector).Blueprint = blueprint == null ? null : blueprint.ToList(); }
    public static List<MyObjectBuilder_CubeGrid> Held(this MyProjectorBase projector) => ((SpaceProjector)projector).Blueprint;
    public static MyObjectBuilder_CubeGrid Store(MyCubeGrid grid) => new MyObjectBuilder_CubeGrid
    {
        GridSizeEnum = grid.GridSizeEnum, PositionAndOrientation = new VRage.MyPositionAndOrientation(grid.WorldMatrix),
        CubeBlocks = grid.CubeBlocks.Select(b => Store(b.BlockDefinition.Id, b.Min, b.Orientation)).ToList()
    };
    public static MyObjectBuilder_CubeBlock Store(MyDefinitionId id, Vector3I min, MyBlockOrientation? turned = null)
    {
        var block = (MyObjectBuilder_CubeBlock)Activator.CreateInstance(id.TypeId);
        block.SubtypeName = id.SubtypeName; block.Min = min; block.BlockOrientation = turned ?? MyBlockOrientation.Identity; block.BuildPercent = 1;
        return block;
    }

    static void Pose(MyEntity entity, MatrixD world)
    {
        if (entity.PositionComp == null) Set(entity, "m_position", new MyPositionComponent());
        Set(entity.PositionComp, "m_worldMatrix", world);
        Set(entity.PositionComp, "m_normalizedInvMatrixDirty", true);
    }

    // ---- grids
    public static MyCubeGrid Grid(MatrixD? pose = null, float cell = Cell)
    {
        var grid = New<MyCubeGrid>();
        Set(grid, "m_cubes", Activator.CreateInstance(Field(typeof(MyCubeGrid), "m_cubes").FieldType, Vector3I.Comparer));
        Set(grid, "m_cubeBlocks", new HashSet<MySlimBlock>());
        Set(grid, "GridSize", cell); Set(grid, "GridSizeR", 1 / cell);
        Pose(grid, pose ?? MatrixD.Identity);
        return grid;
    }
    public static void Move(this MyCubeGrid grid, MatrixD pose)
    {
        var step = MatrixD.Invert(grid.WorldMatrix) * pose;
        foreach (var block in grid.CubeBlocks) if (block.FatBlock != null) Pose(block.FatBlock, block.FatBlock.WorldMatrix * step);
        Pose(grid, pose);
    }
    public static MySlimBlock Put(this MyCubeGrid grid, string name, int x, int y, int z, MyBlockOrientation? turned = null, float built = 1)
    {
        var block = New<MySlimBlock>();
        var orientation = turned ?? MyBlockOrientation.Identity;
        block.BlockDefinition = Definition(name);
        block.Orientation = orientation; block.Min = new Vector3I(x, y, z);
        MySlimBlock.ComputeMax(block.BlockDefinition, orientation, ref block.Min, out block.Max);
        block.Position = MySlimBlock.ComputePositionInGrid(new MatrixI(orientation), block.BlockDefinition, block.Min);
        Set(block, "m_cubeGrid", grid);
        var stack = New<MyComponentStack>();
        Set(stack, "m_blockDefinition", block.BlockDefinition); Set(stack, "m_buildIntegrity", 100 * built); Set(stack, "m_integrity", 100 * built);
        Set(block, "m_componentStack", stack);
        var fat = FatBlock(name);
        if (fat is MyMotorStator) SetSync(fat, "m_dummyDisplacement");
        if (fat != null)
        {
            Set(block, "FatBlock", fat); fat.SlimBlock = block;
            Matrix local; orientation.GetMatrix(out local);
            local.Translation = (Vector3)block.Position * grid.GridSize;
            Pose(fat, (MatrixD)local * grid.WorldMatrix);
        }
        for (int i = block.Min.X; i <= block.Max.X; i++) for (int j = block.Min.Y; j <= block.Max.Y; j++) for (int k = block.Min.Z; k <= block.Max.Z; k++)
            ((IDictionary)Get(grid, "m_cubes")).Add(new Vector3I(i, j, k), new MyCube { CubeBlock = block });
        grid.CubeBlocks.Add(block);
        ((Action<MySlimBlock>)Get(grid, "OnBlockAdded"))?.Invoke(block);
        return block;
    }
    public static void Remove(this MyCubeGrid grid, int x, int y, int z)
    {
        var block = grid.GetCubeBlock(new Vector3I(x, y, z));
        for (int i = block.Min.X; i <= block.Max.X; i++) for (int j = block.Min.Y; j <= block.Max.Y; j++) for (int k = block.Min.Z; k <= block.Max.Z; k++)
            ((IDictionary)Get(grid, "m_cubes")).Remove(new Vector3I(i, j, k));
        grid.CubeBlocks.Remove(block);
        ((Action<MySlimBlock>)Get(grid, "OnBlockRemoved"))?.Invoke(block);
    }
    public static void Weld(this MySlimBlock block, float built)
    {
        Set(block.ComponentStack, "m_buildIntegrity", 100 * built); Set(block.ComponentStack, "m_integrity", 100 * built);
        ((Action<MySlimBlock>)Get(block.CubeGrid, "OnBlockIntegrityChanged"))?.Invoke(block);
    }
    public static void Attach(MySlimBlock joint, MySlimBlock head)
    {
        Set(joint.FatBlock, "m_topBlock", head.FatBlock); Set(head.FatBlock, "m_parentBlock", joint.FatBlock);
    }
    public static void Close(MyEntity entity) { Set(entity, "Closed", true); Set(entity, "MarkedForClose", true); }

    // ---- the projector
    public static MyProjectorBase Projector(MyCubeGrid grid, long id)
    {
        var projector = (MyProjectorBase)grid.Put("Projector", 0, 0, 0).FatBlock;
        Set(projector, "m_entityId", id);
        var clipboard = New<MyProjectorClipboard>();
        Set(clipboard, "m_previewGrids", new List<MyCubeGrid>());
        Set(projector, "m_clipboard", clipboard);
        Set(projector, "m_remainingBlocksPerType", new Dictionary<MyCubeBlockDefinition, int>());
        SetSync(projector, "m_markUnfinishedBlocks");
        return projector;
    }
    // Where the game's own placing (MyProjectorClipboard.UpdateGridTransformations) puts the first hologram.
    public static MatrixD GamePose(MyProjectorBase projector)
    {
        var clipboard = projector.Clipboard;
        Set(clipboard, "m_projector", projector); Set(clipboard, "m_firstUpdateAfterNewBlueprint", true);
        Set(clipboard, "m_copiedGrids", new List<MyObjectBuilder_CubeGrid> { new MyObjectBuilder_CubeGrid() });
        var grid = projector.ProjectedGrid; var container = New<MyEntityComponentContainer>();
        Set(container, "m_entity", grid); Set(grid.PositionComp, "m_container", container); Set(grid.PositionComp, "m_scale", (float?)projector.Scale);
        // The pose is set first; what then tells the rest of the game about it is not there.
        try { typeof(MyProjectorClipboard).GetMethod("UpdateGridTransformations", Any).Invoke(clipboard, null); } catch (TargetInvocationException) { }
        return projector.ProjectedGrid.WorldMatrix;
    }
    public static List<MyCubeGrid> Previews(this MyProjectorBase projector) => projector.Clipboard.PreviewGrids;

    // The game's own two countings: UpdateStats, and MyProjectorUpdateWork.DoWork with what its OnComplete copies.
    public static void GameCounts(this MyProjectorBase projector)
    {
        typeof(MyProjectorBase).GetMethod("UpdateStats", Any).Invoke(projector, null);
        var type = typeof(MyProjectorBase).GetNestedType("MyProjectorUpdateWork", Any);
        var work = Activator.CreateInstance(type, true);
        Set(work, "m_projector", projector); Set(work, "m_grid", projector.ProjectedGrid);
        type.GetMethod("DoWork").Invoke(work, new object[] { null });
        Set(projector, "m_remainingBlocks", Get(work, "m_remainingBlocks")); Set(projector, "m_buildableBlocksCount", Get(work, "m_buildableBlocksCount"));
    }
}
