using Application.IdeaGeneration.Cli;

namespace Tests.IdeaGeneration;

/// <summary>
/// Records the request and returns a prepared result (or throws a prepared exception).
/// </summary>
internal sealed class FakeCliProcessRunner : ICliProcessRunner
{
    private readonly Func<CliProcessRequest, CliProcessResult> _handler;

    public FakeCliProcessRunner(CliProcessResult result) : this(_ => result)
    {
    }

    public FakeCliProcessRunner(Func<CliProcessRequest, CliProcessResult> handler)
    {
        _handler = handler;
    }

    public CliProcessRequest? LastRequest { get; private set; }

    public bool WorkingDirectoryExistedDuringRun { get; private set; }

    public Task<CliProcessResult> RunAsync(CliProcessRequest request, CancellationToken ct = default)
    {
        LastRequest = request;
        WorkingDirectoryExistedDuringRun = Directory.Exists(request.WorkingDirectory);
        return Task.FromResult(_handler(request));
    }
}
