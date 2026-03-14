namespace JPHConseil.DataAdapters
{
    public class PageRequest
    {
        public int                     PageNumber    { get; init; } = 1;
        public int                     PageSize      { get; init; } = 20;
        public IEnumerable<SortField>? OrderBy       { get; init; }
        public bool                    ComputeTotal  { get; init; } = true;
    }
}
