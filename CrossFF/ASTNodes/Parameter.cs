namespace CrossFF.ASTNodes
{
    class Parameter(Identifier paramName, Type paramType) : ASTNode()
    {
        public Identifier ParamName { get; protected set; } = paramName;
        public Type ParamType { get; protected set; } = paramType;
    }
}
