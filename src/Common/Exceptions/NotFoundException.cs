using System;

namespace Apex.Common.Exceptions
{
    public class NotFoundException : ApexException
    {
        public string EntityName { get; private set; }
        public object EntityId { get; private set; }

        public NotFoundException(string entityName, object entityId)
            : base(string.Format("{0} with id '{1}' was not found.", entityName, entityId), "NOT_FOUND")
        {
            EntityName = entityName;
            EntityId = entityId;
        }
    }
}
