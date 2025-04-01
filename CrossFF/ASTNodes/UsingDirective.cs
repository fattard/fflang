namespace CrossFF.ASTNodes
{
    class UsingDirective(FunctionHeader functionHeader) : ASTNode()
    {
        public FunctionHeader FunctionHeader { get; protected set; } = functionHeader;
    }
}
