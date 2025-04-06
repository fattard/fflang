namespace CrossFF.ASTNodes
{
    class VariableDeclaration(Identifier varName, Type varType) : ASTNode()
    {
        public Identifier VarName { get; protected set; } = varName;
        public Type VarType { get; protected set; } = varType;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            VarName.Accept(visitor);
            VarType.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
