using System.Collections.Generic;

namespace CrossFF.ASTNodes
{
    class ElseStatement(List<Statement> statements) : Statement()
    {
        protected readonly List<Statement> m_statements = statements;

        public IReadOnlyList<Statement> Statements => m_statements;
    }
}
