using System;

namespace GitStorage.Model
{
    public class ObjectNotFoundException : Exception
    {
        public ObjectNotFoundException(string message) : base(message) { }
    }

    public class ObjectCorruptException : Exception
    {
        public ObjectCorruptException(string message) : base(message) { }
    }
}
