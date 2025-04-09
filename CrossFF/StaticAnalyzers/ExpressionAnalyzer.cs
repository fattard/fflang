using CrossFF.ASTNodes;
using System.Numerics;

namespace CrossFF.StaticAnalyzers
{
    class ExpressionAnalyzer(SemanticContext semanticContext, CompilationUnit rootNode, ErrorReporter errorReporter, TypeResolver typeResolver) : IASTVisitor
    {
        readonly SemanticContext m_semanticContext = semanticContext;
        readonly ErrorReporter m_errorReporter = errorReporter;
        readonly CompilationUnit m_rootASTNode = rootNode;
        readonly TypeResolver m_typeResolver = typeResolver;

        void ReportSemanticErrorAtToken(string message, Token token)
        {
            m_errorReporter.Report(ErrorCategory.SemanticError, message, token.Line, token.Column);
        }

        void ReportInternalError(string message, Token token, bool throwException = true)
        {
            m_errorReporter.Report(ErrorCategory.InternalCompilerError, message, token.Line, token.Column);
            var lastFormatedMsg = m_errorReporter.Errors[m_errorReporter.Errors.Count - 1].ToString();

            if (throwException)
            {
                throw new System.InvalidOperationException(lastFormatedMsg);
            }
        }

        public void Visit(BooleanExpression boolExpr)
        {
            switch (boolExpr.Expression)
            {
                case TermNumericLiteral termNumericLiteral:
                    {
                        var termToken = termNumericLiteral.NumericLiteral.Token;

                        if (!BigInteger.TryParse(termToken.Value, out var numericValue))
                        {
                            ReportInternalError($"Unexpected state: Invalid NumericLiteral value '{termToken.Value}'", termToken);
                            break;
                        }

                        if (numericValue > int.MaxValue)
                        {
                            ReportSemanticErrorAtToken($"Integer overflow: '{numericValue}' exceeds max allowed value {int.MaxValue}", termToken);
                        }
                    }
                    break;

                case TermIdentifier termIdentifier:
                    {
                        var termNameToken = termIdentifier.Identifier.Token;

                        // If var is unavailable, can't evaluate return
                        if (!m_semanticContext.TryGetVarInfo(termNameToken.Value, out VarInfo? termVarInfo))
                        {
                            break;
                        }

                        // If type is unavailable, can't evaluate return
                        if (!m_semanticContext.IsTypeDeclared(termVarInfo!.TypeName))
                        {
                            break;
                        }
                    }
                    break;

                case FunctionInvocation functionInvocation:
                    {
                        var funcNameToken = functionInvocation.TargetFunctionName.Token;

                        // If func is unavailable, can't evaluate return
                        if (!m_semanticContext.TryGetFuncInfo(funcNameToken.Value, out FuncInfo? calledFuncInfo))
                        {
                            break;
                        }

                        var calledReturnTypeName = calledFuncInfo!.ReturnTypeName;
                        // If type is unavailable, can't evaluate return
                        if (!m_semanticContext.IsTypeDeclared(calledReturnTypeName))
                        {
                            break;
                        }
                    }
                    break;

                default:
                    {
                        ReportInternalError($"Unexpected state: Expression is an invalid term'", new Token(TokenType.UNKNOWN, string.Empty, 0, 0));
                    }
                    break;
            }
        }

        public void Visit(FunctionInvocation funcInvocation)
        {
            var funcNameToken = funcInvocation.TargetFunctionName.Token;
            if (!m_semanticContext.TryGetFuncInfo(funcNameToken.Value, out FuncInfo? funcInfo))
            {
                ReportSemanticErrorAtToken($"Use of undeclared function '{funcNameToken.Value}'", funcNameToken);
                return;
            }

            if (funcInvocation.FunctionInvocationTail.Arguments.Count != funcInfo!.Parameters.Count)
            {
                ReportSemanticErrorAtToken($"Invalid number of arguments for function '{funcNameToken.Value}'. Function expects {funcInfo.Parameters.Count} arguments", funcNameToken);
                return;
            }

            var args = funcInvocation.FunctionInvocationTail.Arguments;
            var parameters = funcInfo.Parameters;
            for (int i = 0; i < args.Count; i++)
            {
                var arg = args[i];
                var expectedTypeName = parameters[i].ParamType.TypeName.Token.Value;

                switch (arg.Expression)
                {
                    case TermNumericLiteral termNumericLiteral:
                        {
                            var termToken = termNumericLiteral.NumericLiteral.Token;
                            if (expectedTypeName != "Int")
                            {
                                ReportSemanticErrorAtToken($"Argument {i + 1}: Cannot pass a numeric literal to type '{expectedTypeName}'", termToken);
                                break;
                            }

                            if (!BigInteger.TryParse(termToken.Value, out var numericValue))
                            {
                                ReportInternalError($"Unexpected state: Invalid NumericLiteral value '{termToken.Value}'", termToken);
                                break;
                            }

                            if (numericValue > int.MaxValue)
                            {
                                ReportSemanticErrorAtToken($"Argument {i + 1}: Integer overflow: '{numericValue}' exceeds max allowed value {int.MaxValue}", termToken);
                            }
                        }
                        break;

                    case TermIdentifier termIdentifier:
                        {
                            var termNameToken = termIdentifier.Identifier.Token;

                            // If var is unavailable, can't evaluate argument passing
                            if (!m_semanticContext.TryGetVarInfo(termNameToken.Value, out VarInfo? termVarInfo))
                            {
                                break;
                            }

                            // If type is unavailable, can't evaluate argument passing
                            if (!m_semanticContext.IsTypeDeclared(termVarInfo!.TypeName))
                            {
                                break;
                            }

                            //TODO: improve realiability as type system is implemented
                            if (!m_typeResolver!.TypesAreAssignable(expectedTypeName, termVarInfo.TypeName))
                            {
                                ReportSemanticErrorAtToken($"Argument {i + 1}: Cannot pass type '{termVarInfo.TypeName}' to '{expectedTypeName}'", termNameToken);
                            }
                        }
                        break;

                    case FunctionInvocation functionInvocation:
                        {
                            var termFuncNameToken = functionInvocation.TargetFunctionName.Token;

                            // If func is unavailable, can't evaluate argument passing
                            if (!m_semanticContext.TryGetFuncInfo(termFuncNameToken.Value, out FuncInfo? calledFuncInfo))
                            {
                                break;
                            }

                            var returnTypeName = calledFuncInfo!.ReturnTypeName;
                            // If type is unavailable, can't evaluate argument passing
                            if (!m_semanticContext.IsTypeDeclared(returnTypeName))
                            {
                                break;
                            }

                            //TODO: improve realiability as type system is implemented
                            if (!m_typeResolver!.TypesAreAssignable(expectedTypeName, returnTypeName))
                            {
                                ReportSemanticErrorAtToken($"Argument {i + 1}: Cannot pass type '{returnTypeName}' to '{expectedTypeName}'", termFuncNameToken);
                            }
                        }
                        break;

                    default:
                        {
                            ReportInternalError($"Unexpected state: Expression is an invalid term'", new Token(TokenType.UNKNOWN, string.Empty, 0, 0));
                        }
                        break;
                }
            }
        }

        public void Visit(ReturnStatement returnStmt)
        {
            var returnTypeName = m_semanticContext.CurrentFunctionScope!.FunctionHeader.ReturnType.TypeName.Token.Value;

            // If type is unavailable, can't evaluate assignment
            if (!m_semanticContext.IsTypeDeclared(returnTypeName))
            {
                return;
            }

            switch (returnStmt.Expression)
            {
                case TermNumericLiteral termNumericLiteral:
                    {
                        var termToken = termNumericLiteral.NumericLiteral.Token;
                        if (returnTypeName != "Int")
                        {
                            ReportSemanticErrorAtToken($"Cannot return a numeric literal from a return type '{returnTypeName}'", termToken);
                            break;
                        }

                        if (!BigInteger.TryParse(termToken.Value, out var numericValue))
                        {
                            ReportInternalError($"Unexpected state: Invalid NumericLiteral value '{termToken.Value}'", termToken);
                            break;
                        }

                        if (numericValue > int.MaxValue)
                        {
                            ReportSemanticErrorAtToken($"Integer overflow: '{numericValue}' exceeds max allowed value {int.MaxValue}", termToken);
                        }
                    }
                    break;

                case TermIdentifier termIdentifier:
                    {
                        var termNameToken = termIdentifier.Identifier.Token;

                        // If var is unavailable, can't evaluate return
                        if (!m_semanticContext.TryGetVarInfo(termNameToken.Value, out VarInfo? termVarInfo))
                        {
                            break;
                        }

                        // If type is unavailable, can't evaluate return
                        if (!m_semanticContext.IsTypeDeclared(termVarInfo!.TypeName))
                        {
                            break;
                        }

                        //TODO: improve realiability as type system is implemented
                        if (!m_typeResolver!.TypesAreAssignable(returnTypeName, termVarInfo.TypeName))
                        {
                            ReportSemanticErrorAtToken($"Incompatible returning type '{termVarInfo.TypeName}'. Expected '{returnTypeName}'", termNameToken);
                        }
                    }
                    break;

                case FunctionInvocation functionInvocation:
                    {
                        var funcNameToken = functionInvocation.TargetFunctionName.Token;

                        // If func is unavailable, can't evaluate return
                        if (!m_semanticContext.TryGetFuncInfo(funcNameToken.Value, out FuncInfo? calledFuncInfo))
                        {
                            break;
                        }

                        var calledReturnTypeName = calledFuncInfo!.ReturnTypeName;
                        // If type is unavailable, can't evaluate return
                        if (!m_semanticContext.IsTypeDeclared(calledReturnTypeName))
                        {
                            break;
                        }

                        //TODO: improve realiability as type system is implemented
                        if (!m_typeResolver!.TypesAreAssignable(returnTypeName, calledReturnTypeName))
                        {
                            ReportSemanticErrorAtToken($"Incompatible returning type '{calledReturnTypeName}'. Expected '{returnTypeName}'", funcNameToken);
                        }
                    }
                    break;

                default:
                    {
                        ReportInternalError($"Unexpected state: Expression is an invalid term'", new Token(TokenType.UNKNOWN, string.Empty, 0, 0));
                    }
                    break;
            }
        }

        public void Visit(SetStatement setStmt)
        {
            var targetVarToken = setStmt.TargetVarName.Token;

            // If var is unavailable, can't evaluate assignment
            if (!m_semanticContext.TryGetVarInfo(targetVarToken.Value, out VarInfo? varInfo))
            {
                return;
            }

            // If type is unavailable, can't evaluate assignment
            if (!m_semanticContext.IsTypeDeclared(varInfo!.TypeName))
            {
                return;
            }

            switch (setStmt.AssignmentExpression)
            {
                case TermNumericLiteral termNumericLiteral:
                    {
                        var termToken = termNumericLiteral.NumericLiteral.Token;
                        if (varInfo.TypeName != "Int")
                        {
                            ReportSemanticErrorAtToken($"Cannot assign a numeric literal to '{varInfo.Name}' of type '{varInfo.TypeName}'", termToken);
                            break;
                        }

                        if (!BigInteger.TryParse(termToken.Value, out var numericValue))
                        {
                            ReportInternalError($"Unexpected state: Invalid NumericLiteral value '{termToken.Value}'", termToken);
                            break;
                        }

                        if (numericValue > int.MaxValue)
                        {
                            ReportSemanticErrorAtToken($"Integer overflow: '{numericValue}' exceeds max allowed value {int.MaxValue}", termToken);
                        }
                    }
                    break;

                case TermIdentifier termIdentifier:
                    {
                        var termNameToken = termIdentifier.Identifier.Token;

                        // If var is unavailable, can't evaluate assignment
                        if (!m_semanticContext.TryGetVarInfo(termNameToken.Value, out VarInfo? termVarInfo))
                        {
                            break;
                        }

                        // If type is unavailable, can't evaluate assignment
                        if (!m_semanticContext.IsTypeDeclared(termVarInfo!.TypeName))
                        {
                            break;
                        }

                        //TODO: improve realiability as type system is implemented
                        if (!m_typeResolver!.TypesAreAssignable(varInfo.TypeName, termVarInfo.TypeName))
                        {
                            ReportSemanticErrorAtToken($"Cannot assign type '{termVarInfo.TypeName}' to '{varInfo.TypeName}'", termNameToken);
                        }
                    }
                    break;

                case FunctionInvocation functionInvocation:
                    {
                        var funcNameToken = functionInvocation.TargetFunctionName.Token;

                        // If func is unavailable, can't evaluate assignment
                        if (!m_semanticContext.TryGetFuncInfo(funcNameToken.Value, out FuncInfo? calledFuncInfo))
                        {
                            break;
                        }

                        var returnTypeName = calledFuncInfo!.ReturnTypeName;
                        // If type is unavailable, can't evaluate assignment
                        if (!m_semanticContext.IsTypeDeclared(returnTypeName))
                        {
                            break;
                        }

                        //TODO: improve realiability as type system is implemented
                        if (!m_typeResolver!.TypesAreAssignable(varInfo.TypeName, returnTypeName))
                        {
                            ReportSemanticErrorAtToken($"Cannot assign type '{returnTypeName}' to '{varInfo.TypeName}'", funcNameToken);
                        }
                    }
                    break;

                default:
                    {
                        ReportInternalError($"Unexpected state: Expression is an invalid term'", targetVarToken);
                    }
                    break;
            }
        }

        public void Visit(TermIdentifier termIdentifier)
        {
            var termNameToken = termIdentifier.Identifier.Token;
            if (!m_semanticContext.IsVarDeclared(termNameToken.Value))
            {
                ReportSemanticErrorAtToken($"Use of undeclared variable '{termNameToken.Value}' in the current context", termNameToken);
            }
        }
    }
}
