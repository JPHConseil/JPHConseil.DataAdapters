namespace JPHConseil.DataAdapters.FIQL
{
    public class FIQLProperty
    {
        public enum FIQLPropertyType
        {
            Boolean,
            String,
            String_0xBytes,
            String_Base64Bytes,
            String_Datetime,
            String_Date,
            Integer,
            Number
        }
        public string? SQLColumnName { get; set; }
        public string? SelectorName { get; set; }
        public FIQLPropertyType Type { get; set; }
    }
}
