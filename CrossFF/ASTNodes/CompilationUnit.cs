using System.Collections.Generic;

namespace CrossFF.ASTNodes
{
    class CompilationUnit(string fileName, string fileFullPath, List<UsingDirective> usingDirectives, List<FunctionDeclaration> functionDeclarations) : ASTNode()
    {
        protected readonly List<UsingDirective> m_usingDirectives = usingDirectives;
        protected readonly List<FunctionDeclaration> m_functionDeclarations = functionDeclarations;

        public string FileName { get; protected set; } = fileName;
        public string FileFullPath { get; protected set; } = fileFullPath;
        public IReadOnlyList<UsingDirective> UsingDirectives => m_usingDirectives;
        public IReadOnlyList<FunctionDeclaration> FunctionDeclarations => m_functionDeclarations;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            foreach (var directive in UsingDirectives)
            {
                directive.Accept(visitor);
            }

            foreach (var functionDeclaration in FunctionDeclarations)
            {
                functionDeclaration.Accept(visitor);
            }

            visitor.VisitEnded(this);
        }
    }
}
