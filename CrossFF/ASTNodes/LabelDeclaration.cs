namespace CrossFF.ASTNodes
{
    class LabelDeclaration(Identifier labelName) : Statement()
    {
        public Identifier LabelName { get; protected set; } = labelName;
    }
}
