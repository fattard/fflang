namespace CrossFF.ASTNodes
{
    abstract class Expression() : ASTNode()
    {
        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            visitor.VisitEnded(this);
        }
    }
}
