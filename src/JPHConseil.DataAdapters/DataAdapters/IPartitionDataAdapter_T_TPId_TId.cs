namespace JPHConseil.DataAdapters
{
    public interface IPartitionDataAdapter<T, TPId, TId> : IDataAdapter<T, TId> where T : class
    {
        TPId PartitionId { get; set; }
        bool EnforcePartitionId { get; }
    }
}
