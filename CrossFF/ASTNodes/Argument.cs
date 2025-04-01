namespace CrossFF.ASTNodes
{
    class Argument(Expression expression) : ASTNode()
    {
        public Expression Expression { get; protected set; } = expression;
    }
}
