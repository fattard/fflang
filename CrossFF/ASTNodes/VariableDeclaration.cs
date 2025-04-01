namespace CrossFF.ASTNodes
{
    class VariableDeclaration(Identifier varName, Type varType) : ASTNode()
    {
        public Identifier VarName { get; protected set; } = varName;
        public Type VarType { get; protected set; } = varType;
    }
}
