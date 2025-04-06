using System.Collections.Generic;

namespace CrossFF.ASTNodes
{
    class FunctionInvocationTail(List<Argument> arguments) : ASTNode()
    {
        protected readonly List<Argument> m_arguments = arguments;

        public IReadOnlyList<Argument> Arguments => m_arguments;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            foreach (var argument in Arguments)
            {
                argument.Accept(visitor);
            }

            visitor.VisitEnded(this);
        }
    }
}
