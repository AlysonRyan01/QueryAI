namespace QueryAI.Application.Questions.Services;

public sealed class QuestionAdmission : IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task<TResult> RunAsync<TResult>(
        Func<Task<TResult>> operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            return await operation();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void Dispose() => _semaphore.Dispose();
}
