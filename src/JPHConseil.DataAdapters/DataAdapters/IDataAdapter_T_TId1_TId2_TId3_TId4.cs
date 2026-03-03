namespace JPHConseil.DataAdapters
{
    public interface IDataAdapter<T, TId1, TId2, TId3, TId4> : IDataAdapterBase<T, TId1, TId2, TId3, TId4>, IDataAdapter where T : class { }
}
