namespace JPHConseil.DataAdapters
{
    public interface IPartitionDataAdapter<T, TPId> : IDataAdapter<T> where T : class
    {
        TPId PartitionId { get; set; }
    }
}
