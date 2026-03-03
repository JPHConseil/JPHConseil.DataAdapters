using System.Data.Common;

namespace JPHConseil.DataAdapters
{
    public interface IDataAdapterConnection
    {
        public DbConnection InnerDbConnection { get; }
        public DbTransaction? Transaction { get; }
        public Task OpenAsync();
        public Task CloseAsync();
        public Task BeginAsync();
        public Task CommitAsync();
        public Task RollbackAsync();
        public abstract Task<TId> InsertReturningLastInsertedIdAsync<T, TId>(string insertQuery, T t, string idName);
        /// <summary>
        /// This method returns a data adapter of type T. This is used
        /// to get the appropriate data adapter whatever the
        /// implementation of this IDataAdapterConnection is.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public T GetDataAdapter<T>() where T : IDataAdapter;
        public T GetDataAdapter<T, TPId>(TPId pId) where T : IPartitionDataAdapter<TPId>;
    }
}
