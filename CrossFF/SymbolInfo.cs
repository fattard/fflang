using CrossFF.ASTNodes;
using System.Collections.Generic;

namespace CrossFF
{
    record FuncInfo(FunctionHeader FunctionHeader)
    {
        public string Name => FunctionHeader.FunctionName.Token.Value;
        public IReadOnlyList<Parameter> Parameters => FunctionHeader.Parameters;
        public string ReturnTypeName => FunctionHeader.ReturnType.TypeName.Token.Value;
    }

    record VarInfo(Identifier Identifier, VarInfo.VarKind Kind, string TypeName, int ScopeDepth)
    {
        public enum VarKind
        {
            LocalVariable,
            ArgumentVariable
        }

        public string Name => Identifier.Token.Value;
    }

    record TypeInfo(string Name)
    {
        //TODO - expand later
    }

    record LabelInfo(Identifier Identifier, LabelInfo.LabelKind Kind, int ScopeDepth)
    {
        public enum LabelKind
        {
            Standard,
            Loop
        }

        public string Name => Identifier.Token.Value;
    }
}
