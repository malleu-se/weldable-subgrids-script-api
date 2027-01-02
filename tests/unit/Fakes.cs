using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;

// An object of a game interface that answers only the members a test gives it; anything else throws, so a test shows every
// member the mod uses.
class Fake : RealProxy
{
    readonly Dictionary<string, Func<MethodInfo, object[], object>> members = new Dictionary<string, Func<MethodInfo, object[], object>>();
    bool loose;
    Fake(Type type) : base(type) { }

    // Answers everything with a default: for the game's platform layer, which its static initializers ask for settings.
    public static object Loose(Type type) => new Fake(type) { loose = true }.GetTransparentProxy();
    static object Default(Type type) => type == typeof(void) ? null : type.IsInterface ? Loose(type) : type.IsValueType ? Activator.CreateInstance(type) : null;

    public static T Of<T>(Action<Fake> setup)
    {
        var fake = new Fake(typeof(T));
        setup(fake);
        return (T)fake.GetTransparentProxy();
    }

    public Fake On(string member, Func<object> value) { members[member] = (m, a) => value(); return this; }
    public Fake On(string member, Func<MethodInfo, object[], object> call) { members[member] = call; return this; }

    public override IMessage Invoke(IMessage message)
    {
        var call = (IMethodCallMessage)message;
        try
        {
            var method = (MethodInfo)call.MethodBase;
            Func<MethodInfo, object[], object> member;
            if (!members.TryGetValue(method.Name.Replace("get_", ""), out member))
            {
                if (loose) return new ReturnMessage(Default(method.ReturnType), null, 0, call.LogicalCallContext, call);
                throw new NotImplementedException("not faked: " + method.DeclaringType + "." + method.Name);
            }
            return new ReturnMessage(member(method, call.InArgs), null, 0, call.LogicalCallContext, call);
        }
        catch (Exception e) { return new ReturnMessage(e, call); }
    }
}
