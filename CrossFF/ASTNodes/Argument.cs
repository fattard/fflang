namespace CrossFF.ASTNodes
{
    class Argument(Expression expression) : ASTNode()
    {
        public Expression Expression { get; protected set; } = expression;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            Expression.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
