namespace CrossFF.ASTNodes
{
    class FunctionInvocation(Identifier targetFunctionName, FunctionInvocationTail functionInvocationTail) : Expression()
    {
        public Identifier TargetFunctionName { get; protected set; } = targetFunctionName;
        public FunctionInvocationTail FunctionInvocationTail { get; protected set; } = functionInvocationTail;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            TargetFunctionName.Accept(visitor);
            FunctionInvocationTail.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
