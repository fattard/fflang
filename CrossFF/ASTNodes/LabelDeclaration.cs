namespace CrossFF.ASTNodes
{
    class LabelDeclaration(Identifier labelName) : Statement()
    {
        public Identifier LabelName { get; protected set; } = labelName;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            LabelName.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
