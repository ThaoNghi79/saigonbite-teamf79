namespace SaigonBite.Common
{
    public class SessionExpiredException : Exception
    {
        public SessionExpiredException(string message) : base(message)
        {
        }
    }

    public class AccessDeniedException : Exception
    {
        public AccessDeniedException(string message) : base(message)
        {
        }
    }

    public class DataAccessException : Exception
    {
        public DataAccessException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }

    public class InputValidationException : Exception
    {
        public InputValidationException(List<string> errors) : base(string.Join(Environment.NewLine, errors))
        {
            Errors = errors;
        }

        public List<string> Errors { get; }
    }
}
