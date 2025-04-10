using CrossFF.ASTNodes;
using System.Collections.Generic;


namespace CrossFF.StaticAnalyzers
{
    class ForwardDeclarationAnalyzer(CompilationUnit rootNode, ErrorReporter errorReporter) : IASTVisitor
    {
        readonly Dictionary<string, FuncInfo> m_functionForwardDeclarations = [];

        readonly ErrorReporter m_errorReporter = errorReporter;
        readonly CompilationUnit m_rootASTNode = rootNode;

        bool m_isAtUsingDirective = false;

        SemanticContext? m_semanticContext = null;

        bool TryGetFuncInfo(string name, out FuncInfo? info) => m_semanticContext!.TryGetFuncInfo(name, out info);
        bool TryGetForwardFuncInfo(string name, out FuncInfo? info) => m_functionForwardDeclarations.TryGetValue(name, out info);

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

        public void CollectDeclarations(SemanticContext semanticContext)
        {
            m_semanticContext = semanticContext;
            m_functionForwardDeclarations.Clear();

            foreach (var directive in m_rootASTNode.UsingDirectives)
            {
                m_isAtUsingDirective = true;
                directive.FunctionHeader.Accept(this);
            }

            foreach (var funcDecl in m_rootASTNode.FunctionDeclarations)
            {
                m_isAtUsingDirective = false;
                funcDecl.FunctionHeader.Accept(this);
            }
        }

        public void CompareAndReportFunctionDeclarations(SemanticContext semanticContext)
        {
            m_semanticContext = semanticContext;

            foreach (var funcDecl in m_semanticContext.FunctionDeclarations.Values)
            {
                var funcToken = funcDecl.FunctionHeader.FunctionName.Token;
                if (TryGetForwardFuncInfo(funcDecl.Name, out FuncInfo? fwdFuncDecl))
                {
                    if (fwdFuncDecl!.Parameters.Count != funcDecl.Parameters.Count)
                    {
                        var fwdFuncToken = fwdFuncDecl.FunctionHeader.FunctionName.Token;
                        ReportSemanticErrorAtToken($"Declaration mismatch for function '{funcToken.Value}'. It declares {funcDecl.Parameters.Count} parameters, but was forward declared as having {fwdFuncDecl.Parameters.Count} at line {fwdFuncToken.Line}:{fwdFuncToken.Column}", funcToken);
                    }
                    else
                    {
                        for (int i = 0; i < funcDecl.Parameters.Count; ++i)
                        {
                            CompareAndReportParamTypes(funcToken, funcDecl.Parameters[i], fwdFuncDecl.Parameters[i], i);
                        }
                    }

                    if (funcDecl.ReturnTypeName != fwdFuncDecl.ReturnTypeName)
                    {
                        var fwdFuncReturnTypeToken = fwdFuncDecl.FunctionHeader.ReturnType.TypeName.Token;
                        ReportSemanticErrorAtToken($"Declaration mismatch for function '{funcToken.Value}'. Return is declared with type '{funcDecl.ReturnTypeName}', but it was forward declared as having type '{fwdFuncDecl.ReturnTypeName}' at line {fwdFuncReturnTypeToken.Line}:{fwdFuncReturnTypeToken.Column}", funcDecl.FunctionHeader.ReturnType.TypeName.Token);
                    }
                }
            }
        }

        void CompareAndReportParamTypes(Token funcToken, Parameter declParam, Parameter fwDeclParam, int paramIdx)
        {
            if (declParam.ParamType.TypeName.Token.Value != fwDeclParam.ParamType.TypeName.Token.Value)
            {
                //var pName = declParam.ParamName.Token.Value;
                var pType = declParam.ParamType.TypeName.Token.Value;
                var pToken = declParam.ParamType.TypeName.Token;
                //var fwName = fwDeclParam.ParamName.Token.Value;
                var fwType = fwDeclParam.ParamType.TypeName.Token.Value;
                var fwToken = fwDeclParam.ParamType.TypeName.Token;
                ReportSemanticErrorAtToken($"Declaration mismatch for function '{funcToken.Value}'. Parameter {paramIdx + 1} is declared with type '{pType}', but it was forward declared as having type '{fwType}' at line {fwToken.Line}:{fwToken.Column}", pToken);
            }
        }

        public void Visit(FunctionHeader funcHeader)
        {
            var funcNameToken = funcHeader.FunctionName.Token;

            // Forward declarations
            if (m_isAtUsingDirective)
            {
                if (TryGetForwardFuncInfo(funcNameToken.Value, out FuncInfo? forwardFuncInfo))
                {
                    var fwdFuncToken = forwardFuncInfo!.FunctionHeader.FunctionName.Token;
                    ReportSemanticErrorAtToken($"Duplicate using directive for 'func {funcNameToken.Value}'. First definition at line {fwdFuncToken.Line}:{fwdFuncToken.Column}", funcNameToken);
                    return;
                }

                m_functionForwardDeclarations.Add(funcNameToken.Value, new(funcHeader));
                return;
            }

            // Full declarations
            if (TryGetFuncInfo(funcNameToken.Value, out FuncInfo? funcInfo))
            {
                var funcInfoToken = funcInfo!.FunctionHeader.FunctionName.Token;
                ReportSemanticErrorAtToken($"Duplicate definition for function '{funcNameToken.Value}'. First definition at line {funcInfoToken.Line}:{funcInfoToken.Column}", funcNameToken);
                return;
            }

            m_semanticContext!.DeclareFunction(new(funcHeader));
        }
    }
}
