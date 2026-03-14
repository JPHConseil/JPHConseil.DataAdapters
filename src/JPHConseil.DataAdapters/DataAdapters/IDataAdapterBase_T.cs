namespace JPHConseil.DataAdapters
{
    public interface IDataAdapterBase<T> where T : class
    {
        string TableName { get; }
        Task<IEnumerable<T>> GetAllAsync();
        Task<IEnumerable<T>> GetAllAsync(string? fiqlQuery);
        Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest);
        Task<PagedResult<T>> GetPageAsync(PageRequest pageRequest, string? fiqlQuery);
    }
}
