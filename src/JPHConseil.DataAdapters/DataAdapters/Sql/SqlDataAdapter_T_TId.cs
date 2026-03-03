using Dapper;
using System.Dynamic;
using System.Reflection;
using System.Text;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlDataAdapter<T, TId> : SqlDataAdapter<T>, IDataAdapter<T, TId> where T : class
    {
        private readonly string _idName;
        private readonly bool _autoIncrementId;
        protected string IdName => _idName;
        protected bool AutoIncrementId => _autoIncrementId;
        /// <summary>
        /// Adapter for updating entropy.
        /// If it is null, entropy is not used for this data adapter.
        /// </summary>
        protected readonly IEnumerable<SqlEntropyDataAdapter>? EntropyDataAdapters;
        /// <summary>
        /// </summary>
        /// <param name="dataAdapterConnection"></param>
        /// <param name="tableName"></param>
        /// <param name="idName"></param>
        /// <param name="autoIncrementId"></param>
        /// <param name="entropyDataAdapters"></param>
        protected SqlDataAdapter(SqlDataAdapterConnection dataAdapterConnection, string tableName, string idName = "id", bool autoIncrementId = true, IEnumerable<SqlEntropyDataAdapter>? entropyDataAdapters = null) : base(dataAdapterConnection, tableName)
        {
            _idName = idName;
            _autoIncrementId = autoIncrementId;
            EntropyDataAdapters = entropyDataAdapters;
        }
        public virtual async Task<T?> GetAsync(TId id)
        {
            return await DataAdapterConnection.InnerDbConnection.QuerySingleOrDefaultAsync<T>($"{GenerateSelectQuery()} WHERE {_idName}=@id", new { id });
        }
        public virtual async Task<int> DeleteAsync(TId id)
        {
            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync($"DELETE FROM {TableName} WHERE {_idName}=@id", new { id });
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }

        public virtual async Task<TId> InsertAsync(T t)
        {
            var insertQuery = GenerateInsertQuery();

            if (AutoIncrementId)
            {
                if (null != DataAdapterConnection.Transaction)
                {
                    var id = await DataAdapterConnection.InsertReturningLastInsertedIdAsync<T, TId>(insertQuery, t, _idName);
                    if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
                    return id!;
                }
                else
                {
                    await DataAdapterConnection.BeginAsync();
                    var id = await DataAdapterConnection.InsertReturningLastInsertedIdAsync<T, TId>(insertQuery, t, _idName);
                    if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
                    await DataAdapterConnection.CommitAsync();
                    return id!;
                }
            }
            else
            {
                await DataAdapterConnection.InnerDbConnection.ExecuteAsync(insertQuery, t);
                if (null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
                return default(TId);
            }
        }
        private string GenerateInsertQuery()
        {
            var insertQuery = new StringBuilder($"INSERT INTO {TableName} ");

            insertQuery.Append("(");

            var properties = GenerateListOfProperties(GetProperties);
            properties.ForEach(prop => { if (!AutoIncrementId || prop != _idName) { insertQuery.Append($"{prop},"); } });
            var geomProperties = GenerateListOfGeomProperties(GetProperties);
            geomProperties.ForEach(prop => { insertQuery.Append($"{prop},"); });

            insertQuery
                .Remove(insertQuery.Length - 1, 1)
                .Append(") VALUES (");

            properties.ForEach(prop => { if (!AutoIncrementId || prop != _idName) { insertQuery.Append($"@{prop},"); } });
            geomProperties.ForEach(prop => { insertQuery.Append($"ST_GeomFromWKB(@{prop}),"); });

            insertQuery
                .Remove(insertQuery.Length - 1, 1)
                .Append(")");

            return insertQuery.ToString();
        }

        public virtual async Task<int> UpdateAsync(T t)
        {
            var updateQuery = GenerateUpdateQuery();

            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync(updateQuery, t);
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }

        public virtual async Task<int> UpdateAsync(TId id, T t)
        {
            var updateQuery = GenerateUpdateAllQuery();
            dynamic sqlParameters = new ExpandoObject();
            var dictionary = (IDictionary<string, object>)sqlParameters;

            foreach (var property in t.GetType().GetProperties().Where(t => !t.GetCustomAttributes<DataAdapterPropertyAttribute>().Where(a => a.Ignore).Any()))
                dictionary.Add(property.Name, property.GetValue(t)!);

            dictionary.Add($"Current{_idName}", id);

            var nbRowAffected = await DataAdapterConnection.InnerDbConnection.ExecuteAsync(updateQuery, dictionary);
            if (nbRowAffected > 0 && null != EntropyDataAdapters) foreach (var entropyDataAdapter in EntropyDataAdapters) await entropyDataAdapter.UpdateAsync();
            return nbRowAffected;
        }

        protected string GenerateUpdateQuery()
        {
            var updateQuery = new StringBuilder($"UPDATE {TableName} SET ");
            var properties = GenerateListOfProperties(GetProperties);
            var geomProperties = GenerateListOfGeomProperties(GetProperties);

            properties.ForEach(property =>
            {
                if (!property.Equals(_idName))
                {
                    updateQuery.Append($"{property}=@{property},");
                }
            });

            geomProperties.ForEach(property =>
            {
                if (!property.Equals(_idName))
                {
                    updateQuery.Append($"{property}=ST_GeomFromWKB(@{property}),");
                }
            });

            updateQuery.Remove(updateQuery.Length - 1, 1); //remove last comma
            updateQuery.Append($" WHERE {_idName}=@{_idName}");

            return updateQuery.ToString();
        }

        protected string GenerateUpdateAllQuery()
        {
            var updateQuery = new StringBuilder($"UPDATE {TableName} SET ");
            var properties = GenerateListOfProperties(GetProperties);
            var geomProperties = GenerateListOfGeomProperties(GetProperties);

            properties.ForEach(property =>
            {
                updateQuery.Append($"{property}=@{property},");
            });

            geomProperties.ForEach(property =>
            {
                updateQuery.Append($"{property}=ST_GeomFromWKB(@{property}),");
            });

            updateQuery.Remove(updateQuery.Length - 1, 1); //remove last comma
            updateQuery.Append($" WHERE {IdName}=@Current{IdName}");

            return updateQuery.ToString();
        }
    }
}

