namespace CrossFF.ASTNodes
{
    class Identifier(Token token) : ASTNode()
    {
        public Token Token { get; protected set; } = token;
    }
}
