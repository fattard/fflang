namespace CrossFF.ASTNodes
{
    class Identifier(Token token) : ASTNode()
    {
        public Token Token { get; protected set; } = token;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            visitor.VisitEnded(this);
        }
    }
}
