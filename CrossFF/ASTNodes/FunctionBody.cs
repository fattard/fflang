using System.Collections.Generic;

namespace CrossFF.ASTNodes
{
    class FunctionBody(List<VariableDeclaration> localVariableDeclarations, List<Statement> statements, ReturnStatement finalReturnStatement) : ASTNode()
    {
        protected readonly List<VariableDeclaration> m_localVarDecls = localVariableDeclarations;
        protected readonly List<Statement> m_statements = statements;

        public IReadOnlyList<VariableDeclaration> LocalVariableDeclarations => m_localVarDecls;
        public IReadOnlyList<Statement> Statements => m_statements;
        public ReturnStatement FinalReturnStatement { get; protected set; } = finalReturnStatement;
    }
}
