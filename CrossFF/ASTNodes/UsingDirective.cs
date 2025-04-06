namespace CrossFF.ASTNodes
{
    class UsingDirective(FunctionHeader functionHeader) : ASTNode()
    {
        public FunctionHeader FunctionHeader { get; protected set; } = functionHeader;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            FunctionHeader.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
