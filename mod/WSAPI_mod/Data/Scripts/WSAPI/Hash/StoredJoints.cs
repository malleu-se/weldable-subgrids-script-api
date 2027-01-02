using System;
using System.Collections.Generic;
using Sandbox.Common.ObjectBuilders;
using VRage;
using VRage.Game;
using VRage.ObjectBuilders;
using VRageMath;

namespace WSAPI
{
    // Which stored grids rotors, hinges and pistons lead to from the first one. From the integration mod for Printed by Mother.
    // A projector renumbers each grid apart, so a base no longer names its head. The place is left: a head stands on its base's
    // axis. The tolerances are Weldable Subgrids' (Core/JointMatch), so the same grids count as joined. Where a place is not
    // certain the answer is a reason, not a guess. Companion/JointPairs has the same rule for holograms; this folder does without it.
    internal static class StoredJoints
    {
        private const double Parallel = 0.995; // the least dot product of the two up axes
        private const double Lateral = 0.1;    // cells: how far beside the axis a head may be
        private const double Behind = 0.5;     // cells: how far behind its base
        private const double Tie = 0.05;       // cells: closer than this, two distances are equal

        internal enum Kind { None, Motor, Piston, MotorHead, PistonHead }

        // A base or a head.
        internal sealed class End
        {
            public bool Piston;
            public Vector3D Position, Up; // in its grid
            public double Reach;          // bases: how far along Up the head can be

            // For FindReached.
            internal int Grid;
            internal Vector3D At, Axis;   // Position and Up seen from the first grid
            internal bool Done, Unclear;
            internal End Nearest;
            internal double Distance;
        }

        internal class Grid
        {
            public readonly List<End> Joints = new List<End>();
            public readonly List<End> Heads = new List<End>();
            public string Why;            // why the grid's blocks are not certain, or null; then Joints and Heads are all it might have
            public string NoPlace;        // why the place of the grid or of one of its ends is not known, or null
            public MatrixD World;
            public bool Reached;          // joints lead here from the first grid
        }

        // By the type, which decides the game's class. A suspension comes with its wheel, so neither counts. MyObjectBuilder_RealWheel
        // is a plain rotor head in the game; its own wheels are all MyObjectBuilder_Wheel, also those named "RealWheel".
        internal static Kind KindOf(MyObjectBuilderType type)
        {
            if (type == typeof(MyObjectBuilder_MotorStator) || type == typeof(MyObjectBuilder_MotorAdvancedStator)) return Kind.Motor;
            if (type == typeof(MyObjectBuilder_ExtendedPistonBase) || type == typeof(MyObjectBuilder_PistonBase)) return Kind.Piston;
            if (type == typeof(MyObjectBuilder_MotorRotor) || type == typeof(MyObjectBuilder_MotorAdvancedRotor) || type == typeof(MyObjectBuilder_RealWheel)) return Kind.MotorHead;
            return type == typeof(MyObjectBuilder_PistonTop) ? Kind.PistonHead : Kind.None;
        }

        // Adds a base or head at the place its FatBlock will have: the middle of its cells and the model's offset
        // (MySlimBlock.GetLocalMatrix). cell: of its own grid. highest: a piston's IMyPistonBase.HighestPosition, else 0.
        internal static void Add(Grid grid, Kind kind, Vector3I min, Vector3I max, MyBlockOrientation orientation, Vector3 modelOffset, float cell, float highest)
        {
            Matrix local;
            orientation.GetMatrix(out local);
            bool joint = kind == Kind.Motor || kind == Kind.Piston;
            (joint ? grid.Joints : grid.Heads).Add(new End
            {
                Piston = kind == Kind.Piston || kind == Kind.PistonHead,
                Position = (min + max) * 0.5f * cell + Vector3.TransformNormal(modelOffset, local),
                Up = local.Up,
                Reach = joint ? highest + 2 * cell : 0
            });
        }

        internal static void Place(Grid grid, MyPositionAndOrientation? stored)
        {
            if (!stored.HasValue)
            {
                grid.NoPlace = "no stored position";
                return;
            }
            var pose = stored.Value;
            grid.World = MatrixD.CreateWorld(pose.Position, pose.Forward, pose.Up);
            if (!grid.World.IsValid()) grid.NoPlace = "an invalid stored position";
        }

        // Sets Reached. cell: of the PROJECTOR's grid, which scales the tolerances. Returns null when the answer is certain, else why
        // it is not: a place is unknown, or a grid whose blocks are not certain has an end that fits one on the way from the first
        // grid. Ends that fit nothing there cannot change which of the others pair, so such a grid does not matter.
        internal static string FindReached<T>(List<T> grids, double cell) where T : Grid
        {
            foreach (var grid in grids) grid.Reached = false;
            grids[0].Reached = true;
            if (grids.Count == 1) return null;
            for (int i = 0; i < grids.Count; i++)
                if (grids[i].NoPlace != null) return Name(i, grids.Count) + grids[i].NoPlace;

            var joints = new List<End>();
            var heads = new List<End>();
            var toFirst = MatrixD.Invert(grids[0].World);
            for (int i = 0; i < grids.Count; i++)
            {
                var layout = grids[i].World * toFirst;
                Collect(grids[i].Joints, i, ref layout, joints);
                Collect(grids[i].Heads, i, ref layout, heads);
            }

            // All that fits, which is more than what pairs.
            var links = new List<KeyValuePair<int, int>>();
            double along;
            foreach (var joint in joints)
                foreach (var head in heads)
                    if (Fits(joint, head, cell, false, out along) || Fits(joint, head, cell, true, out along))
                        links.Add(new KeyValuePair<int, int>(joint.Grid, head.Grid));
            if (Walk(grids, links) > 1)
                for (int i = 0; i < grids.Count; i++)
                    if (grids[i].Reached && grids[i].Why != null) return Name(i, grids.Count) + grids[i].Why;

            links.Clear();
            Pair(joints, heads, cell, false, links);
            Pair(joints, heads, cell, true, links); // upside down only for what found no upright head
            Walk(grids, links);
            return null;
        }

        private static string Name(int index, int count)
        {
            return "grid " + (index + 1) + " of " + count + ": ";
        }

        private static void Collect(List<End> from, int grid, ref MatrixD layout, List<End> to)
        {
            foreach (var end in from)
            {
                end.Grid = grid;
                end.At = Vector3D.Transform(end.Position, layout);
                end.Axis = Vector3D.TransformNormal(end.Up, layout);
                end.Done = end.Unclear = false;
                end.Nearest = null;
                to.Add(end);
            }
        }

        // Sets Reached on the grids the links lead to, either way along a link. Returns how many, the first one included.
        private static int Walk<T>(List<T> grids, List<KeyValuePair<int, int>> links) where T : Grid
        {
            for (int i = 0; i < grids.Count; i++) grids[i].Reached = i == 0;
            int reached = 1, before, rounds = 0;
            do
            {
                // Every round but the last reaches another grid. The limit is only there so that a fault can never hold up the game.
                if (rounds++ >= grids.Count) throw new InvalidOperationException("more grids reached than there are");
                before = reached;
                foreach (var link in links)
                {
                    if (grids[link.Key].Reached == grids[link.Value].Reached) continue;
                    grids[link.Key].Reached = grids[link.Value].Reached = true;
                    reached++;
                }
            } while (reached > before);
            return reached;
        }

        private static bool Fits(End joint, End head, double cell, bool flipped, out double distance)
        {
            distance = 0;
            if (head.Piston != joint.Piston || head.Grid == joint.Grid || flipped && joint.Piston) return false;
            double parallel = joint.Axis.Dot(head.Axis);
            if ((flipped ? -parallel : parallel) < Parallel) return false;
            var offset = head.At - joint.At;
            double along = offset.Dot(joint.Axis);
            if ((offset - joint.Axis * along).Length() > Lateral * cell || along < -Behind * cell || along > joint.Reach) return false;
            distance = Math.Abs(along);
            return true;
        }

        // Each base and its nearest fitting head, in rounds: a head less can make the rest clear. A base with two heads equally near is
        // left out, and so are two bases equally near to one head. What is unclear at the end is not tried upside down.
        private static void Pair(List<End> joints, List<End> heads, double cell, bool flipped, List<KeyValuePair<int, int>> links)
        {
            double tie = Tie * cell;
            int before, rounds = 0;
            do
            {
                if (rounds++ > joints.Count) throw new InvalidOperationException("more joints paired than there are"); // as in Walk
                before = links.Count;
                foreach (var joint in joints) FindNearest(joint, heads, cell, flipped, tie);
                foreach (var joint in joints)
                {
                    if (joint.Nearest == null || joint.Unclear || !IsNearest(joint, joints, tie)) continue;
                    joint.Done = joint.Nearest.Done = true;
                    links.Add(new KeyValuePair<int, int>(joint.Grid, joint.Nearest.Grid));
                }
            } while (links.Count > before);
            foreach (var joint in joints) joint.Done |= joint.Unclear;
        }

        private static void FindNearest(End joint, List<End> heads, double cell, bool flipped, double tie)
        {
            joint.Nearest = null;
            joint.Unclear = false;
            joint.Distance = double.MaxValue;
            if (joint.Done) return;
            double second = double.MaxValue;
            foreach (var head in heads)
            {
                double distance;
                if (head.Done || !Fits(joint, head, cell, flipped, out distance)) continue;
                if (distance < joint.Distance)
                {
                    second = joint.Distance;
                    joint.Distance = distance;
                    joint.Nearest = head;
                }
                else second = Math.Min(second, distance);
            }
            joint.Unclear = joint.Nearest != null && second - joint.Distance < tie;
        }

        // A head that several bases reach goes to the clearly nearest one.
        private static bool IsNearest(End joint, List<End> joints, double tie)
        {
            bool nearest = true;
            foreach (var other in joints)
            {
                if (other == joint || other.Nearest != joint.Nearest || other.Distance >= joint.Distance + tie) continue;
                nearest = false;
                joint.Unclear |= other.Distance > joint.Distance - tie;
            }
            return nearest;
        }
    }
}
