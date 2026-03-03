namespace JPHConseil.DataAdapters
{
    public interface IDataAdapter<T, TId1, TId2, TId3> : IDataAdapterBase<T, TId1, TId2, TId3>, IDataAdapter where T : class { }
}
