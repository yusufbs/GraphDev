namespace GraphDev.Application.Common.Exceptions;

public class NotFoundException(string message) : Exception(message)
{
    public NotFoundException(string entityName, object key)
        : this($"Entity '{entityName}' with identifier '({key})' was not found.")
    {
    }
}
