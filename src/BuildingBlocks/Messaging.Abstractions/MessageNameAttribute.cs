using System;

namespace Messaging.Abstractions
{
    /// <summary>
    /// Name of the message on the wire. It does not depend on the class name, so classes can be renamed safely
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class MessageNameAttribute : Attribute
    {
        public string Name { get; }

        public MessageNameAttribute(string name)
        {
            Name = name;
        }
    }
}
