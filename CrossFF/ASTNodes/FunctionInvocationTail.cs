using System.Collections.Generic;

namespace CrossFF.ASTNodes
{
    class FunctionInvocationTail(List<Argument> arguments) : ASTNode()
    {
        protected readonly List<Argument> m_arguments = arguments;

        public IReadOnlyList<Argument> Arguments => m_arguments;
    }
}
