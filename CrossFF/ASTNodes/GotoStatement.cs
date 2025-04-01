namespace CrossFF.ASTNodes
{
    class GotoStatement(Identifier targetLabel) : Statement()
    {
        public Identifier TargetLabel { get; protected set; } = targetLabel;
    }
}
