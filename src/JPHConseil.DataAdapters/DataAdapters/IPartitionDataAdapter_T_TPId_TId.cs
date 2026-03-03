namespace JPHConseil.DataAdapters
{
    public interface IPartitionDataAdapter<T, TPId, TId> : IDataAdapterBase<T, TId>, IPartitionDataAdapter<TPId> where T : class
    {
        bool EnforcePartitionId { get; }
    }
}
