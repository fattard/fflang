using System.Collections.Generic;

namespace CrossFF.ASTNodes
{
    class IfStatement(BooleanExpression condition, List<Statement> statements, ElseStatement? elseStatement) : Statement()
    {
        protected readonly List<Statement> m_statements = statements;

        public BooleanExpression Condition { get; protected set; } = condition;
        public IReadOnlyList<Statement> Statements => m_statements;
        public ElseStatement? ElseStatement { get; protected set; } = elseStatement;
    }
}
