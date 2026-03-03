using System.Reflection;

namespace JPHConseil.DataAdapters.Sql
{
    public static class SqlDataAdapterNamespaceResolver
    {
        public static T GetDataAdapter<T>(this SqlDataAdapterConnection connection) where T : SqlDataAdapter<object>
        {
            return (T)Activator.CreateInstance(typeof(T), new { connection })!;
        }
        public static T GetDataAdapter<T, TPId>(this SqlDataAdapterConnection connection, TPId pid) where T : SqlDataAdapter<object>
        {
            return (T)Activator.CreateInstance(typeof(T), new { connection, pid })!;
        }
        /// <summary>
        /// Retrieves an instance of a data adapter of the specified type from the given assembly, using the provided
        /// SQL data adapter connection.
        /// </summary>
        /// <remarks>The method searches the specified assembly for a non-abstract, non-interface type
        /// that implements the requested data adapter interface. The returned instance is constructed using the inner
        /// database connection from the provided SqlDataAdapterConnection. If no suitable type is found, the method
        /// returns null.</remarks>
        /// <typeparam name="T">The type of data adapter to retrieve. Must implement IDataAdapter<object>.</typeparam>
        /// <param name="connection">The SQL data adapter connection used to initialize the data adapter instance.</param>
        /// <param name="assembly">The assembly to search for a compatible data adapter type.</param>
        /// <returns>An instance of type T if a compatible data adapter is found; otherwise, null.</returns>
        public static T GetDataAdapter<T>(this SqlDataAdapterConnection connection, Assembly assembly) where T : IDataAdapter
        {
            foreach (Type type in assembly.GetTypes())
            {
                if (typeof(T).IsAssignableFrom(type) && typeof(SqlDataAdapter).IsAssignableFrom(type) && !type.IsInterface && !type.IsAbstract)
                {
                    return (T)Activator.CreateInstance(type, new object[] { connection })!;
                }
            }
            throw new DataAdapterException($"No suitable data adapter of type {typeof(T).FullName} found in assembly {assembly.FullName}.");
        }
        /// <summary>
        /// Retrieves an instance of a data adapter of the specified type from the given assembly, using the provided
        /// SQL data adapter connection.
        /// </summary>
        /// <remarks>The method searches the specified assembly for a non-abstract, non-interface type
        /// that implements the requested data adapter interface. The returned instance is constructed using the inner
        /// database connection from the provided SqlDataAdapterConnection. If no suitable type is found, the method
        /// returns null.</remarks>
        /// <typeparam name="T">The type of data adapter to retrieve. Must implement IDataAdapter<object>.</typeparam>
        /// <param name="connection">The SQL data adapter connection used to initialize the data adapter instance.</param>
        /// <param name="assembly">The assembly to search for a compatible data adapter type.</param>
        /// <returns>An instance of type T if a compatible data adapter is found; otherwise, null.</returns>
        public static T GetPartitionDataAdapter<T, TPId>(this SqlDataAdapterConnection connection, Assembly assembly, TPId pId) where T : IPartitionDataAdapter<TPId> 
        {
            foreach (Type type in assembly.GetTypes())
            {
                if (typeof(T).IsAssignableFrom(type) && typeof(SqlDataAdapter).IsAssignableFrom(type) && !type.IsInterface && !type.IsAbstract)
                {
                    return (T)Activator.CreateInstance(type, new object[] { connection, pId })!;
                }
            }
            throw new DataAdapterException($"No suitable partition data adapter of type {typeof(T).FullName} found in assembly {assembly.FullName}.");
        }
    }
}
