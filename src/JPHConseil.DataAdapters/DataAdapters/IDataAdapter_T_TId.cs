namespace JPHConseil.DataAdapters
{
    public interface IDataAdapter<T, TId> : IDataAdapterBase<T, TId>, IDataAdapter where T : class { }
}
