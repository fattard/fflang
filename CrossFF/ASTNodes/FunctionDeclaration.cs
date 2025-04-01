namespace CrossFF.ASTNodes
{
    class FunctionDeclaration(FunctionHeader functionHeader, FunctionBody functionBody) : ASTNode()
    {
        public FunctionHeader FunctionHeader { get; protected set; } = functionHeader;
        public FunctionBody FunctionBody { get; protected set; } = functionBody;
    }
}
