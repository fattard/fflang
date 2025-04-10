using CrossFF.ASTNodes;
using System.Diagnostics;

namespace CrossFF.StaticAnalyzers
{
    class DeclarationAnalyzer(SemanticContext semanticContext, CompilationUnit rootNode, ErrorReporter errorReporter, TypeResolver typeResolver) : IASTVisitor
    {
        readonly SemanticContext m_semanticContext = semanticContext;
        readonly ErrorReporter m_errorReporter = errorReporter;
        readonly CompilationUnit m_rootASTNode = rootNode;
        readonly TypeResolver m_typeResolver = typeResolver;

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

        public void Visit(FunctionHeader funcHeader)
        {
            // Don't do anything during 'using' directive
            if (m_semanticContext.CurrentFunctionScope is null)
            {
                return;
            }

            Debug.Assert(m_semanticContext.IsFunctionDeclared(funcHeader.FunctionName.Token.Value));
        }

        public void Visit(LabelDeclaration labelDecl)
        {
            var labelToken = labelDecl.LabelName.Token;
            if (m_semanticContext.TryGetLabelInfo(labelToken.Value, out LabelInfo? tmpLabelInfo))
            {
                var tmpLabelInfoToken = tmpLabelInfo!.Identifier.Token;
                ReportSemanticErrorAtToken($"Duplicate definition for '{labelToken.Value}'. First definition at line {tmpLabelInfoToken.Line}:{tmpLabelInfoToken.Column}", labelToken);
                return;
            }

            m_semanticContext.PeekScope()!.DeclareLabel(new(labelDecl.LabelName, LabelInfo.LabelKind.Standard, m_semanticContext.PeekScope()!.ScopeDepth));
        }

        public void Visit(Parameter param)
        {
            // Don't do anything during 'using' directive
            if (m_semanticContext.CurrentFunctionScope is null)
            {
                return;
            }

            var paramNameToken = param.ParamName.Token;
            if (m_semanticContext.TryGetVarInfo(paramNameToken.Value, out VarInfo? tmpVarInfo))
            {
                var tmpVarInfoToken = tmpVarInfo!.Identifier.Token;
                ReportSemanticErrorAtToken($"Duplicate definition for '{paramNameToken.Value}'. First definition at line {tmpVarInfoToken.Line}:{tmpVarInfoToken.Column}", paramNameToken);
                return;
            }

            m_semanticContext.PeekScope()!.DeclareVar(new(param.ParamName, VarInfo.VarKind.ArgumentVariable, param.ParamType.TypeName.Token.Value, m_semanticContext.PeekScope()!.ScopeDepth));
        }

        public void Visit(VariableDeclaration varDecl)
        {
            var varNameToken = varDecl.VarName.Token;
            if (m_semanticContext.TryGetVarInfo(varNameToken.Value, out VarInfo? tmpVarInfo))
            {
                var tmpVarInfoToken = tmpVarInfo!.Identifier.Token;
                ReportSemanticErrorAtToken($"Duplicate definition for '{varNameToken.Value}'. First definition at line {tmpVarInfoToken.Line}:{tmpVarInfoToken.Column}", varNameToken);
                return;
            }

            m_semanticContext.PeekScope()!.DeclareVar(new(varDecl.VarName, VarInfo.VarKind.LocalVariable, varDecl.VarType.TypeName.Token.Value, m_semanticContext.PeekScope()!.ScopeDepth));
        }
    }
}
