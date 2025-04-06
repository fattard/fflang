namespace CrossFF.ASTNodes
{
    abstract class Statement() : ASTNode()
    {
        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            visitor.VisitEnded(this);
        }
    }
}
