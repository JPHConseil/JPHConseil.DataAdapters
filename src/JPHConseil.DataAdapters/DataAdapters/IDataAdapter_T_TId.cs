namespace JPHConseil.DataAdapters
{
    public interface IDataAdapter<T, TId> : IDataAdapter<T> where T : class
    {
        Task<T?> GetAsync(TId id);
        Task DeleteAsync(TId id);
        Task<TId> InsertAsync(T t);
        Task UpdateAsync(T t);
        Task UpdateAsync(TId id, T t);
    }
}
