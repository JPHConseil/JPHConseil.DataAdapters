namespace JPHConseil.DataAdapters
{
    public interface IPartitionDataAdapter<T, TPId> : IDataAdapterBase<T>, IPartitionDataAdapter<TPId> where T : class { }
}
