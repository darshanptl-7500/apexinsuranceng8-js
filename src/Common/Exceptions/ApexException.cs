using System;

namespace Apex.Common.Exceptions
{
    /// <summary>
    /// Base exception for Apex domain errors. Introduced 2017 to replace raw Exception throws.
    /// </summary>
    public class ApexException : Exception
    {
        public string ErrorCode { get; set; }

        public ApexException()
        {
        }

        public ApexException(string message)
            : base(message)
        {
        }

        public ApexException(string message, string errorCode)
            : base(message)
        {
            ErrorCode = errorCode;
        }

        public ApexException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
