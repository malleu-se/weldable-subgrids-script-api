using System;
using System.Collections.Generic;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.Utils;
using VRageMath;

namespace WSAPI.Companion
{
    // One grid of a projection.
    internal sealed class Hologram
    {
        public MatrixD Layout; // its pose in the blueprint, seen from the first grid
        public CellMap Map;    // from its cells to the real grid's
        public readonly List<BlueprintBlock> Blocks = new List<BlueprintBlock>();

        // As of the last count.
        public bool Joined;       // joints lead here from the first grid, so it is built; a docked ship or a wheel is not
        public IMyCubeGrid Real;  // the grid it is built on; null while there is none
        public JointPair Carrier; // the joint that leads here
    }

    // One projection: which holograms are built, on which real grids, and when to count.
    internal sealed class Projection
    {
        private const int CountEvery = 60; // frames. The game itself recounts at most every 2 s.

        internal readonly IMyProjector Projector;
        internal readonly IMyCubeGrid First;
        internal BuildCount Count { get; private set; }

        private readonly MyProjectorDefinition definition;
        private readonly bool welds;
        private readonly List<Hologram> holograms = new List<Hologram>(); // the first grid first
        private readonly List<JointPair> pairs = new List<JointPair>();
        private readonly HashSet<IMyCubeGrid> realGrids = new HashSet<IMyCubeGrid>();
        private readonly HashSet<IMyCubeGrid> watched = new HashSet<IMyCubeGrid>();
        private MatrixD firstPose;       // where the first hologram is, or will be before this frame ends
        private bool placed;             // the game has put the first hologram there
        private bool counted;            // Count is of this projection, not of the one before
        private bool ended;
        private bool changed;            // since the last count was started
        private bool moving;             // the answer hangs on where a joint stands, which nothing announces
        private BuildCounter running;
        private int countedAt;

        internal Projection(IMyProjector projector, List<IMyCubeGrid> grids, BuildCount last)
        {
            Projector = projector;
            First = projector.ProjectedGrid;
            Count = last;
            ended = First == null || !grids.Contains(First);
            if (ended) return;
            // The game's rule for projectors that weld (MyProjectorBase.AllowWelding). Others only show their holograms.
            definition = projector.SlimBlock.BlockDefinition as MyProjectorDefinition;
            welds = definition != null && definition.AllowWelding && !definition.AllowScaling && !definition.IgnoreSize;
            // The game makes holograms in the blueprint's layout. Weldable Subgrids moves the others along with the real joints
            // later, so all that is needed of them is copied now.
            var toFirst = MatrixD.Invert(First.WorldMatrix);
            var bases = new List<JointEnd>();
            var heads = new List<JointEnd>();
            grids.Remove(First);
            grids.Insert(0, First);
            foreach (var grid in grids) holograms.Add(Copy(grid, toFirst, bases, heads));
            if (welds) pairs.AddRange(JointPairs.Find(bases, heads, projector.CubeGrid.GridSize));
        }

        private static Hologram Copy(IMyCubeGrid grid, MatrixD toFirst, List<JointEnd> bases, List<JointEnd> heads)
        {
            var hologram = new Hologram { Layout = grid.WorldMatrix * toFirst, Map = CellMap.Same };
            var blocks = new List<IMySlimBlock>();
            grid.GetBlocks(blocks);
            foreach (var block in blocks)
            {
                var copy = new BlueprintBlock
                {
                    Definition = (MyCubeBlockDefinition)block.BlockDefinition, Position = block.Position, Min = block.Min, Max = block.Max,
                    Orientation = block.Orientation, HasFatBlock = block.FatBlock != null
                };
                hologram.Blocks.Add(copy);
                var joint = block.FatBlock as IMyMechanicalConnectionBlock;
                // A suspension comes with its wheel, so a wheel is never built from its hologram.
                if (joint == null && !(block.FatBlock is IMyAttachableTopBlock) || joint is IMyMotorSuspension || block.FatBlock is IMyWheel) continue;
                var pose = block.FatBlock.WorldMatrix * toFirst;
                var piston = joint as IMyPistonBase;
                (joint != null ? bases : heads).Add(new JointEnd
                {
                    Block = copy, Side = hologram, Position = pose.Translation, Up = pose.Up,
                    Piston = piston != null || block.FatBlock is IMyPistonTop,
                    Reach = 2 * grid.GridSize + (piston == null ? 0 : piston.HighestPosition),
                    Extension = Extension(joint)
                });
            }
            return hologram;
        }

        // A script asks. Only a projection without a count is counted here; what changes later is left to Update.
        internal BuildCount Read(int tick)
        {
            if (counted || ended || First.Closed || Projector.ProjectedGrid != First) return Count;
            try
            {
                if (!placed) Moved(); // else Update has looked, in the last frame
                countedAt = tick;
                var counter = Prepare();
                running = null; // one that is on its way is not waited for
                counter.Run();
                Finish(counter);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
            return Count;
        }

        // Once per frame, after everything has moved. Starts a count when something changed: at once when a joint got or lost its
        // head or the projection was moved, else at most every CountEvery frames.
        internal void Update(int tick)
        {
            if (ended) return;
            if (First.Closed || Projector.ProjectedGrid != First)
            {
                // The game takes a finished projection down by itself. What was built up to now still counts, then the last count
                // stays, as the game's own does.
                if (changed || countedAt == 0 || PartnersChanged()) StartCount();
                End();
                return;
            }
            placed = true;
            bool moved = Moved();
            if (moved || PartnersChanged()) changed = true;
            else if (countedAt > 0 && (!changed && !moving || tick - countedAt < CountEvery)) return;
            if (running != null) { changed = true; countedAt = Math.Min(countedAt, tick - CountEvery); return; } // next, in a frame or so
            countedAt = tick;
            StartCount();
        }

        internal void End()
        {
            ended = true;
            realGrids.Clear();
            Watch();
        }

        // Never counted, rather than a number that may be wrong.
        internal void Fail(Exception exception)
        {
            Log(exception);
            End();
            running = null;
            Count = null;
        }

        internal static void Log(Exception exception)
        {
            MyLog.Default.WriteLine("[WSAPI] A projection could not be counted: " + exception);
        }

        private void StartCount()
        {
            var counter = Prepare();
            running = counter;
            Exception failure = null;
            MyAPIGateway.Parallel.Start(() =>
            {
                try { counter.Run(); }
                catch (Exception exception) { failure = exception; }
            }, () =>
            {
                // On the main thread, between two frames: no script is in the middle of a run.
                if (running != counter) return; // a later count is there or on its way
                if (failure != null) { Fail(failure); return; }
                running = null;
                Finish(counter);
            });
        }

        private void Finish(BuildCounter counter)
        {
            counter.Result.First = First;
            Count = counter.Result;
            counted = true;
        }

        private BuildCounter Prepare()
        {
            changed = moving = false;
            FindRealGrids();
            Watch();
            var counter = new BuildCounter();
            foreach (var hologram in holograms)
            {
                if (!hologram.Joined) continue;
                var part = new BuildCounter.Part { Blocks = hologram.Blocks, Real = hologram.Real, Map = hologram.Map, Open = welds && IsOpen(hologram) };
                var carrier = hologram.Carrier;
                // The other way round: the head is on the grid before, and the base can be placed on it while it is free.
                if (hologram.Real == null && carrier.Base.Side == hologram && carrier.RealHead != null && carrier.Partner == null)
                    part.Start = carrier.Base.Block.Position;
                if (hologram.Real != null) part.Refused = RefusedHeads(hologram);
                counter.Parts.Add(part);
            }
            return counter;
        }

        // ---- which grids are built, and where

        // From the projector's grid along the real joints, never by guessing from a pose: a joint that hangs or turns leads to the
        // same grid all the same.
        private void FindRealGrids()
        {
            foreach (var hologram in holograms)
            {
                hologram.Joined = false;
                hologram.Real = null;
                hologram.Carrier = null;
            }
            foreach (var pair in pairs) pair.Carries = false;
            realGrids.Clear();
            holograms[0].Joined = true;
            holograms[0].Real = Projector.CubeGrid;
            realGrids.Add(Projector.CubeGrid);
            // Real grids first; then grids whose joint has one end standing; then the rest, which are built later.
            // Every round reaches one more grid. The limit is only there so that a fault can never hold up the game.
            int rounds = 0;
            while (Reach(true, true) || Reach(true, false) || Reach(false, false))
                if (++rounds >= holograms.Count) throw new InvalidOperationException("more grids reached than there are");
            foreach (var pair in pairs)
            {
                pair.RealBase = RealBlock(pair.Base) as IMyMechanicalConnectionBlock;
                pair.RealHead = RealBlock(pair.Head) as IMyAttachableTopBlock;
                pair.Partner = PartnerOf(pair);
            }
        }

        private bool Reach(bool endStands, bool partnerStands)
        {
            foreach (var pair in pairs)
            {
                if (pair.Base.Side.Joined == pair.Head.Side.Joined) continue;
                bool toHead = pair.Base.Side.Joined;
                var child = toHead ? pair.Head : pair.Base;
                IMyCubeGrid real = null;
                if (endStands)
                {
                    var end = RealBlock(toHead ? pair.Base : pair.Head);
                    if (end == null) continue;
                    var partner = toHead ? (IMyCubeBlock)((IMyMechanicalConnectionBlock)end).Top : ((IMyAttachableTopBlock)end).Base;
                    if (partnerStands)
                    {
                        if (partner == null || partner.Closed || partner.CubeGrid.MarkedForClose || !Matches(partner, child) ||
                            end.WorldMatrix.Up.Dot(partner.WorldMatrix.Up) < 0 != pair.Flipped || !realGrids.Add(partner.CubeGrid)) continue;
                        real = partner.CubeGrid;
                    }
                    else if (!toHead && partner != null) continue;
                }
                child.Side.Joined = true;
                child.Side.Real = real;
                child.Side.Carrier = pair;
                pair.Carries = true;
                return true;
            }
            return false;
        }

        // The real block that stands for a joint's end, when it is placed as in the blueprint.
        private static IMyCubeBlock RealBlock(JointEnd end)
        {
            var grid = end.Side.Real;
            var real = grid == null || grid.MarkedForClose ? null : grid.GetCubeBlock(end.Side.Map.Cell(end.Block.Position));
            return real != null && real.FatBlock != null && Matches(real.FatBlock, end) ? real.FatBlock : null;
        }

        // The same block in the same cell, turned the same way in its grid: then the whole real grid has the blueprint's cells.
        private static bool Matches(IMyCubeBlock real, JointEnd end)
        {
            var there = real.CubeGrid.GetCubeBlock(end.Side.Map.Cell(end.Block.Position));
            var turned = end.Side.Map.Turn(end.Block.Orientation);
            return there != null && there.FatBlock == real && there.BlockDefinition.Id == end.Block.Definition.Id &&
                there.Orientation.Forward == turned.Forward && there.Orientation.Up == turned.Up;
        }

        // ---- where Weldable Subgrids holds back on a grid that is there

        // Nothing goes on a head that stands alone on an unfinished rotor or hinge and is not turned to the blueprint's angle
        // yet: it is turned first (Server/JointKeeper).
        private bool IsOpen(Hologram hologram)
        {
            var pair = hologram.Carrier;
            if (pair == null || hologram.Real == null || pair.Head.Side != hologram || ((MyCubeGrid)hologram.Real).BlocksCount != 1) return true;
            var stator = pair.RealBase as IMyMotorStator;
            if (stator == null || stator.IsFunctional) return true;
            moving = true;
            var parent = pair.Base.Side;
            var target = hologram.Layout * MatrixD.Invert(parent.Layout) * (parent.Real == Projector.CubeGrid ? firstPose : parent.Real.WorldMatrix);
            var pose = hologram.Real.WorldMatrix;
            return Vector3D.Distance(pose.Translation, target.Translation) < 0.05 &&
                pose.Forward.Dot(target.Forward) > 0.99996 && pose.Right.Dot(target.Right) > 0.99996; // half a degree
        }

        // The missing heads of joints between two grids that are both there already, where the joint cannot take the head as it
        // stands now.
        private HashSet<Vector3I> RefusedHeads(Hologram hologram)
        {
            HashSet<Vector3I> refused = null;
            foreach (var pair in pairs)
            {
                if (pair.Head.Side != hologram || pair.Carries || pair.RealHead != null || !pair.Base.Side.Joined || CanTakeHead(pair)) continue;
                if (refused == null) refused = new HashSet<Vector3I>();
                refused.Add(pair.Head.Block.Position);
            }
            return refused;
        }

        private bool CanTakeHead(JointPair pair)
        {
            var joint = pair.RealBase;
            if (joint == null) return false;
            moving = true;
            var top = joint.Top;
            if (top != null && (realGrids.Contains(top.CubeGrid) || ((MyCubeGrid)top.CubeGrid).BlocksCount != 1)) return false;
            var toWorld = MatrixD.Invert(pair.Head.Side.Layout) * pair.Head.Side.Real.WorldMatrix;
            var pose = joint.WorldMatrix;
            var offset = Vector3D.Transform(pair.Head.Position, toWorld) - pose.Translation;
            var up = Vector3D.TransformNormal(pair.Head.Up, toWorld);
            double along = offset.Dot(pose.Up);
            double travel = Extension(joint) - pair.Base.Extension;
            return up.Dot(pose.Up) * (pair.Flipped ? -1 : 1) > 0.999 && (offset - pose.Up * along).Length() < 0.25 && Math.Abs(along - pair.Along - travel) < 0.25;
        }

        private static double Extension(IMyMechanicalConnectionBlock joint)
        {
            var piston = joint as IMyPistonBase;
            var stator = joint as IMyMotorStator;
            return piston != null ? piston.CurrentPosition : stator != null ? stator.Displacement : 0;
        }

        // ---- what has changed

        // The projector's offset or rotation, or the grid it is on: seen in the cells the first hologram falls on.
        private bool Moved()
        {
            firstPose = placed ? First.WorldMatrix : ComingPose();
            var origin = CellOf(Vector3I.Zero);
            var map = new CellMap { Origin = origin, X = CellOf(Vector3I.UnitX) - origin, Y = CellOf(Vector3I.UnitY) - origin };
            bool moved = holograms[0].Real != Projector.CubeGrid || !map.Equals(holograms[0].Map);
            holograms[0].Map = map;
            return moved;
        }

        private Vector3I CellOf(Vector3I cell)
        {
            return Projector.CubeGrid.WorldToGridInteger(Vector3D.Transform((Vector3D)cell * First.GridSize, firstPose));
        }

        // The game puts new holograms in their place in the projector's own update, at the end of the frame they came in, and a
        // script can read before that. This is the place they get (MyProjectorClipboard.UpdateGridTransformations): turned by
        // the projector's rotation, moved by its offset, with the blueprint's first block on the projector. The scale of a
        // projector that only shows is not known here; if the cells differ in the end, Update counts again in the same frame.
        private MatrixD ComingPose()
        {
            var ship = Projector.WorldMatrix;
            double cell = First.GridSize;
            var turn = (Vector3)Projector.ProjectionRotation * MathHelper.ToRadians(definition == null ? 90 : definition.RotationAngleStepDeg);
            var coming = MatrixD.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(turn.X, turn.Y, turn.Z)) * ship;
            coming.Translation -= Vector3D.TransformNormal((Vector3D)Projector.ProjectionOffset * cell, ship);
            bool scales = definition != null && definition.AllowScaling;
            if (!scales && holograms[0].Blocks.Count > 0)
                coming.Translation -= Vector3D.TransformNormal((Vector3D)holograms[0].Blocks[0].Position * cell, coming);
            return coming;
        }

        private static IMyCubeBlock PartnerOf(JointPair pair)
        {
            if (pair.RealBase != null) return pair.RealBase.Top;
            return pair.RealHead == null ? null : pair.RealHead.Base;
        }

        private bool PartnersChanged()
        {
            foreach (var pair in pairs)
                if (PartnerOf(pair) != pair.Partner) return true;
            return false;
        }

        private void Watch()
        {
            watched.RemoveWhere(grid =>
            {
                if (realGrids.Contains(grid)) return false;
                grid.OnBlockAdded -= BlockChanged;
                grid.OnBlockRemoved -= BlockChanged;
                grid.OnBlockIntegrityChanged -= BlockChanged;
                return true;
            });
            foreach (var grid in realGrids)
            {
                if (!watched.Add(grid)) continue;
                grid.OnBlockAdded += BlockChanged;
                grid.OnBlockRemoved += BlockChanged;
                grid.OnBlockIntegrityChanged += BlockChanged; // a neighbor's mount points come with its build stage
            }
        }

        private void BlockChanged(IMySlimBlock block)
        {
            changed = true;
        }
    }
}
