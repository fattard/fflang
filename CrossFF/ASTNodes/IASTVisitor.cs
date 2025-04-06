namespace CrossFF.ASTNodes
{
    interface IASTVisitor
    {
        void Visit(Argument arg) { }
        void VisitEnded(Argument arg) { }
        void Visit(BooleanExpression boolExpr) { }
        void VisitEnded(BooleanExpression boolExpr) { }
        void Visit(CompilationUnit unit) { }
        void VisitEnded(CompilationUnit unit) { }
        void Visit(DiscardStatement discardStmt) { }
        void VisitEnded(DiscardStatement discardStmt) { }
        void Visit(ElseStatement elseStmt) { }
        void VisitEnded(ElseStatement elseStmt) { }
        void Visit(Expression expression) { }
        void VisitEnded(Expression expression) { }
        void Visit(FunctionDeclaration funcDecl) { }
        void VisitEnded(FunctionDeclaration funcDecl) { }
        void Visit(FunctionBody funcBody) { }
        void VisitEnded(FunctionBody funcBody) { }
        void Visit(FunctionHeader funcHeader) { }
        void VisitEnded(FunctionHeader funcHeader) { }
        void Visit(FunctionInvocation funcInvocation) { }
        void VisitEnded(FunctionInvocation funcInvocation) { }
        void Visit(FunctionInvocationTail funcInvocationTail) { }
        void VisitEnded(FunctionInvocationTail funcInvocationTail) { }
        void Visit(GotoStatement gotoStmt) { }
        void VisitEnded(GotoStatement gotoStmt) { }
        void Visit(Identifier identifier) { }
        void VisitEnded(Identifier identifier) { }
        void Visit(IfStatement ifStmt) { }
        void VisitEnded(IfStatement ifStmt) { }
        void Visit(LabelDeclaration labelDecl) { }
        void VisitEnded(LabelDeclaration labelDecl) { }
        void Visit(NumericLiteral numLiteral) { }
        void VisitEnded(NumericLiteral numLiteral) { }
        void Visit(Parameter param) { }
        void VisitEnded(Parameter param) { }
        void Visit(ReturnStatement returnStmt) { }
        void VisitEnded(ReturnStatement returnStmt) { }
        void Visit(SetStatement setStmt) { }
        void VisitEnded(SetStatement setStmt) { }
        void Visit(Statement statement) { }
        void VisitEnded(Statement statement) { }
        void Visit(TermIdentifier termIdentifier) { }
        void VisitEnded(TermIdentifier termIdentifier) { }
        void Visit(TermNumericLiteral termNumLiteral) { }
        void VisitEnded(TermNumericLiteral termNumLiteral) { }
        void Visit(Type type) { }
        void VisitEnded(Type type) { }
        void Visit(UsingDirective directive) { }
        void VisitEnded(UsingDirective directive) { }
        void Visit(VariableDeclaration varDecl) { }
        void VisitEnded(VariableDeclaration varDecl) { }
    }
}
