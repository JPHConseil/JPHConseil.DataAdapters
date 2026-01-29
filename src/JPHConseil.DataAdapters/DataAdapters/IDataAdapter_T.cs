namespace JPHConseil.DataAdapters
{
    public interface IDataAdapter<T> : IDataAdapter where T : class
    {
        Task<IEnumerable<T>> GetAllAsync();
        Task<IEnumerable<T>> GetAllAsync(string? fiqlQuery);
    }
}
