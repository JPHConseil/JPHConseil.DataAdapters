namespace JPHConseil.DataAdapters
{
    public interface IDataAdapter<T, TId1, TId2, TId3> : IDataAdapter<T> where T : class
    {
        Task<IEnumerable<T>> GetAllAsync(TId1 id1);
        Task<IEnumerable<T>> GetAllAsync(TId1 id1, TId2 id2);
        Task<T?> GetAsync(TId1 id1, TId2 id2, TId3 id3);
        Task DeleteAsync(TId1 id1, TId2 id2, TId3 id3);
        Task InsertAsync(T t);
        Task UpdateAsync(T t);
        Task UpdateAsync(TId1 id1, TId2 id2, TId3 id3, T t);
    }
}
