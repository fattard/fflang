namespace CrossFF.ASTNodes
{
    class Parameter(Identifier paramName, Type paramType) : ASTNode()
    {
        public Identifier ParamName { get; protected set; } = paramName;
        public Type ParamType { get; protected set; } = paramType;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            ParamName.Accept(visitor);
            ParamType.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
