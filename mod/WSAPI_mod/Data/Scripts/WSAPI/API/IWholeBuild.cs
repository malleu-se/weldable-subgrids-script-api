using System.Collections.Generic;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.ModAPI;

namespace WSAPI
{
    // The only thing the WS. properties ask for.
    internal interface IWholeBuild
    {
        // The projector's count, asked for at every read, on the main thread. A projection that was not counted yet is to be
        // counted here and now. Without a projection: the last count there was. Null when there never was one, or it failed.
        BuildCount Latest(IMyProjector projector);
    }

    // One count over every grid that is being built. Never changed once it is handed over: the next count is a new object,
    // so all values read between two counts belong together. Remaining = RemainingArmor + the sum of RemainingPerType.
    internal sealed class BuildCount
    {
        public IMyCubeGrid First;   // the projection that was counted: the projector's ProjectedGrid then; only WS.Hash reads it
        public int Total;           // blocks of the blueprint
        public int Remaining;       // of those, not placed: the cell is empty or holds another block
        public int Buildable;       // of those, can be placed now
        public int RemainingArmor;  // of the remaining, the ones without a FatBlock
        public readonly Dictionary<MyDefinitionBase, int> RemainingPerType = new Dictionary<MyDefinitionBase, int>(); // the others; no zeros
        public readonly Dictionary<MyDefinitionBase, int> PerType = new Dictionary<MyDefinitionBase, int>(); // of Total, the ones with a FatBlock; only WS.Hash reads it
    }
}
