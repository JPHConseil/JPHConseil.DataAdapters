using System.Reflection;

namespace JPHConseil.DataAdapters.Test
{
    internal static class ResourceHelper
    {
        public static string GetResourceAsString(string resourceName)
        {
            string result = "";
            resourceName = Assembly.GetExecutingAssembly().GetName().Name + "." + resourceName;
            using (var stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                using (var reader = new System.IO.StreamReader(stream))
                {
                    result = reader.ReadToEnd();
                }
            }
            return result;
        }
    }
}
