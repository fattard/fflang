namespace CrossFF.ASTNodes
{
    class TermNumericLiteral(NumericLiteral numericLiteral) : Expression()
    {
        public NumericLiteral NumericLiteral { get; protected set; } = numericLiteral;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            NumericLiteral.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
