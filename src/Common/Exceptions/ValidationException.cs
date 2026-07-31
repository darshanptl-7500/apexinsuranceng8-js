using System;
using System.Collections.Generic;

namespace Apex.Common.Exceptions
{
    public class ValidationException : ApexException
    {
        public IList<string> Errors { get; private set; }

        public ValidationException(string message)
            : base(message, "VALIDATION_ERROR")
        {
            Errors = new List<string> { message };
        }

        public ValidationException(IEnumerable<string> errors)
            : base("One or more validation errors occurred.", "VALIDATION_ERROR")
        {
            Errors = new List<string>(errors);
        }
    }
}
