namespace Application.Dictionary;

public interface IDictionaryService
{
    Task<IReadOnlyList<string>> GetRandomWordsAsync(int count, WordTypes types, CancellationToken ct = default);
}
