namespace CrossFF.ASTNodes
{
    class FunctionInvocation(Identifier targetFunctionName, FunctionInvocationTail functionInvocationTail) : Expression()
    {
        public Identifier TargetFunctionName { get; protected set; } = targetFunctionName;
        public FunctionInvocationTail FunctionInvocationTail { get; protected set; } = functionInvocationTail;
    }
}
