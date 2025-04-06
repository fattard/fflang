namespace CrossFF.ASTNodes
{
    class GotoStatement(Identifier targetLabel) : Statement()
    {
        public Identifier TargetLabel { get; protected set; } = targetLabel;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            TargetLabel.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
