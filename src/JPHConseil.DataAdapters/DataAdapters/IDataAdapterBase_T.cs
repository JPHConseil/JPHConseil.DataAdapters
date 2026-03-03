namespace JPHConseil.DataAdapters
{
    public interface IDataAdapterBase<T> where T : class
    {
        string TableName { get; }
        Task<IEnumerable<T>> GetAllAsync();
        Task<IEnumerable<T>> GetAllAsync(string? fiqlQuery);
    }
}
