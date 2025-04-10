using CrossFF.ASTNodes;
using System.Collections.Generic;
using System.Diagnostics;

namespace CrossFF.StaticAnalyzers
{
    class GotoLabelResolver(SemanticContext semanticContext, CompilationUnit rootNode, ErrorReporter errorReporter) : IASTVisitor
    {
        record GotoInfo(GotoStatement Node, int ScopeDepth);

        readonly SemanticContext m_semanticContext = semanticContext;
        readonly ErrorReporter m_errorReporter = errorReporter;
        readonly CompilationUnit m_rootASTNode = rootNode;

        readonly Stack<List<GotoInfo>> m_pendingGotoInfos = [];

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

        void ResolvePending()
        {
            foreach (var gotoInfo in m_pendingGotoInfos.Pop())
            {
                var destLabelToken = gotoInfo.Node.TargetLabel.Token;
                if (!m_semanticContext.IsLabelDeclared(destLabelToken.Value))
                {
                    // Move unresolved to outer scope, must be a forward goto
                    if (m_pendingGotoInfos.Count > 0)
                    {
                        m_pendingGotoInfos.Peek().Add(gotoInfo);
                    }
                    else
                    {
                        ReportSemanticErrorAtToken($"Use of undeclared label '{destLabelToken.Value}' in the current context", destLabelToken);
                    }
                }
            }
        }

        public void Visit(ElseStatement elseStmt)
        {
            m_pendingGotoInfos.Push([]);
        }

        public void VisitEnded(ElseStatement elseStmt)
        {
            ResolvePending();
        }

        public void Visit(FunctionBody funcBody)
        {
            Debug.Assert(m_pendingGotoInfos.Count == 0);
            m_pendingGotoInfos.Push([]);
        }

        public void VisitEnded(FunctionBody funcBody)
        {
            ResolvePending();
        }

        public void Visit(IfStatement ifStmt)
        {
            m_pendingGotoInfos.Push([]);
        }

        public void VisitEnded(IfStatement ifStmt)
        {
            ResolvePending();
        }

        public void Visit(GotoStatement gotoStmt)
        {
            m_pendingGotoInfos.Peek().Add(new(gotoStmt, m_semanticContext.PeekScope()!.ScopeDepth));
        }
    }
}
