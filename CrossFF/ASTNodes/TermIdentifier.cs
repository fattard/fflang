namespace CrossFF.ASTNodes
{
    class TermIdentifier(Identifier identifier) : Expression()
    {
        public Identifier Identifier { get; protected set; } = identifier;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            Identifier.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
