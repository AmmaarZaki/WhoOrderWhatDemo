namespace WhoOrderWhat.Shared.Exceptions;

public class TooManyRequestsException : Exception
{
    public TooManyRequestsException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}
