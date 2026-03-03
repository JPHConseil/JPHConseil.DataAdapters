namespace JPHConseil.DataAdapters
{
    public interface IDataAdapter<T, TId1, TId2> : IDataAdapterBase<T, TId1, TId2>, IDataAdapter where T : class { }
}
