namespace CrossFF.ASTNodes
{
    class ReturnStatement(Expression expression) : Statement()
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
