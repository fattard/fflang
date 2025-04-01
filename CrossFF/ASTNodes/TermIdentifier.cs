namespace CrossFF.ASTNodes
{
    class TermIdentifier(Identifier identifier) : Expression()
    {
        public Identifier Identifier { get; protected set; } = identifier;
    }
}
