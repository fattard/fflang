using System.Collections.Generic;

namespace CrossFF.ASTNodes
{
    class IfStatement(BooleanExpression condition, List<Statement> statements, ElseStatement? elseStatement) : Statement()
    {
        protected readonly List<Statement> m_statements = statements;

        public BooleanExpression Condition { get; protected set; } = condition;
        public IReadOnlyList<Statement> Statements => m_statements;
        public ElseStatement? ElseStatement { get; protected set; } = elseStatement;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            Condition.Accept(visitor);

            foreach (var statement in Statements)
            {
                statement.Accept(visitor);
            }

            visitor.VisitEnded(this);

            // Separated scope
            ElseStatement?.Accept(visitor);
        }
    }
}
