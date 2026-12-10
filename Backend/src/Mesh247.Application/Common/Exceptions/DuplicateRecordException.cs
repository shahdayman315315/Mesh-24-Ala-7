namespace Mesh247.Application.Common.Exceptions;

public sealed class DuplicateRecordException : Exception
{
    public DuplicateRecordException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
