namespace JPHConseil.DataAdapters
{
    public interface IDataAdapterBase<T, TId1, TId2, TId3, TId4> : IDataAdapterBase<T> where T : class
    {
        Task<IEnumerable<T>> GetAllAsync(TId1 id1);
        Task<IEnumerable<T>> GetAllAsync(TId1 id1, TId2 id2);
        Task<IEnumerable<T>> GetAllAsync(TId1 id1, TId2 id2, TId3 id3);
        Task<T?> GetAsync(TId1 id1, TId2 id2, TId3 id3, TId4 id4);
        Task<int> DeleteAsync(TId1 id1, TId2 id2, TId3 id3, TId4 id4);
        Task InsertAsync(T t);
        Task<int> UpdateAsync(T t);
        Task<int> UpdateAsync(TId1 id1, TId2 id2, TId3 id3, TId4 id4, T t);
    }
}
