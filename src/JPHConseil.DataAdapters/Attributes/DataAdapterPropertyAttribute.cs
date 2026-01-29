namespace JPHConseil.DataAdapters
{
    public class DataAdapterPropertyAttribute : Attribute
    {
        public DataAdapterPropertyAttribute() { }
        public bool Ignore { get; set; }
        public bool Geometry { get; set; }
    }
}
