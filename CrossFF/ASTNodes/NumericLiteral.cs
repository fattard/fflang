namespace CrossFF.ASTNodes
{
    class NumericLiteral(Token token) : ASTNode()
    {
        public Token Token { get; protected set; } = token;
    }
}
