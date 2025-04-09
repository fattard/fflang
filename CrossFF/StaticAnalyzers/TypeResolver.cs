using CrossFF.ASTNodes;

namespace CrossFF.StaticAnalyzers
{
    class TypeResolver(SemanticContext semanticContext, CompilationUnit rootNode, ErrorReporter errorReporter) : IASTVisitor
    {
        readonly SemanticContext m_semanticContext = semanticContext;
        readonly ErrorReporter m_errorReporter = errorReporter;
        readonly CompilationUnit m_rootASTNode = rootNode;

        void ReportSemanticErrorAtToken(string message, Token token)
        {
            m_errorReporter.Report(ErrorCategory.SemanticError, message, token.Line, token.Column);
        }

        void ReportInternalError(string message, Token token, bool throwException = true)
        {
            m_errorReporter.Report(ErrorCategory.InternalCompilerError, message, token.Line, token.Column);
            var lastFormatedMsg = m_errorReporter.Errors[m_errorReporter.Errors.Count - 1].ToString();

            if (throwException)
            {
                throw new System.InvalidOperationException(lastFormatedMsg);
            }
        }

        public bool TypesAreAssignable(Type typeDest, Type typeSource)
        {
            if (m_semanticContext.TryGetTypeInfo(typeDest.TypeName.Token.Value, out TypeInfo? destTypeInfo))
            {
                if (m_semanticContext.TryGetTypeInfo(typeSource.TypeName.Token.Value, out TypeInfo? srcTypeInfo))
                {
                    // TODO: improve check
                    return destTypeInfo == srcTypeInfo;
                }
            }

            return false;
        }

        public bool TypesAreAssignable(string typeDest, string typeSource)
        {
            if (m_semanticContext.TryGetTypeInfo(typeDest, out TypeInfo? destTypeInfo))
            {
                if (m_semanticContext.TryGetTypeInfo(typeSource, out TypeInfo? srcTypeInfo))
                {
                    // TODO: improve check
                    return destTypeInfo == srcTypeInfo;
                }
            }

            return false;
        }

        public void Visit(Type type)
        {
            var typeNameToken = type.TypeName.Token;
            if (!m_semanticContext.IsTypeDeclared(typeNameToken.Value))
            {
                var hint = string.Equals(typeNameToken.Value, "Int", System.StringComparison.OrdinalIgnoreCase) ?
                    " Did you mean 'Int'?" : string.Empty;

                ReportSemanticErrorAtToken($"Undefined type name '{typeNameToken.Value}'.{hint}", typeNameToken);
            }
        }
    }
}
