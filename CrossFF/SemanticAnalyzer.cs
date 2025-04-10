using CrossFF.ASTNodes;
using CrossFF.StaticAnalyzers;
using System.Collections.Generic;

namespace CrossFF
{
    class SemanticContext
    {
        public class ScopeContext(FunctionDeclaration functionContext, int scopeDepth)
        {
            readonly FunctionDeclaration m_functionContext = functionContext;
            readonly Dictionary<string, VarInfo> m_localVarDeclarations = [];
            readonly Dictionary<string, LabelInfo> m_localLabelDeclarations = [];
            readonly int m_scopeDepth = scopeDepth;

            public FunctionDeclaration FunctionContext => m_functionContext;
            public IReadOnlyDictionary<string, VarInfo> LocalVarDeclarations => m_localVarDeclarations;
            public IReadOnlyDictionary<string, LabelInfo> LocalLabelDeclarations => m_localLabelDeclarations;
            public int ScopeDepth => m_scopeDepth;

            public bool IsVariableDeclared(string name) => m_localVarDeclarations.ContainsKey(name);
            public bool IsLabelDeclared(string name) => m_localLabelDeclarations.ContainsKey(name);

            public bool TryGetVarInfo(string name, out VarInfo? info) => m_localVarDeclarations.TryGetValue(name, out info);
            public bool TryGetLabelInfo(string name, out LabelInfo? info) => m_localLabelDeclarations.TryGetValue(name, out info);

            public void DeclareVar(VarInfo varInfo) => m_localVarDeclarations.Add(varInfo.Name, varInfo);
            public void DeclareLabel(LabelInfo labelInfo) => m_localLabelDeclarations.Add(labelInfo.Name, labelInfo);
        }

        readonly Dictionary<string, TypeInfo> m_typeDeclarations = [];
        readonly Dictionary<string, FuncInfo> m_functionDeclarations = [];
        readonly Stack<ScopeContext> m_localScopes = [];

        public FunctionDeclaration? CurrentFunctionScope { get; private set; } = null;
        public IReadOnlyDictionary<string, TypeInfo> TypeDeclarations => m_typeDeclarations;
        public IReadOnlyDictionary<string, FuncInfo> FunctionDeclarations => m_functionDeclarations;
        public IReadOnlyCollection<ScopeContext> LocalScopes => m_localScopes;
        public ScopeContext? PeekScope() => (m_localScopes.Count > 0) ? m_localScopes.Peek() : null;

        public bool IsTypeDeclared(string name) => m_typeDeclarations.ContainsKey(name);
        public bool IsFunctionDeclared(string name) => m_functionDeclarations.ContainsKey(name);
        public bool IsVarDeclared(string name) => TryGetVarInfo(name, out _);
        public bool IsLabelDeclared(string name) => TryGetLabelInfo(name, out _);
        public bool TryGetTypeInfo(string name, out TypeInfo? info) => m_typeDeclarations.TryGetValue(name, out info);
        public bool TryGetFuncInfo(string name, out FuncInfo? info) => m_functionDeclarations.TryGetValue(name, out info);
        public bool TryGetVarInfo(string name, out VarInfo? info)
        {
            foreach (var scope in m_localScopes)
            {
                if (scope.TryGetVarInfo(name, out info))
                {
                    return true;
                }
            }

            info = null;
            return false;
        }
        public bool TryGetLabelInfo(string name, out LabelInfo? info)
        {
            foreach (var scope in m_localScopes)
            {
                if (scope.TryGetLabelInfo(name, out info))
                {
                    return true;
                }
            }

            info = null;
            return false;
        }

        public void PushContext() => m_localScopes.Push(new ScopeContext(CurrentFunctionScope!, m_localScopes.Count));
        public void PopContext() => m_localScopes.TryPop(out _);

        public void EnterFunctionScope(FunctionDeclaration functionDeclaration)
        {
            CurrentFunctionScope = functionDeclaration;
            PushContext();
        }

        public void LeaveFunctionScope()
        {
            PopContext();
            CurrentFunctionScope = null;
        }

        public void DeclareType(TypeInfo typeInfo) => m_typeDeclarations.Add(typeInfo.Name, typeInfo);
        public void DeclareFunction(FuncInfo funcInfo) => m_functionDeclarations.Add(funcInfo.Name, funcInfo);
    }

    class SemanticAnalyzer(CompilationUnit rootNode, ErrorReporter errorReporter) : IASTVisitor
    {
        TypeResolver? m_typeResolver = null;
        GotoLabelResolver? m_gotoLabelResolver = null;
        DeclarationAnalyzer? m_declarationAnalyzer = null;
        ExpressionAnalyzer? m_expressionAnalyzer = null;

        readonly ErrorReporter m_errorReporter = errorReporter;
        readonly CompilationUnit m_rootASTNode = rootNode;

        readonly SemanticContext m_semanticContext = new();

        void ReportSemanticErrorAtToken(string message, Token token)
        {
            m_errorReporter.Report(ErrorCategory.SemanticError, message, token.Line, token.Column);
        }

        void ReportSemanticErrorAfterToken(string message, Token token)
        {
            m_errorReporter.Report(ErrorCategory.SemanticError, message, token.Line, token.Column + token.Value.Length);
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

        void PrepareBuiltins()
        {
            m_semanticContext.DeclareType(new TypeInfo("Int"));
#if DEBUG
            m_semanticContext.DeclareType(new TypeInfo("FakeT"));
#endif

            static Identifier MakeId(string name) => new(new(TokenType.IDENTIFIER, name, 0, 0));
            static Type MakeType(string name) => new(MakeId(name));
            static Parameter MakeParam(string name, string type) => new(MakeId(name), MakeType(type));

            m_semanticContext.DeclareFunction(
                new(
                    new(MakeId("__builtin_int_add"),
                        [
                            MakeParam("a", "Int"),
                            MakeParam("b", "Int")
                        ],
                        MakeType("Int")
                    )
                ));

            m_semanticContext.DeclareFunction(
                new(
                    new(MakeId("__builtin_int_nand"),
                        [
                            MakeParam("a", "Int"),
                            MakeParam("b", "Int")
                        ],
                        MakeType("Int")
                    )
                ));

            m_semanticContext.DeclareFunction(
                new(
                    new(MakeId("__builtin_int_mem_read"),
                        [
                            MakeParam("addr", "Int")
                        ],
                        MakeType("Int")
                    )
                ));

            m_semanticContext.DeclareFunction(
                new(
                    new(MakeId("__builtin_int_mem_write"),
                        [
                            MakeParam("addr", "Int"),
                            MakeParam("data", "Int")
                        ],
                        MakeType("Int")
                    )
                ));
        }

        public void Analyze()
        {
            m_typeResolver = new TypeResolver(m_semanticContext, m_rootASTNode, m_errorReporter);
            m_gotoLabelResolver = new GotoLabelResolver(m_semanticContext, m_rootASTNode, m_errorReporter);

            m_declarationAnalyzer = new DeclarationAnalyzer(m_semanticContext, m_rootASTNode, m_errorReporter, m_typeResolver);
            m_expressionAnalyzer = new ExpressionAnalyzer(m_semanticContext, m_rootASTNode, m_errorReporter, m_typeResolver);

            PrepareBuiltins();

            // Forward Declaration Analyzer
            {
                var fwdDeclAnalyzer = new ForwardDeclarationAnalyzer(m_rootASTNode, m_errorReporter);
                fwdDeclAnalyzer.CollectDeclarations(m_semanticContext);
                fwdDeclAnalyzer.CompareAndReportFunctionDeclarations(m_semanticContext);
            }

            m_rootASTNode.Accept(this);
        }

        public void Visit(Argument arg)
        {

        }

        public void Visit(BooleanExpression boolExpr)
        {
            m_expressionAnalyzer!.Visit(boolExpr);
        }

        public void Visit(CompilationUnit unit)
        {

        }

        public void VisitEnded(CompilationUnit unit)
        {
            // Validate 'main' function
            if (m_semanticContext.TryGetFuncInfo("main", out FuncInfo? funcInfo))
            {
                if (funcInfo!.Parameters.Count == 0 && funcInfo.ReturnTypeName == "Int")
                {
                    return;
                }
            }

            ReportSemanticErrorAtToken($"Entry point is missing. Please provide a valid 'func main() -> Int' implementation.", new Token(TokenType.UNKNOWN, string.Empty, 0, 0));
        }

        public void Visit(DiscardStatement discardStmt)
        {

        }

        public void Visit(ElseStatement elseStmt)
        {
            m_semanticContext.PushContext();

            m_gotoLabelResolver!.Visit(elseStmt);
        }

        public void VisitEnded(ElseStatement elseStmt)
        {
            m_gotoLabelResolver!.VisitEnded(elseStmt);

            m_semanticContext.PopContext();
        }

        public void Visit(Expression expression)
        {

        }

        public void Visit(FunctionDeclaration funcDecl)
        {
            m_semanticContext.EnterFunctionScope(funcDecl);
        }

        public void VisitEnded(FunctionDeclaration funcDecl)
        {
            m_semanticContext.LeaveFunctionScope();
        }

        public void Visit(FunctionBody funcBody)
        {
            m_gotoLabelResolver!.Visit(funcBody);
        }

        public void VisitEnded(FunctionBody funcBody)
        {
            m_gotoLabelResolver!.VisitEnded(funcBody);
        }

        public void Visit(FunctionHeader funcHeader)
        {
            m_declarationAnalyzer!.Visit(funcHeader);
        }

        public void Visit(FunctionInvocation funcInvocation)
        {
            m_expressionAnalyzer!.Visit(funcInvocation);
        }

        public void Visit(FunctionInvocationTail funcInvocationTail)
        {

        }

        public void Visit(GotoStatement gotoStmt)
        {
            m_gotoLabelResolver!.Visit(gotoStmt);
        }

        public void Visit(Identifier identifier)
        {

        }

        public void Visit(IfStatement ifStmt)
        {
            m_semanticContext!.PushContext();

            m_gotoLabelResolver!.Visit(ifStmt);
        }

        public void VisitEnded(IfStatement ifStmt)
        {
            m_gotoLabelResolver!.VisitEnded(ifStmt);

            m_semanticContext!.PopContext();
        }

        public void Visit(LabelDeclaration labelDecl)
        {
            m_declarationAnalyzer!.Visit(labelDecl);
        }

        public void Visit(NumericLiteral numLiteral)
        {

        }

        public void Visit(Parameter param)
        {
            m_declarationAnalyzer!.Visit(param);
        }

        public void Visit(ReturnStatement returnStmt)
        {
            m_expressionAnalyzer!.Visit(returnStmt);
        }


        public void Visit(SetStatement setStmt)
        {
            m_expressionAnalyzer!.Visit(setStmt);
        }

        public void Visit(Statement statement)
        {

        }

        public void Visit(TermIdentifier termIdentifier)
        {
            m_expressionAnalyzer!.Visit(termIdentifier);
        }

        public void Visit(TermNumericLiteral termNumLiteral)
        {

        }

        public void Visit(Type type)
        {
            m_typeResolver!.Visit(type);
        }

        public void Visit(UsingDirective directive)
        {

        }

        public void Visit(VariableDeclaration varDecl)
        {
            m_declarationAnalyzer!.Visit(varDecl);
        }
    }
}
