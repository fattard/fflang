namespace CrossFF.ASTNodes
{
    abstract class ASTNode
    {
        public ASTNode? Parent { get; set; }
        public abstract void Accept(IASTVisitor visitor);
    }
}
