using System;
using System.Collections.Generic;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;

namespace SongsOfConquestAccess.Tests
{
    /// <summary>One of the game's interfaces answering only the members a test names, by method name
    /// (a property is <c>get_Name</c>). Every other member answers its type's default, and
    /// <c>TryGetComponent&lt;T&gt;</c> and <c>HasComponent&lt;T&gt;</c> answer from the components given.</summary>
    public sealed class GameFake<T> : RealProxy where T : class
    {
        private readonly Dictionary<string, Func<object[], object>> _members =
            new Dictionary<string, Func<object[], object>>(StringComparer.Ordinal);
        private readonly List<object> _components = new List<object>();

        public GameFake()
            : base(typeof(T))
        {
        }

        public T Object
        {
            get { return (T)GetTransparentProxy(); }
        }

        public GameFake<T> With(string member, object value)
        {
            return With(member, _ => value);
        }

        public GameFake<T> With(string member, Func<object[], object> answer)
        {
            _members[member] = answer;
            return this;
        }

        public GameFake<T> WithComponent(object component)
        {
            _components.Add(component);
            return this;
        }

        public override IMessage Invoke(IMessage msg)
        {
            IMethodCallMessage call = (IMethodCallMessage)msg;
            System.Reflection.MethodInfo method = (System.Reflection.MethodInfo)call.MethodBase;
            object[] args = (object[])call.Args.Clone();
            object result = null;
            Func<object[], object> answer;
            if (method.Name == "TryGetComponent")
            {
                Type wanted = method.GetGenericArguments()[0];
                args[0] = _components.Find(component => wanted.IsInstanceOfType(component));
                result = args[0] != null;
            }
            else if (method.Name == "HasComponent" && method.IsGenericMethod)
            {
                result = _components.Exists(method.GetGenericArguments()[0].IsInstanceOfType);
            }
            else if (_members.TryGetValue(method.Name, out answer))
            {
                result = answer(args);
            }
            else if (method.ReturnType.IsValueType && method.ReturnType != typeof(void))
            {
                result = Activator.CreateInstance(method.ReturnType);
            }

            return new ReturnMessage(result, args, args.Length, call.LogicalCallContext, call);
        }
    }
}
