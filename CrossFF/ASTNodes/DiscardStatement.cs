namespace CrossFF.ASTNodes
{
    class DiscardStatement(FunctionInvocation functionInvocation) : Statement()
    {
        public FunctionInvocation FunctionInvocation { get; protected set; } = functionInvocation;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            FunctionInvocation.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
