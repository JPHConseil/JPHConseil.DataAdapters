using JPHConseil.DataAdapters.FIQL.Tokenizer;

namespace JPHConseil.DataAdapters.FIQL.FIQLElements
{
    class FIQLOperator : IFLQLElement
    {
        char _operator;

        public void ParseToken(DslToken token)
        {
            if (token.TokenType != "operator")
                throw new FIQLException("Error while parsing a constraint : token " + token.ToString() + " is not an operator.");

            _operator = token.Value[0];
        }

        public (string whereSqlStatement, IDictionary<string, Object> sqlParameters) ComputeWhereClause(IEnumerable<FIQLProperty> attributes)
        {
            return ((_operator == ';') ? " AND " : " OR ", new Dictionary<string, Object>());
        }

        public override string ToString()
        {
            return (_operator == ';') ? " AND " : " OR ";
        }
    }
}
