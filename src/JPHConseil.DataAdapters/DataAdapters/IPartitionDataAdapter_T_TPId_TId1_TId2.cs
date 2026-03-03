namespace JPHConseil.DataAdapters
{
    public interface IPartitionDataAdapter<T, TPId, TId1, TId2> : IDataAdapterBase<T, TId1, TId2>, IPartitionDataAdapter<TPId> where T : class
    {
        bool EnforcePartitionId { get; }
    }
}
