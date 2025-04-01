namespace CrossFF.ASTNodes
{
    class SetStatement(Identifier targetVarName, Expression assignmentExpression) : Statement()
    {
        public Identifier TargetVarName { get; protected set; } = targetVarName;
        public Expression AssignmentExpression { get; protected set; } = assignmentExpression;
    }
}
