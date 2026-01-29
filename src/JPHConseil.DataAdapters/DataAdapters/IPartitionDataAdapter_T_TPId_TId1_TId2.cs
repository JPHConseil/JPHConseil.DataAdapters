namespace JPHConseil.DataAdapters
{
    public interface IPartitionDataAdapter<T, TPId, TId1, TId2> : IDataAdapter<T, TId1, TId2> where T : class
    {
        TPId PartitionId { get; set; }
        bool EnforcePartitionId { get; }
    }
}
