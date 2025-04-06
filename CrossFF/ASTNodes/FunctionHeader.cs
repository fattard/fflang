using System.Collections.Generic;

namespace CrossFF.ASTNodes
{
    class FunctionHeader(Identifier functionName, List<Parameter> parameters, Type returnType) : ASTNode()
    {
        protected readonly List<Parameter> m_parameters = parameters;

        public Identifier FunctionName { get; protected set; } = functionName;
        public IReadOnlyList<Parameter> Parameters => m_parameters;
        public Type ReturnType { get; protected set; } = returnType;

        public override void Accept(IASTVisitor visitor)
        {
            visitor.Visit(this);

            FunctionName.Accept(visitor);

            foreach (Parameter parameter in Parameters)
            {
                parameter.Accept(visitor);
            }

            ReturnType.Accept(visitor);

            visitor.VisitEnded(this);
        }
    }
}
