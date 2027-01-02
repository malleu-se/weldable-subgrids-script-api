using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game;

namespace WSAPI
{
    // The WS. terminal properties of projectors. Each has the name, type and meaning of the projector's own member, for every
    // grid of the build instead of the first. Where the numbers come from is behind IWholeBuild.
    internal static class WSProperties
    {
        internal const string Prefix = "WS.";
        private static readonly BuildCount Nothing = new BuildCount();

        private static IWholeBuild source;
        private static Action registerMore;
        private static volatile bool projectorMade; // set from the threads that load grids
        private static bool registered;

        // Call from the session's BeforeStart, on the server: the world's blocks are loaded and no script has run yet.
        // "more" adds further properties at the same safe moment, right after these.
        internal static void Load(IWholeBuild wholeBuild, Action more = null)
        {
            source = wholeBuild;
            registerMore = more;
            Register();
        }

        // Call from the session's UnloadData, always. The game drops all terminal controls itself after that.
        internal static void Unload()
        {
            source = null;
            projectorMade = false;
            registered = false;
        }

        internal static void ProjectorMade()
        {
            projectorMade = true;
        }

        // The game makes the projector's own controls with the first projector, and only if their list does not exist yet.
        // Adding a property earlier would create that list, and projectors would have no controls for the whole session.
        internal static void Register()
        {
            if (registered || source == null || !projectorMade) return;
            registered = true;
            Add("TotalBlocks", build => build.Total);
            Add("RemainingBlocks", build => build.Remaining);
            Add("BuildableBlocksCount", build => build.Buildable);
            Add("RemainingArmorBlocks", build => build.RemainingArmor);
            // A new dictionary for every read, as the game gives: a script may change its own.
            Add("RemainingBlocksPerType", build => new Dictionary<MyDefinitionBase, int>(build.RemainingPerType));
            Add("IsFinished", build => build.Total > 0 && build.Remaining == 0);
            if (registerMore != null) registerMore();
        }

        private static void Add<T>(string name, Func<BuildCount, T> value)
        {
            var property = MyAPIGateway.TerminalControls.CreateProperty<T, IMyProjector>(Prefix + name);
            property.Getter = block => value(Latest((IMyProjector)block));
            property.Setter = (block, ignored) => { };
            MyAPIGateway.TerminalControls.AddControl<IMyProjector>(property);
        }

        // All zero before the first count, as the projector's own members are.
        internal static BuildCount Latest(IMyProjector projector)
        {
            return (source == null ? null : source.Latest(projector)) ?? Nothing;
        }
    }
}
