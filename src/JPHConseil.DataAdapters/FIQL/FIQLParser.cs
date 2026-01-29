using JPHConseil.DataAdapters.FIQL.FIQLElements;
using JPHConseil.DataAdapters.FIQL.FIQLGrammar;

namespace JPHConseil.DataAdapters.FIQL
{
    /// <summary>
    /// FIQLParser is an extremely useful tool when presenting collections via REST. 
    /// Indeed, this tool allows the user to filter members of the requested collection.
    /// </summary>
    /// <remarks>
    /// To insert a FIQL query on a collection, use the parameter query=...
    /// </remarks>
    public class FIQLParser
    {
        public FIQLParser()
        {
        }

        public FIQLExpression Parse(string fiqlQuery)
        {
            var expressionTokenDefinitions = new ExpressionTokenDefinitions();
            var tokenizer = new JPHConseil.DataAdapters.FIQL.Tokenizer.Tokenizer(expressionTokenDefinitions.TokenDefinitions);
            var tokens = tokenizer.Tokenize(fiqlQuery);

            FIQLExpression rootExpression = new FIQLExpression();
            foreach (var token in tokens)
            {
                rootExpression.ParseToken(token);
            }
            return rootExpression;
        }
    }
}
