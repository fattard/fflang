namespace CrossFF.ASTNodes
{
    class SetStatement(Identifier targetVarName, Expression assignmentExpression) : Statement()
    {
        public Identifier TargetVarName { get; protected set; } = targetVarName;
        public Expression AssignmentExpression { get; protected set; } = assignmentExpression;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            TargetVarName.Accept(visitor);
            AssignmentExpression.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
