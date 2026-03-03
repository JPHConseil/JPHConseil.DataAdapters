namespace JPHConseil.DataAdapters
{
    public interface IDataAdapterBase<T, TId> : IDataAdapterBase<T> where T : class
    {
        Task<T?> GetAsync(TId id);
        Task<int> DeleteAsync(TId id);
        Task<TId> InsertAsync(T t);
        Task<int> UpdateAsync(T t);
        Task<int> UpdateAsync(TId id, T t);
    }
}
