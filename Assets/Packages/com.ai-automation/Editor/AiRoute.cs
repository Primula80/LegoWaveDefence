#if UNITY_EDITOR
using System;

namespace AI.Automation
{
    // Usage: [AiRoute("route_name_here")]
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public sealed class AiRouteAttribute : Attribute
    {
        public string Name { get; }

        /// <summary>
        /// Mark a static method as an AI-callable endpoint.
        /// The server reflects for this attribute and exposes Name as the route.
        /// </summary>
        public AiRouteAttribute(string name)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
        }
    }
}
#endif
