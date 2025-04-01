namespace CrossFF.ASTNodes
{
    class TermNumericLiteral(NumericLiteral numericLiteral) : Expression()
    {
        public NumericLiteral NumericLiteral { get; protected set; } = numericLiteral;
    }
}
