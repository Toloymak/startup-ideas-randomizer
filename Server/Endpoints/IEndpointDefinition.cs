namespace Server.Endpoints;

public interface IEndpointDefinition
{
    static abstract void Define(IEndpointRouteBuilder builder);
}
