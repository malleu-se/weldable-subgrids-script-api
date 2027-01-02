using System.Collections.Generic;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;

namespace WSAPI.Companion
{
    // A block of the blueprint, copied from its hologram: it can still be counted when the hologram is gone.
    internal struct BlueprintBlock
    {
        public MyCubeBlockDefinition Definition;
        public Vector3I Position, Min, Max;
        public MyBlockOrientation Orientation;
        public bool HasFatBlock;
    }

    // Where a grid of the blueprint lies in the real grid it is built on. Whole cells: never off by a moving ship.
    internal struct CellMap
    {
        public Vector3I Origin, X, Y;

        internal static readonly CellMap Same = new CellMap { X = Vector3I.UnitX, Y = Vector3I.UnitY };

        internal Vector3I Cell(Vector3I cell) { return Origin + Turn(cell); }
        internal Vector3I Turn(Vector3I v)
        {
            Vector3I x = X, y = Y, z;
            Vector3I.Cross(ref x, ref y, out z);
            return x * v.X + y * v.Y + z * v.Z;
        }

        internal MyBlockOrientation Turn(MyBlockOrientation orientation)
        {
            return new MyBlockOrientation(
                Base6Directions.GetDirection(Turn(Base6Directions.GetIntVector(orientation.Forward))),
                Base6Directions.GetDirection(Turn(Base6Directions.GetIntVector(orientation.Up))));
        }

        internal bool Equals(CellMap other) { return Origin == other.Origin && X == other.X && Y == other.Y; }
    }

    // One count: on the main thread inside a script's read, or off it as the game's own. Everything it needs is fixed when it
    // starts, except the real grids' cells.
    internal sealed class BuildCounter
    {
        internal struct Part
        {
            public List<BlueprintBlock> Blocks;
            public IMyCubeGrid Real; // null: not there yet
            public CellMap Map;
            public bool Open;        // blocks can be placed
            public Vector3I? Start;  // the one block that can be placed while there is no real grid
            public HashSet<Vector3I> Refused; // heads their joint cannot take; null for none
        }

        internal readonly List<Part> Parts = new List<Part>();
        internal readonly BuildCount Result = new BuildCount();

        internal void Run()
        {
            foreach (var part in Parts)
            {
                Result.Total += part.Blocks.Count;
                foreach (var block in part.Blocks) Count(part, block);
            }
        }

        private void Count(Part part, BlueprintBlock block)
        {
            if (block.HasFatBlock) AddOne(Result.PerType, block.Definition);
            // The game's test for "placed" (MyProjectorBase.UpdateStats): the same block type in the cell.
            var real = part.Real == null ? null : part.Real.GetCubeBlock(part.Map.Cell(block.Position));
            if (real != null && real.BlockDefinition.Id == block.Definition.Id) return;
            Result.Remaining++;
            if (!block.HasFatBlock) Result.RemainingArmor++;
            else AddOne(Result.RemainingPerType, block.Definition);
            if (part.Real == null ? part.Start == block.Position : part.Open && real == null && Fits(part, block)) Result.Buildable++;
        }

        private static void AddOne(Dictionary<MyDefinitionBase, int> types, MyDefinitionBase type)
        {
            int number;
            types.TryGetValue(type, out number);
            types[type] = number + 1;
        }

        // The game's MyProjectorBase.CanBuild as it counts with it, without the physics test: the cells are free and there is a
        // block to mount on. Weldable Subgrids places by the same test on the other grids (Shared/Cells).
        private static bool Fits(Part part, BlueprintBlock block)
        {
            if (part.Refused != null && part.Refused.Contains(block.Position)) return false;
            Vector3I a = part.Map.Cell(block.Min), b = part.Map.Cell(block.Max), position = part.Map.Cell(block.Position);
            if (!part.Real.CanAddCubes(Vector3I.Min(a, b), Vector3I.Max(a, b))) return false;
            Quaternion orientation;
            part.Map.Turn(block.Orientation).GetQuaternion(out orientation);
            return MyCubeGrid.CheckConnectivity((MyCubeGrid)part.Real, block.Definition, block.Definition.GetBuildProgressModelMountPoints(1f), ref orientation, ref position);
        }
    }
}
