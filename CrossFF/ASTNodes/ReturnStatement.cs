namespace CrossFF.ASTNodes
{
    class ReturnStatement(Expression expression) : Statement()
    {
        public Expression Expression { get; protected set; } = expression;
    }
}
