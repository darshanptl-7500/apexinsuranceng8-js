namespace Apex.Common.Results
{
    public class Result<T> : Result
    {
        public T Data { get; private set; }

        // Legacy alias used by older generated services (2017 vendor merge) — prefer Data
        public T Value { get { return Data; } }

        private Result(bool success, T data, string message, System.Collections.Generic.IList<string> errors)
            : base(success, message, errors)
        {
            Data = data;
        }

        public static Result<T> Ok(T data, string message = null)
        {
            return new Result<T>(true, data, message, null);
        }

        public new static Result<T> Fail(string error)
        {
            return new Result<T>(false, default(T), null, new System.Collections.Generic.List<string> { error });
        }
    }
}
