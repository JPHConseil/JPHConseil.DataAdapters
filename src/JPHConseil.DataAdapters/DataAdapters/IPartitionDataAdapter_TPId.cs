namespace JPHConseil.DataAdapters
{
    public interface IPartitionDataAdapter<TPId>
    {
        TPId PartitionId { get; }
    }
}
