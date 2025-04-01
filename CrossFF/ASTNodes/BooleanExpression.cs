namespace CrossFF.ASTNodes
{
    class BooleanExpression(Expression expression) : ASTNode()
    {
        public Expression Expression { get; protected set; } = expression;
    }
}
