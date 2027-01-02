using System;
using System.Collections.Generic;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace WSAPI
{
    // Counts the blocks a stored blueprint will have once it is projected, without projecting it. From the integration mod for
    // Printed by Mother. The game drops or changes some stored blocks when it makes the holograms; the same is done here, block
    // by block (MyCubeGrid.AddBlock, UpgradeCubeBlock, AddCubeBlock, MySlimBlock.Init). Where the game's outcome does not
    // follow from the stored block and the definitions, the answer is a reason and no number.
    internal sealed class StoredBlueprint
    {
        // One stored grid.
        internal sealed class Grid : StoredJoints.Grid
        {
            public int Total;
            public readonly Dictionary<MyDefinitionBase, int> PerType = new Dictionary<MyDefinitionBase, int>(); // the blocks with a FatBlock
        }

        private static readonly string[] OldColors = { "Red", "Yellow", "Blue", "Green", "Black", "White", "Gray" };

        private readonly HashSet<Vector3I> cells = new HashSet<Vector3I>(Vector3I.Comparer);
        private readonly HashSet<long> ids = new HashSet<long>();
        private Dictionary<MyStringHash, MyCubeBlockDefinition> bySubtype;

        // The projector's own list, not a copy; null when it holds no blueprint. Also there while the projector is off.
        internal static List<MyObjectBuilder_CubeGrid> Of(IMyProjector projector)
        {
            var builder = projector.GetObjectBuilderCubeBlock(false) as MyObjectBuilder_ProjectorBase;
            var grids = builder == null ? null : builder.ProjectedGrids;
            return grids == null || grids.Count == 0 ? null : grids;
        }

        // The first grid and every grid that rotors, hinges and pistons lead to. Returns why the answer is not certain, or null.
        internal string Count(IMyProjector projector, List<MyObjectBuilder_CubeGrid> blueprint, bool supergridding, Dictionary<MyDefinitionBase, int> perType, out int total)
        {
            total = 0;
            // The game's rule for projectors that weld (MyProjectorBase.AllowWelding). Others only show, and the first grid counts.
            var definition = projector.SlimBlock.BlockDefinition as MyProjectorDefinition;
            bool welds = definition != null && definition.AllowWelding && !definition.AllowScaling && !definition.IgnoreSize;
            var grids = new List<Grid>();
            foreach (var grid in blueprint)
            {
                grids.Add(Replay(grid, supergridding));
                if (!welds) break;
            }
            string why = grids[0].Why ?? StoredJoints.FindReached(grids, projector.CubeGrid.GridSize);
            if (why != null) return why;
            foreach (var grid in grids)
            {
                if (!grid.Reached) continue;
                total += grid.Total;
                foreach (var pair in grid.PerType) Add(perType, pair.Key, pair.Value);
            }
            return null;
        }

        private static void Add(Dictionary<MyDefinitionBase, int> types, MyDefinitionBase type, int more)
        {
            int number;
            types.TryGetValue(type, out number);
            types[type] = number + more;
        }

        internal Grid Replay(MyObjectBuilder_CubeGrid builder, bool supergridding)
        {
            var grid = new Grid();
            if (builder == null || builder.CubeBlocks == null)
            {
                grid.Why = grid.NoPlace = "a grid without blocks";
                return grid;
            }
            cells.Clear();
            ids.Clear(); // per grid: the projector gives every grid new ids by itself
            foreach (var block in builder.CubeBlocks)
            {
                grid.Why = Place(grid, block, builder.GridSizeEnum, supergridding);
                if (grid.Why != null) break;
            }
            cells.Clear();
            ids.Clear();
            if (grid.Why != null) CollectPossibleJoints(grid, builder, supergridding);
            StoredJoints.Place(grid, builder.PositionAndOrientation);
            return grid;
        }

        // One block, as the game places it. Returns why the outcome is not certain, or null.
        private string Place(Grid grid, MyObjectBuilder_CubeBlock block, MyCubeSize size, bool supergridding)
        {
            if (block == null) return "a block that is null";
            string why;
            var definition = Resolve(block, out why);
            if (definition == null) return why; // null: the game drops it
            MyBlockOrientation orientation = block.BlockOrientation;
            if (!orientation.IsValid) return "a block (" + definition.Id + ") with an invalid orientation";
            // The game can turn a block with a cube definition before it takes its cells. For one cell that changes nothing.
            if (definition.CubeDefinition != null && definition.Size != Vector3I.One)
                return "a block of several cells with a cube definition (" + definition.Id + "), which the game may turn";
            Vector3I min = block.Min, max = MaxCell(min, definition, orientation);
            // From here the cells are min + (0..more). Counting from min up to max would never end at the largest number there is.
            Vector3I more = max - min;
            if (!AreFree(min, more)) return null;                                    // dropped: it overlaps an earlier block
            if (!KeepsSize(definition.CubeSize, size, supergridding)) return null;   // dropped: for the other grid size
            bool hasFatBlock = HasFatBlock(definition, block.BuildPercent);
            // The second of two equal ids is refused, but not in every way a hologram is made.
            if (hasFatBlock && block.EntityId != 0 && !ids.Add(block.EntityId)) return "two blocks with the same entity id " + block.EntityId;
            for (int x = 0; x <= more.X; x++)
                for (int y = 0; y <= more.Y; y++)
                    for (int z = 0; z <= more.Z; z++) cells.Add(min + new Vector3I(x, y, z));
            grid.Total++;
            if (hasFatBlock) Add(grid.PerType, definition, 1);
            AddJointEnd(grid, block, definition, orientation, max, size);
            return null;
        }

        private bool AreFree(Vector3I min, Vector3I more)
        {
            for (int x = 0; x <= more.X; x++)
                for (int y = 0; y <= more.Y; y++)
                    for (int z = 0; z <= more.Z; z++)
                        if (cells.Contains(min + new Vector3I(x, y, z))) return false;
            return true;
        }

        // MySlimBlock.ComputeMax.
        private static Vector3I MaxCell(Vector3I min, MyCubeBlockDefinition definition, MyBlockOrientation orientation)
        {
            Vector3I extent = definition.Size - 1;
            var matrix = new MatrixI(orientation);
            Vector3I.TransformNormal(ref extent, ref matrix, out extent);
            Vector3I.Abs(ref extent, out extent);
            return min + extent;
        }

        // The size of the grid the block is on counts, not the projector's.
        private static bool KeepsSize(MyCubeSize block, MyCubeSize grid, bool supergridding)
        {
            return block == grid || supergridding;
        }

        // A block of a type of its own always has a FatBlock. A plain one has it when its definition has a model, or when it is
        // cube topology and not built far enough to show its parts (MySlimBlock.UpdateShowParts).
        private static bool HasFatBlock(MyCubeBlockDefinition definition, float buildPercent)
        {
            if (definition.Id.TypeId != typeof(MyObjectBuilder_CubeBlock) || !string.IsNullOrEmpty(definition.Model)) return true;
            var stages = definition.BuildProgressModels;
            if (definition.BlockTopology != MyBlockTopology.Cube || stages == null || stages.Length == 0) return false;
            // The game's steps in the game's precision (MyComponentStack), so the result is the same at the edge.
            float maxIntegrity = definition.MaxIntegrity;
            float buildIntegrity = maxIntegrity * buildPercent;
            float ratio = buildIntegrity / maxIntegrity;
            return !(ratio >= stages[stages.Length - 1].BuildRatioUpperBound);
        }

        // MyCubeGrid.UpgradeCubeBlock in the game's order: an old ladder becomes a passage; the block's own definition; the first
        // definition with that subtype under any type; the same type without an old color at the end of its name. Null: dropped,
        // or with a reason not certain.
        private MyCubeBlockDefinition Resolve(MyObjectBuilder_CubeBlock block, out string why)
        {
            why = null;
            MyCubeBlockDefinition definition;
            if (block is MyObjectBuilder_Ladder)
            {
                if (MyDefinitionManager.Static.TryGetCubeBlockDefinition(new MyDefinitionId(typeof(MyObjectBuilder_Passage), block.SubtypeId), out definition)) return definition;
                why = "an old ladder (" + block.SubtypeName + ") without a passage to become";
                return null;
            }
            var id = block.GetId();
            if (MyDefinitionManager.Static.TryGetCubeBlockDefinition(id, out definition)) return definition;
            string subtype = id.SubtypeName;
            if (!string.IsNullOrEmpty(subtype) && BySubtype().TryGetValue(block.SubtypeId, out definition)) return definition;
            if (subtype == null)
            {
                why = "a block of type " + id.TypeId + " without a subtype and without a definition";
                return null;
            }
            foreach (var color in OldColors)
            {
                if (!subtype.EndsWith(color, StringComparison.InvariantCultureIgnoreCase)) continue;
                var plain = new MyDefinitionId(id.TypeId, subtype.Substring(0, subtype.Length - color.Length));
                if (MyDefinitionManager.Static.TryGetCubeBlockDefinition(plain, out definition)) return definition;
            }
            return null;
        }

        // Made once, and only when a block without a definition turns up: definitions stay the same in a world.
        private Dictionary<MyStringHash, MyCubeBlockDefinition> BySubtype()
        {
            if (bySubtype != null) return bySubtype;
            bySubtype = new Dictionary<MyStringHash, MyCubeBlockDefinition>(MyStringHash.Comparer);
            foreach (var item in MyDefinitionManager.Static.GetAllDefinitions())
            {
                var cube = item as MyCubeBlockDefinition;
                MyCubeBlockDefinition registered;
                if (cube == null || bySubtype.ContainsKey(cube.Id.SubtypeId)) continue;
                if (MyDefinitionManager.Static.TryGetCubeBlockDefinition(cube.Id, out registered)) bySubtype[cube.Id.SubtypeId] = registered;
            }
            return bySubtype;
        }

        // ---- joints

        private static void AddJointEnd(Grid grid, MyObjectBuilder_CubeBlock block, MyCubeBlockDefinition definition, MyBlockOrientation orientation, Vector3I max, MyCubeSize size)
        {
            var kind = StoredJoints.KindOf(definition.Id.TypeId);
            if (kind == StoredJoints.Kind.None) return;
            var piston = definition as MyPistonBaseDefinition;
            if (kind == StoredJoints.Kind.Piston && piston == null) grid.NoPlace = "a piston (" + definition.Id + ") whose definition is not a piston's";
            if (block.BuildPercent < 1 && definition.BuildProgressModels != null)
                foreach (var stage in definition.BuildProgressModels)
                    if (stage.RandomOrientation) grid.NoPlace = "an unfinished joint part (" + definition.Id + ") that the game turns at random";
            StoredJoints.Add(grid, kind, block.Min, max, orientation, definition.ModelOffset, MyDefinitionManager.Static.GetCubeSize(size), piston == null ? 0 : piston.Maximum);
        }

        // For a grid whose blocks are not certain: every joint part it might have, in place of those found so far.
        private void CollectPossibleJoints(Grid grid, MyObjectBuilder_CubeGrid builder, bool supergridding)
        {
            grid.Joints.Clear();
            grid.Heads.Clear();
            foreach (var block in builder.CubeBlocks)
            {
                if (block == null) continue;
                string why;
                var definition = Resolve(block, out why);
                if (definition == null || StoredJoints.KindOf(definition.Id.TypeId) == StoredJoints.Kind.None ||
                    !KeepsSize(definition.CubeSize, builder.GridSizeEnum, supergridding)) continue;
                MyBlockOrientation orientation = block.BlockOrientation;
                if (orientation.IsValid) AddJointEnd(grid, block, definition, orientation, MaxCell(block.Min, definition, orientation), builder.GridSizeEnum);
                else grid.NoPlace = "a joint part (" + definition.Id + ") with an invalid orientation";
            }
        }
    }
}
