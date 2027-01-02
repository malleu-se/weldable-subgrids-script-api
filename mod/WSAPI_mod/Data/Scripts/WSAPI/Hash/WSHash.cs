using System;
using System.Collections.Generic;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Utils;

namespace WSAPI
{
    // Optional: WS.Hash, a short text that is the same for the same blueprint, over the blocks that WS.TotalBlocks counts.
    // It comes from the blueprint the projector holds, so it is there at the read, with the projector on or off. Switched on
    // by handing Register to WSProperties.Load. Nothing outside this folder knows it.
    internal sealed class WSHash
    {
        // What is known of the blueprint a projector holds.
        private sealed class Known
        {
            public IMyProjector Projector;
            public int Frame = -1;                       // of the last look for another blueprint
            public List<MyObjectBuilder_CubeGrid> Grids; // the blueprint. The game puts a new list for a new one, so the list is its identity
            public IMyCubeGrid Shown;                    // the projection at the last read
            public string Counted;                       // the hash of a counted projection of this blueprint; null while there was none
            public string Stored;                        // the hash from the blueprint itself: null before it is worked out, "" when it is not certain
            public bool Supergridding;                   // the world setting Stored was worked out with
        }

        private readonly Dictionary<long, Known> projectors = new Dictionary<long, Known>();
        private readonly StoredBlueprint stored = new StoredBlueprint();

        // Called once per world, right after the other properties were added, so the time is right for this one too. All that is
        // remembered hangs on the property and goes with it.
        internal static void Register()
        {
            var hash = new WSHash();
            var property = MyAPIGateway.TerminalControls.CreateProperty<string, IMyProjector>(WSProperties.Prefix + "Hash");
            property.Getter = block => hash.Of((IMyProjector)block);
            property.Setter = (block, ignored) => { };
            MyAPIGateway.TerminalControls.AddControl<IMyProjector>(property);
        }

        private string Of(IMyProjector projector)
        {
            Known known;
            if (!projectors.TryGetValue(projector.EntityId, out known))
            {
                foreach (var id in new List<long>(projectors.Keys))
                    if (projectors[id].Projector.Closed) projectors.Remove(id);
                projectors.Add(projector.EntityId, known = new Known { Projector = projector });
            }

            // While a projection is shown it is what gets built, whatever a mod puts into the projector meanwhile, so the
            // blueprint is looked up once for it. Without one: once per frame.
            var shown = projector.ProjectedGrid;
            int frame = MyAPIGateway.Session.GameplayFrameCounter;
            if (shown == null ? known.Frame != frame : known.Shown != shown) Look(known, frame);
            known.Shown = shown;

            if (shown != null && known.Counted == null)
            {
                var build = WSProperties.Latest(projector);
                if (build.First == shown && build.Total > 0)
                {
                    known.Counted = Format(SizeOf(projector), build.Total, build.PerType);
                    // Once per blueprint. The counted one is right if they differ: it is of what is really being built.
                    string expected = Stored(known);
                    if (expected != "" && expected != known.Counted)
                        Log(projector, "the projection gives " + known.Counted + ", the stored blueprint " + expected + ". The projection's is used");
                }
            }
            return known.Counted ?? Stored(known);
        }

        private static void Look(Known known, int frame)
        {
            known.Frame = frame;
            var grids = StoredBlueprint.Of(known.Projector);
            if (grids != null && grids == known.Grids) return;
            known.Grids = grids;
            known.Counted = known.Stored = null;
        }

        private string Stored(Known known)
        {
            if (known.Grids == null) return "";
            bool supergridding = MyAPIGateway.Session.SessionSettings.EnableSupergridding;
            if (known.Stored != null && known.Supergridding == supergridding) return known.Stored;
            known.Supergridding = supergridding;
            known.Stored = "";
            int total;
            var perType = new Dictionary<MyDefinitionBase, int>();
            string why;
            try
            {
                why = stored.Count(known.Projector, known.Grids, supergridding, perType, out total);
            }
            catch (Exception exception)
            {
                why = exception.ToString();
                total = 0;
            }
            if (why != null) Log(known.Projector, "not certain from the stored blueprint, a projection is needed: " + why);
            else if (total > 0) known.Stored = Format(SizeOf(known.Projector), total, perType);
            return known.Stored;
        }

        private static string SizeOf(IMyProjector projector)
        {
            return projector.CubeGrid.GridSizeEnum.ToString();
        }

        private static void Log(IMyProjector projector, string text)
        {
            MyLog.Default.WriteLine("[WSAPI] WS.Hash of projector " + projector.EntityId + ": " + text);
        }

        // FNV-1a, 32 bit, one step per UTF-16 character of "size|total|type=number|type=number...". The types are sorted by
        // character code, so the order of the blocks and the server's language do not matter.
        internal static string Format(string gridSize, int total, Dictionary<MyDefinitionBase, int> perType)
        {
            var types = new List<KeyValuePair<string, int>>(perType.Count);
            foreach (var pair in perType) types.Add(new KeyValuePair<string, int>(pair.Key.ToString(), pair.Value));
            types.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            uint hash = 2166136261;
            Add(ref hash, gridSize + "|" + total);
            foreach (var type in types) Add(ref hash, "|" + type.Key + "=" + type.Value);
            return hash.ToString("x8");
        }

        private static void Add(ref uint hash, string text)
        {
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 16777619;
            }
        }
    }
}
