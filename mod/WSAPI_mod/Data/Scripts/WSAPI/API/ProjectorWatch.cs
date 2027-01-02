using Sandbox.Common.ObjectBuilders;
using VRage.Game.Components;
using VRage.ModAPI;
using VRage.ObjectBuilders;

namespace WSAPI
{
    // Tells when the first projector exists, which is when properties can be added (WSProperties.Register). With "true" this
    // updates together with its projector: ahead of every programmable block's update in the same frame.
    [MyEntityComponentDescriptor(typeof(MyObjectBuilder_Projector), true)]
    public sealed class ProjectorWatch : MyGameLogicComponent
    {
        // The game has made the projector's controls just before. Can be on another thread, so nothing is added here.
        public override void Init(MyObjectBuilder_EntityBase objectBuilder)
        {
            WSProperties.ProjectorMade();
            NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
        }

        // For a first projector that comes after the world was loaded.
        public override void UpdateOnceBeforeFrame()
        {
            WSProperties.Register();
        }
    }
}
