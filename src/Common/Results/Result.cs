using System.Collections.Generic;

namespace Apex.Common.Results
{
    public class Result
    {
        public bool Success { get; protected set; }
        public string Message { get; protected set; }
        public IList<string> Errors { get; protected set; }

        protected Result(bool success, string message, IList<string> errors)
        {
            Success = success;
            Message = message;
            Errors = errors ?? new List<string>();
        }

        public static Result Ok(string message = null)
        {
            return new Result(true, message, null);
        }

        public static Result Fail(string error)
        {
            return new Result(false, null, new List<string> { error });
        }

        public static Result Fail(IList<string> errors)
        {
            return new Result(false, null, errors);
        }
    }
}
