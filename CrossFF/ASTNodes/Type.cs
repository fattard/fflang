namespace CrossFF.ASTNodes
{
    class Type(Identifier typeName) : ASTNode()
    {
        public Identifier TypeName { get; protected set; } = typeName;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            TypeName.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
