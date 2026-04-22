public class BasicException : Exception
{
    public int StatusCode { get; }

    public BasicException(string message, int statusCode)
        : base(message)
    {
        StatusCode = statusCode;
    }
}