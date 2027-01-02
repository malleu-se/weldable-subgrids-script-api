using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRageMath;

namespace WSAPI.Companion
{
    // One end of a joint in the blueprint: a rotor, hinge or piston base, or a head.
    internal sealed class JointEnd
    {
        public BlueprintBlock Block;
        public Hologram Side;
        public bool Piston;
        public Vector3D Position, Up; // in the blueprint's own layout
        public double Reach;          // bases: how far along Up the head can be
        public double Extension;      // bases: a piston's position or a rotor's displacement in the blueprint

        // For Pair.
        public bool Done, Unclear;
        public JointEnd Nearest;
        public double Distance;
    }

    // A base and its head, on two grids of the blueprint.
    internal sealed class JointPair
    {
        public JointEnd Base, Head;
        public bool Flipped;   // the head is upside down on its base
        public double Along;   // from base to head on the base's axis
        public bool Carries;   // leads from a grid nearer to the projector to the next one; the other pairs close a loop
        public IMyMechanicalConnectionBlock RealBase;
        public IMyAttachableTopBlock RealHead;
        public IMyCubeBlock Partner; // what the real one of the two was attached to
    }

    // The game renumbers each grid of a blueprint apart, so a base no longer names its head. The place is left: a head stands on
    // its base's axis. The tolerances are Weldable Subgrids' (Core/JointMatch), so the same grids count as joined.
    internal static class JointPairs
    {
        private const double Parallel = 0.995;

        internal static List<JointPair> Find(List<JointEnd> bases, List<JointEnd> heads, double cell)
        {
            var pairs = new List<JointPair>();
            FindAll(bases, heads, cell, false, pairs);
            FindAll(bases, heads, cell, true, pairs); // upside down only for what found no upright head
            return pairs;
        }

        private static void FindAll(List<JointEnd> bases, List<JointEnd> heads, double cell, bool flipped, List<JointPair> pairs)
        {
            double tie = 0.05 * cell;
            int before, rounds = 0;
            do
            {
                // Every round but the last uses up a base. The limit is only there so that a fault can never hold up the game.
                if (rounds++ > bases.Count) throw new InvalidOperationException("more joints paired than there are");
                before = pairs.Count;
                foreach (var joint in bases) FindNearest(joint, heads, cell, flipped, tie);
                foreach (var joint in bases)
                {
                    if (joint.Nearest == null || joint.Unclear || !Wins(joint, bases, tie)) continue;
                    joint.Done = joint.Nearest.Done = true;
                    pairs.Add(new JointPair
                    {
                        Base = joint, Head = joint.Nearest, Flipped = flipped,
                        Along = (joint.Nearest.Position - joint.Position).Dot(joint.Up)
                    });
                }
            } while (pairs.Count > before); // a head less can make the rest clear
            foreach (var joint in bases) joint.Done |= joint.Unclear;
        }

        private static void FindNearest(JointEnd joint, List<JointEnd> heads, double cell, bool flipped, double tie)
        {
            joint.Nearest = null;
            joint.Unclear = false;
            joint.Distance = double.MaxValue;
            if (joint.Done || flipped && joint.Piston) return;
            double second = double.MaxValue;
            foreach (var head in heads)
            {
                if (head.Done || head.Piston != joint.Piston || head.Side == joint.Side) continue;
                if ((flipped ? -joint.Up : joint.Up).Dot(head.Up) < Parallel) continue;
                var offset = head.Position - joint.Position;
                double along = offset.Dot(joint.Up);
                if (along < -0.5 * cell || along > joint.Reach || (offset - joint.Up * along).Length() > 0.1 * cell) continue;
                double distance = Math.Abs(along);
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

        // A head that two bases reach goes to the clearly nearer one.
        private static bool Wins(JointEnd joint, List<JointEnd> bases, double tie)
        {
            bool wins = true;
            foreach (var other in bases)
            {
                if (other == joint || other.Nearest != joint.Nearest || other.Distance >= joint.Distance + tie) continue;
                wins = false;
                joint.Unclear |= other.Distance > joint.Distance - tie;
            }
            return wins;
        }
    }
}
