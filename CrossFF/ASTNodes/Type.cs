namespace CrossFF.ASTNodes
{
    class Type(Identifier typeName) : ASTNode()
    {
        public Identifier TypeName { get; protected set; } = typeName;
    }
}
