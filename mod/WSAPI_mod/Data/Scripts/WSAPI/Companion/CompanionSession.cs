using System;
using System.Collections.Generic;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;

namespace WSAPI.Companion
{
    // Finds each projector's holograms and keeps its count. The server only: that is where scripts run.
    // After simulation it runs behind the game's blocks (800) and the mods that place blocks (1000 unless they say otherwise),
    // so no script is in the middle of a run, holograms are where the projector put them and this frame's blocks are there.
    [MySessionComponentDescriptor(MyUpdateOrder.BeforeSimulation | MyUpdateOrder.AfterSimulation, 2000)]
    public sealed class CompanionSession : MySessionComponentBase, IWholeBuild
    {
        private readonly Dictionary<long, Projection> projections = new Dictionary<long, Projection>();
        private readonly List<IMyCubeGrid> added = new List<IMyCubeGrid>();
        private readonly List<long> gone = new List<long>();
        private bool running;
        private int tick = 1; // 0 is never

        public override void BeforeStart()
        {
            if (!MyAPIGateway.Session.IsServer) return;
            running = true;
            MyAPIGateway.Entities.OnEntityAdd += OnEntityAdd;
            WSProperties.Load(this, WSHash.Register); // without the Hash folder: Load(this)
        }

        protected override void UnloadData()
        {
            WSProperties.Unload();
            if (running) MyAPIGateway.Entities.OnEntityAdd -= OnEntityAdd;
            running = false;
        }

        BuildCount IWholeBuild.Latest(IMyProjector projector)
        {
            // Scripts run in the blocks' update (800), ahead of UpdateBeforeSimulation here (2000): holograms that came with this
            // frame are not caught yet when a script reads.
            Catch();
            Projection projection;
            return projections.TryGetValue(projector.EntityId, out projection) ? projection.Read(tick) : null;
        }

        private void OnEntityAdd(IMyEntity entity)
        {
            var grid = entity as MyCubeGrid;
            if (grid != null && grid.IsPreview) added.Add(grid);
        }

        // The game adds all holograms of a projection and names their projector in one call, which it makes before the frame's
        // first session update and so ahead of all scripts. A mod that takes the name off in UpdateAfterSimulation therefore always comes later than this.
        public override void UpdateBeforeSimulation()
        {
            Catch();
            added.Clear(); // paste previews, and holograms that came back into view
        }

        private void Catch()
        {
            if (added.Count == 0) return;
            var holograms = new Dictionary<IMyProjector, List<IMyCubeGrid>>();
            foreach (var grid in added)
            {
                var projector = ((MyCubeGrid)grid).Projector as IMyProjector;
                if (projector == null || grid.Closed) continue;
                List<IMyCubeGrid> grids;
                if (!holograms.TryGetValue(projector, out grids)) holograms.Add(projector, grids = new List<IMyCubeGrid>());
                grids.Add(grid);
            }
            added.RemoveAll(grid => ((MyCubeGrid)grid).Projector != null); // one without a name can still get it
            foreach (var pair in holograms)
            {
                Projection old;
                projections.TryGetValue(pair.Key.EntityId, out old);
                if (old != null && old.First == pair.Key.ProjectedGrid) continue;
                if (old != null) old.End();
                projections.Remove(pair.Key.EntityId);
                try
                {
                    projections.Add(pair.Key.EntityId, new Projection(pair.Key, pair.Value, old == null ? null : old.Count));
                }
                catch (Exception exception)
                {
                    Projection.Log(exception); // reads as never counted
                }
            }
        }

        public override void UpdateAfterSimulation()
        {
            tick++;
            foreach (var pair in projections)
            {
                if (pair.Value.Projector.Closed) { pair.Value.End(); gone.Add(pair.Key); continue; }
                try
                {
                    pair.Value.Update(tick);
                }
                catch (Exception exception)
                {
                    pair.Value.Fail(exception);
                }
            }
            foreach (long id in gone) projections.Remove(id);
            gone.Clear();
        }
    }
}
