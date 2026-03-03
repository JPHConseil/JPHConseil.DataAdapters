namespace JPHConseil.DataAdapters
{
    public interface IDataAdapter<T> : IDataAdapterBase<T>, IDataAdapter where T : class { }
}
