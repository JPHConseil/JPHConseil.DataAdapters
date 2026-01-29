using Dapper;
using JPHConseil.DataAdapters.FIQL;
using System.Reflection;
using System.Text;

namespace JPHConseil.DataAdapters.Sql
{
    public class SqlDataAdapter<T> : SqlDataAdapter, IDataAdapter<T> where T : class
    {
        public SqlDataAdapter(SqlDataAdapterConnection dataAdapterConnection, string tableName) : base(dataAdapterConnection, tableName) { }
        protected TProperty GetPropertyValue<TProperty>(T t, string propertyName)
        {
            if (null == t) return default;
            var property = typeof(T).GetProperties().Where(property => property.Name == propertyName).FirstOrDefault();
            if (null == property) throw new MissingMemberException(propertyName);
            var value = property.GetValue(t);
            if (null == value) return default;
            return (TProperty)value;
        }
        protected void SetPropertyValue<TProperty>(T t, string propertyName, TProperty value)
        {
            if (null == t) return;
            var property = typeof(T).GetProperties().Where(property => property.Name == propertyName).FirstOrDefault();
            if (null == property) throw new MissingMemberException(propertyName);
            property.SetValue(t, value);
        }

        protected string GenerateSelectQuery()
        {
            var selectQuery = new StringBuilder($"SELECT ");

            var properties = GenerateListOfProperties(GetProperties);
            properties.ForEach(prop => { selectQuery.Append($"{prop},"); });
            var geomProperties = GenerateListOfGeomProperties(GetProperties);
            geomProperties.ForEach(prop => { selectQuery.Append($"ST_AsWKB({prop}) AS {prop},"); });

            selectQuery
                .Remove(selectQuery.Length - 1, 1)
                .Append($" FROM {TableName}");

            return selectQuery.ToString();
        }


        /// <summary>
        /// This method allow to parse T model to extract the list of
        /// FIQL Properties that will be used to parse FIQL query.
        /// </summary>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        protected IEnumerable<FIQLProperty> GetFIQLProperties()
        {
            var properties = GenerateListOfFIQLProperties(GetProperties);
            List<FIQLProperty> fiqlAttributes = new List<FIQLProperty>();
            foreach (var prop in properties)
            {
                var propertyType = prop.PropertyType;
                if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(Nullable<>))
                {
                    propertyType = Nullable.GetUnderlyingType(propertyType)!;
                }
                FIQLProperty.FIQLPropertyType fiqlPropertyType = propertyType.Name switch
                {
                    nameof(String) => FIQLProperty.FIQLPropertyType.String,
                    nameof(Int32) => FIQLProperty.FIQLPropertyType.Number,
                    nameof(Int16) => FIQLProperty.FIQLPropertyType.Number,
                    nameof(Byte) => FIQLProperty.FIQLPropertyType.Number,
                    nameof(Int64) => FIQLProperty.FIQLPropertyType.Number,
                    nameof(Double) => FIQLProperty.FIQLPropertyType.Number,
                    nameof(Single) => FIQLProperty.FIQLPropertyType.Number,
                    nameof(DateOnly) => FIQLProperty.FIQLPropertyType.String_Date,
                    nameof(DateTime) => FIQLProperty.FIQLPropertyType.String_Datetime,
                    "Byte[]" => FIQLProperty.FIQLPropertyType.String_0xBytes,
                    _ => throw new NotImplementedException()
                };
                fiqlAttributes.Add(new FIQLProperty() { SelectorName = prop.Name, SQLColumnName = prop.Name, Type = fiqlPropertyType });
            }

            return fiqlAttributes;
        }

        protected IEnumerable<PropertyInfo> GetProperties => typeof(T).GetProperties();

        protected static List<string> GenerateListOfProperties(IEnumerable<PropertyInfo> listOfProperties)
        {
            return (from prop in listOfProperties
                    let attributes = prop.GetCustomAttributes(typeof(DataAdapterPropertyAttribute), false)
                    where (
                        attributes.Length <= 0 
                        || (!(attributes[0] as DataAdapterPropertyAttribute)!.Ignore && !(attributes[0] as DataAdapterPropertyAttribute)!.Geometry))
                    select prop.Name).ToList();
        }
        protected static List<PropertyInfo> GenerateListOfFIQLProperties(IEnumerable<PropertyInfo> listOfProperties)
        {
            return (from prop in listOfProperties
                    let attributes = prop.GetCustomAttributes(typeof(DataAdapterPropertyAttribute), false)
                    let fiqlattributes = prop.GetCustomAttributes(typeof(FIQLPropertyAttribute), false)
                    where (attributes.Length <= 0 || (!(attributes[0] as DataAdapterPropertyAttribute)!.Ignore && !(attributes[0] as DataAdapterPropertyAttribute)!.Geometry)) && fiqlattributes.Length > 0
                    select prop).ToList(); ;
        }
        protected static List<string> GenerateListOfGeomProperties(IEnumerable<PropertyInfo> listOfProperties)
        {
            return (from prop in listOfProperties
                    let attributes = prop.GetCustomAttributes(typeof(DataAdapterPropertyAttribute), false)
                    where (attributes.Length > 0 && !(attributes[0] as DataAdapterPropertyAttribute)!.Ignore && (attributes[0] as DataAdapterPropertyAttribute)!.Geometry)
                    select prop.Name).ToList();
        }
        public virtual async Task<IEnumerable<T>> GetAllAsync()
        {
            return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>(GenerateSelectQuery());
        }
        public virtual async Task<IEnumerable<T>> GetAllAsync(string? fiqlQuery)
        {
            if (!String.IsNullOrEmpty(fiqlQuery))
            {
                var fiqlAttributes = GetFIQLProperties();
                FIQLParser fiql = new FIQLParser();
                var parser = fiql.Parse(fiqlQuery);
                var where_clause = parser.ComputeWhereClause(fiqlAttributes);

                return await DataAdapterConnection.InnerDbConnection.QueryAsync<T>(GenerateSelectQuery() + " WHERE " + where_clause.whereSqlStatement, where_clause.sqlParameters);
            }
            else
            {
                return await GetAllAsync();
            }
        }
    }
}

