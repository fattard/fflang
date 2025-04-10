using CrossFF.ASTNodes;
using System.Collections.Generic;

namespace CrossFF
{
    class Parser(TokenStream aTokenStream, ErrorReporter errorReporter)
    {
        readonly List<Token> m_acceptedTokens = [];
        Token m_lastAcceptedToken = new(TokenType.UNKNOWN, string.Empty, 1, 0);

        readonly TokenStream m_tokenStream = aTokenStream;
        readonly ErrorReporter m_errorReporter = errorReporter;

        public IReadOnlyList<Token> AcceptedTokens => m_acceptedTokens;

        bool MatchToken(TokenType tokenType) => CurToken.Type == tokenType;

        Token CurToken => m_tokenStream.Peek();

        Token LastAcceptedToken => m_lastAcceptedToken;

        bool HasMoreTokens => m_tokenStream.HasMoreTokens;

        void AcceptToken() => m_acceptedTokens.Add(CurToken);

        Token AcceptTokenAndAdvance()
        {
            m_acceptedTokens.Add(CurToken);
            m_lastAcceptedToken = CurToken;
            return m_tokenStream.Advance();
        }

        bool SkipUntil(HashSet<TokenType> expectedTokens)
        {
            while (m_tokenStream.HasMoreTokens)
            {
                if (expectedTokens.Contains(CurToken.Type))
                {
                    return true;
                }
                m_tokenStream.Advance();
            }

            // Reached last token
            return false;
        }

        bool AttemptSyncRecover(HashSet<TokenType> expectedTokens)
        {
            var curPos = m_tokenStream.Position;
            while (m_tokenStream.HasMoreTokens)
            {
                if (expectedTokens.Contains(CurToken.Type))
                {
                    return true;
                }
                m_tokenStream.Advance();
            }

            // Reached last token, restore original position
            m_tokenStream.Position = curPos;
            return false;
        }

        void ReportSyntaxErrorAtToken(string message, Token token)
        {
            m_errorReporter.Report(ErrorCategory.SyntaxError, message, token.Line, token.Column);
        }

        void ReportSyntaxErrorAfterToken(string message, Token token)
        {
            m_errorReporter.Report(ErrorCategory.SyntaxError, message, token.Line, token.Column + token.Value.Length);
        }

        void ReportSyntaxError(string message)
        {
            int line;
            int col;

            // If error is at next line, report after the last valid one in previous line
            if (LastAcceptedToken.Line == CurToken.Line)
            {
                line = CurToken.Line;
                col = CurToken.Column;
            }
            else
            {
                line = LastAcceptedToken.Line;
                col = LastAcceptedToken.Column + LastAcceptedToken.Value.Length;
            }

            m_errorReporter.Report(ErrorCategory.SyntaxError, message, line, col);
        }

        void ReportInternalError(string message, bool throwException = true)
        {
            m_errorReporter.Report(ErrorCategory.InternalCompilerError, message, CurToken.Line, CurToken.Column);
            var lastFormatedMsg = m_errorReporter.Errors[m_errorReporter.Errors.Count - 1].ToString();

            if (throwException)
            {
                throw new System.InvalidOperationException(lastFormatedMsg);
            }
        }

        public CompilationUnit? BuildAST(string fileName, string fileFullPath)
        {
            m_acceptedTokens.Clear();

            return ParseCompilationUnit(fileName, fileFullPath);
        }

        CompilationUnit? ParseCompilationUnit(string fileName, string fileFullPath)
        {
            List<UsingDirective> usingDirectives = [];
            List<FunctionDeclaration> functionDeclarations = [];

            while (MatchToken(TokenType.KEYWORD_USING))
            {
                var usingDirective = ParseUsingDirective();
                if (usingDirective is not null)
                {
                    usingDirectives.Add(usingDirective);
                    continue;
                }

                if (CurToken.Type != TokenType.EOF_TOKEN)
                {
                    ReportSyntaxErrorAtToken($"Unexpected token '{CurToken.Value}'", CurToken);
                }

                // Try next 'using'
                if (!AttemptSyncRecover([TokenType.KEYWORD_USING]))
                {
                    break;
                }
            }

            while (MatchToken(TokenType.KEYWORD_FUNC))
            {
                var funcDecl = ParseFunctionDeclaration();
                if (funcDecl is not null)
                {
                    functionDeclarations.Add(funcDecl);
                    continue;
                }

                if (CurToken.Type != TokenType.EOF_TOKEN)
                {
                    ReportSyntaxErrorAtToken($"Unexpected token '{CurToken.Value}'", CurToken);
                }

                // Try next 'func'
                if (!AttemptSyncRecover([TokenType.KEYWORD_FUNC]))
                {
                    break;
                }
            }

            if (MatchToken(TokenType.EOF_TOKEN))
            {
                AcceptTokenAndAdvance();
                var compilationUnit = new CompilationUnit(fileName, fileFullPath, usingDirectives, functionDeclarations);
                foreach (var usingDirective in usingDirectives)
                {
                    usingDirective.Parent = compilationUnit;
                }
                foreach (var functionDeclaration in functionDeclarations)
                {
                    functionDeclaration.Parent = compilationUnit;
                }
                return compilationUnit;
            }
            else if (HasMoreTokens)
            {
                if (CurToken.Type == TokenType.KEYWORD_USING)
                {
                    ReportSyntaxErrorAtToken($"Misplaced directive: 'using' directives must be at the top of compilation unit", CurToken);
                }
                else
                {
                    ReportSyntaxErrorAtToken($"Unexpected token '{CurToken.Value}'", CurToken);
                }
            }
            else
            {
                ReportInternalError($"Unexpected end of TokenStream. Expected EOF token. Found '{CurToken.Value}'");
            }

            // Parsing failed
            return null;
        }

        UsingDirective? ParseUsingDirective()
        {
            FunctionHeader? functionHeader;

            if (MatchToken(TokenType.KEYWORD_USING))
            {
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.KEYWORD_FUNC))
                {
                    functionHeader = ParseFunctionHeader();
                    if (functionHeader is null)
                    {
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected function signature declaration");
                    return null;
                }

                if (!MatchToken(TokenType.SEMICOLON))
                {
                    ReportSyntaxError($"Expected ';'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected 'using'");
                return null;
            }

            var usingDirective = new UsingDirective(functionHeader);
            functionHeader.Parent = usingDirective;
            return usingDirective;
        }

        FunctionDeclaration? ParseFunctionDeclaration()
        {
            FunctionHeader? functionHeader;
            FunctionBody? functionBody;

            if (MatchToken(TokenType.KEYWORD_FUNC))
            {
                functionHeader = ParseFunctionHeader();
                if (functionHeader is null)
                {
                    return null;
                }

                if (MatchToken(TokenType.L_BRACE))
                {
                    functionBody = ParseFunctionBody();
                    if (functionBody is null)
                    {
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected '{{'");
                    return null;
                }
            }
            else
            {
                ReportSyntaxError($"Expected 'func'");
                return null;
            }

            var functionDecl = new FunctionDeclaration(functionHeader, functionBody);
            functionHeader.Parent = functionDecl;
            functionBody.Parent = functionDecl;
            return functionDecl;
        }

        FunctionHeader? ParseFunctionHeader()
        {
            Identifier? functionName;
            List<Parameter> parameters = [];
            Type? returnType;

            if (MatchToken(TokenType.KEYWORD_FUNC))
            {
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.IDENTIFIER))
                {
                    functionName = ParseIdentifier();
                    if (functionName is null)
                    {
                        ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.IDENTIFIER}'. Found '{CurToken.Type}'");
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected identifier");
                    return null;
                }

                if (!MatchToken(TokenType.L_PAREN))
                {
                    ReportSyntaxError($"Expected '('");
                    return null;
                }
                AcceptTokenAndAdvance();

                if (!MatchToken(TokenType.R_PAREN))
                {
                    if (!ParseParamList(parameters))
                    {
                        return null;
                    }
                }

                if (!MatchToken(TokenType.R_PAREN))
                {
                    ReportSyntaxError($"Expected ')'");
                    return null;
                }
                AcceptTokenAndAdvance();

                if (!MatchToken(TokenType.ARROW))
                {
                    ReportSyntaxError($"Expected '->'");
                    return null;
                }
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.IDENTIFIER))
                {
                    returnType = ParseType();
                    if (returnType is null)
                    {
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected type");
                    return null;
                }

                var funcHeader = new FunctionHeader(functionName, parameters, returnType);
                functionName.Parent = funcHeader;
                foreach (var param in parameters)
                {
                    param.Parent = funcHeader;
                }
                returnType.Parent = funcHeader;
                return funcHeader;
            }
            else
            {
                ReportSyntaxError($"Expected 'func'");
            }

            return null;
        }

        bool ParseParamList(List<Parameter> parameters)
        {
            var param = ParseParameter();
            if (param is not null)
            {
                parameters.Add(param);
            }
            else
            {
                ReportSyntaxErrorAtToken($"Unexpected token '{CurToken.Value}'", CurToken);

                // Try next param
                if (!AttemptSyncRecover([TokenType.COMMA, TokenType.R_PAREN]))
                {
                    return false;
                }
            }

            while (MatchToken(TokenType.COMMA))
            {
                AcceptTokenAndAdvance();

                param = ParseParameter();
                if (param is not null)
                {
                    parameters.Add(param);
                }
                else
                {
                    ReportSyntaxErrorAtToken($"Unexpected token '{CurToken.Value}'", CurToken);

                    // Try next param
                    if (!AttemptSyncRecover([TokenType.COMMA, TokenType.R_PAREN]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        Parameter? ParseParameter()
        {
            Identifier? paramName;
            Type? paramType;

            if (MatchToken(TokenType.IDENTIFIER))
            {
                paramName = ParseIdentifier();
                if (paramName is null)
                {
                    ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.IDENTIFIER}'. Found '{CurToken.Type}'");
                    return null;
                }
            }
            else
            {
                ReportSyntaxError($"Expected identifier");
                return null;
            }

            if (!MatchToken(TokenType.COLON))
            {
                ReportSyntaxError($"Expected ':'");
                return null;
            }
            AcceptTokenAndAdvance();

            if (MatchToken(TokenType.IDENTIFIER))
            {
                paramType = ParseType();
                if (paramType is null)
                {
                    return null;
                }
            }
            else
            {
                ReportSyntaxError($"Expected type");
                return null;
            }

            var param = new Parameter(paramName, paramType);
            paramName.Parent = param;
            paramType.Parent = param;
            return param;
        }

        FunctionBody? ParseFunctionBody()
        {
            List<VariableDeclaration> varDeclarations = [];
            List<Statement> statements = [];
            ReturnStatement? finalReturnStatement;

            if (MatchToken(TokenType.L_BRACE))
            {
                AcceptTokenAndAdvance();

                while (MatchToken(TokenType.KEYWORD_VAR))
                {
                    var varDecl = ParseVariableDeclaration();
                    if (varDecl is not null)
                    {
                        varDeclarations.Add(varDecl);
                        continue;
                    }

                    ReportSyntaxErrorAtToken($"Unexpected token '{CurToken.Value}'", CurToken);

                    // Try next 'var'
                    if (!AttemptSyncRecover([TokenType.KEYWORD_VAR]))
                    {
                        break;
                    }
                }

                while (!MatchToken(TokenType.KEYWORD_RETURN))
                {
                    var statement = ParseStatement();
                    if (statement is not null)
                    {
                        statements.Add(statement);
                        continue;
                    }

                    switch (CurToken.Type)
                    {
                        case TokenType.KEYWORD_ELSE:
                            ReportSyntaxErrorAtToken($"Invalid statement. 'else' cannot start a statement", CurToken);
                            break;

                        case TokenType.L_PAREN:
                            ReportSyntaxError($"Invalid statement. Function invocation can only be used in expressions. Did you mean discard statement?");
                            break;

                        case TokenType.EQUALS:
                            ReportSyntaxError($"Invalid statement. Assignment is available using the 'set' statement");
                            break;

                        case TokenType.KEYWORD_VAR:
                            ReportSyntaxErrorAtToken($"Misplaced declaration: 'var' declarations must be at the top of function body", CurToken);
                            break;

                        default:
                            ReportSyntaxErrorAtToken($"Unexpected token '{CurToken.Value}'", CurToken);
                            break;
                    }

                    if (MatchToken(TokenType.R_BRACE))
                    {
                        break;
                    }

                    // Try next statement
                    if (!AttemptSyncRecover([
                        TokenType.KEYWORD_IF,
                        TokenType.KEYWORD_SET,
                        TokenType.KEYWORD_GOTO,
                        TokenType.UNDERSCORE,
                        //TokenType.KEYWORD_RETURN,
                        ]))
                    {
                        // Try sync at 'return'
                        if (AttemptSyncRecover([TokenType.KEYWORD_RETURN]))
                        {
                            continue;
                        }

                        return null;
                    }
                }

                if (!MatchToken(TokenType.KEYWORD_RETURN) || MatchToken(TokenType.R_BRACE))
                {
                    ReportSyntaxError($"Expected return statement");
                    return null;
                }

                finalReturnStatement = ParseReturnStatement();
                if (finalReturnStatement is null)
                {
                    return null;
                }

                if (!MatchToken(TokenType.R_BRACE))
                {
                    ReportSyntaxError($"Expected '}}'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected '{{'");
                return null;
            }

            var funcBody = new FunctionBody(varDeclarations, statements, finalReturnStatement);
            foreach (var decl in varDeclarations)
            {
                decl.Parent = funcBody;
            }
            foreach (var statement in statements)
            {
                statement.Parent = funcBody;
            }
            finalReturnStatement.Parent = funcBody;
            return funcBody;
        }

        VariableDeclaration? ParseVariableDeclaration()
        {
            Identifier? varName;
            Type? varType;

            if (MatchToken(TokenType.KEYWORD_VAR))
            {
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.IDENTIFIER))
                {
                    varName = ParseIdentifier();
                    if (varName is null)
                    {
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected identifier");
                    return null;
                }

                if (!MatchToken(TokenType.COLON))
                {
                    ReportSyntaxError($"Expected ':'");
                    return null;
                }
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.IDENTIFIER))
                {
                    varType = ParseType();
                    if (varType is null)
                    {
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected type");
                    return null;
                }

                if (!MatchToken(TokenType.SEMICOLON))
                {
                    ReportSyntaxError($"Expected ';'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected 'var'");
                return null;
            }

            var varDecl = new VariableDeclaration(varName, varType);
            varName.Parent = varDecl;
            varType.Parent = varDecl;
            return varDecl;
        }

        Statement? ParseStatement()
        {
            Statement? statement = CurToken.Type switch
            {
                TokenType.KEYWORD_SET => ParseSetStatement(),
                TokenType.KEYWORD_IF => ParseIfStatement(),
                TokenType.KEYWORD_GOTO => ParseGotoStatement(),
                TokenType.UNDERSCORE => ParseDiscardStatement(),
                TokenType.IDENTIFIER => ParseLabelDeclaration(),
                _ => null
            };

            return statement;
        }

        LabelDeclaration? ParseLabelDeclaration()
        {
            Identifier? labelName;

            if (MatchToken(TokenType.IDENTIFIER))
            {
                labelName = ParseIdentifier();
                if (labelName is null)
                {
                    ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.IDENTIFIER}'. Found '{CurToken.Type}'");
                    return null;
                }

                if (!MatchToken(TokenType.COLON))
                {
                    ReportSyntaxError($"Expected ':' after label identifier");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected identifier");
                return null;
            }

            var labelDecl = new LabelDeclaration(labelName);
            labelName.Parent = labelDecl;
            return labelDecl;
        }

        SetStatement? ParseSetStatement()
        {
            Identifier? targetVar;
            Expression? expression;

            if (MatchToken(TokenType.KEYWORD_SET))
            {
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.IDENTIFIER))
                {
                    targetVar = ParseIdentifier();
                    if (targetVar is null)
                    {
                        ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.IDENTIFIER}'. Found '{CurToken.Type}'");
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected identifier");
                    return null;
                }

                if (!MatchToken(TokenType.EQUALS))
                {
                    ReportSyntaxError($"Expected '='");
                    return null;
                }
                AcceptTokenAndAdvance();

                expression = ParseExpression();
                if (expression is null)
                {
                    return null;
                }

                if (!MatchToken(TokenType.SEMICOLON))
                {
                    ReportSyntaxError($"Expected ';'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected 'set'");
                return null;
            }

            var setStatement = new SetStatement(targetVar, expression);
            targetVar.Parent = setStatement;
            expression.Parent = setStatement;
            return setStatement;
        }

        IfStatement? ParseIfStatement()
        {
            BooleanExpression? condition;
            List<Statement> statements = [];
            ElseStatement? elseStatement = null;

            if (MatchToken(TokenType.KEYWORD_IF))
            {
                AcceptTokenAndAdvance();

                if (!MatchToken(TokenType.L_PAREN))
                {
                    ReportSyntaxError($"Expected '('");
                    return null;
                }
                AcceptTokenAndAdvance();

                condition = ParseBooleanExpression();
                if (condition is null)
                {
                    return null;
                }

                if (!MatchToken(TokenType.R_PAREN))
                {
                    ReportSyntaxError($"Expected ')'");
                    return null;
                }
                AcceptTokenAndAdvance();

                if (!MatchToken(TokenType.L_BRACE))
                {
                    ReportSyntaxError($"Expected '{{'");
                    return null;
                }
                AcceptTokenAndAdvance();

                while (!MatchToken(TokenType.R_BRACE))
                {
                    var statement = ParseStatement();
                    if (statement is not null)
                    {
                        statements.Add(statement);
                        continue;
                    }

                    switch (CurToken.Type)
                    {
                        case TokenType.KEYWORD_ELSE:
                            ReportSyntaxError($"Invalid statement. 'else' cannot start a statement");
                            break;

                        case TokenType.L_PAREN:
                            ReportSyntaxError($"Invalid statement. Function invocation can only be used in expressions. Did you mean discard statement?");
                            break;

                        case TokenType.EQUALS:
                            ReportSyntaxError($"Invalid statement. Assignment is available using the 'set' statement");
                            break;

                        default:
                            ReportSyntaxError($"Unexpected token '{CurToken.Value}'");
                            break;
                    }

                    // Try next statement
                    if (!AttemptSyncRecover([
                        TokenType.KEYWORD_IF,
                        TokenType.KEYWORD_SET,
                        TokenType.KEYWORD_GOTO,
                        TokenType.UNDERSCORE,
                        ]))
                    {
                        // Try sync at '}'
                        if (AttemptSyncRecover([TokenType.R_BRACE]))
                        {
                            continue;
                        }

                        return null;
                    }
                }

                if (!MatchToken(TokenType.R_BRACE))
                {
                    ReportSyntaxError($"Expected '}}'");
                    return null;
                }
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.KEYWORD_ELSE))
                {
                    elseStatement = ParseElseStatement();
                }
            }
            else
            {
                ReportSyntaxError($"Expected 'if'");
                return null;
            }

            var ifStatement = new IfStatement(condition, statements, elseStatement);
            condition.Parent = ifStatement;
            foreach (var statement in statements)
            {
                statement.Parent = ifStatement;
            }
            if (elseStatement is not null)
            {
                elseStatement.Parent = ifStatement;
            }
            return ifStatement;
        }

        ElseStatement? ParseElseStatement()
        {
            List<Statement> statements = [];

            if (MatchToken(TokenType.KEYWORD_ELSE))
            {
                AcceptTokenAndAdvance();

                if (!MatchToken(TokenType.L_BRACE))
                {
                    ReportSyntaxError($"Expected '{{'");
                    return null;
                }
                AcceptTokenAndAdvance();

                while (!MatchToken(TokenType.R_BRACE))
                {
                    var statement = ParseStatement();
                    if (statement is not null)
                    {
                        statements.Add(statement);
                        continue;
                    }

                    switch (CurToken.Type)
                    {
                        case TokenType.KEYWORD_ELSE:
                            ReportSyntaxErrorAtToken($"Invalid statement. 'else' cannot start a statement", CurToken);
                            break;

                        case TokenType.L_PAREN:
                            ReportSyntaxError($"Invalid statement. Function invocation can only be used in expressions. Did you mean discard statement?");
                            break;

                        case TokenType.EQUALS:
                            ReportSyntaxError($"Invalid statement. Assignment is available using the 'set' statement");
                            break;

                        default:
                            ReportSyntaxError($"Unexpected token '{CurToken.Value}'");
                            break;
                    }

                    // Try next statement
                    if (!AttemptSyncRecover([
                        TokenType.KEYWORD_IF,
                        TokenType.KEYWORD_SET,
                        TokenType.KEYWORD_GOTO,
                        TokenType.UNDERSCORE,
                        ]))
                    {
                        // Try sync at '}'
                        if (AttemptSyncRecover([TokenType.R_BRACE]))
                        {
                            continue;
                        }

                        return null;
                    }
                }

                if (!MatchToken(TokenType.R_BRACE))
                {
                    ReportSyntaxError($"Expected '}}'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected 'else'");
                return null;
            }

            var elseStatement = new ElseStatement(statements);
            foreach (var statement in statements)
            {
                statement.Parent = elseStatement;
            }
            return elseStatement;
        }

        GotoStatement? ParseGotoStatement()
        {
            Identifier? targetLabelName;

            if (MatchToken(TokenType.KEYWORD_GOTO))
            {
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.IDENTIFIER))
                {
                    targetLabelName = ParseIdentifier();
                    if (targetLabelName is null)
                    {
                        ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.IDENTIFIER}'. Found '{CurToken.Type}'");
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected identifier");
                    return null;
                }

                if (!MatchToken(TokenType.SEMICOLON))
                {
                    ReportSyntaxError($"Expected ';'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected 'goto'");
                return null;
            }

            var gotoStatement = new GotoStatement(targetLabelName);
            targetLabelName.Parent = gotoStatement;
            return gotoStatement;
        }

        DiscardStatement? ParseDiscardStatement()
        {
            FunctionInvocation? targetFunctionInvocation;

            if (MatchToken(TokenType.UNDERSCORE))
            {
                AcceptTokenAndAdvance();

                if (!MatchToken(TokenType.EQUALS))
                {
                    ReportSyntaxError($"Expected '='");
                    return null;
                }
                AcceptTokenAndAdvance();

                if (MatchToken(TokenType.IDENTIFIER))
                {
                    targetFunctionInvocation = ParseFunctionInvocation();
                    if (targetFunctionInvocation is null)
                    {
                        return null;
                    }
                }
                else
                {
                    ReportSyntaxError($"Expected identifier");
                    return null;
                }

                if (!MatchToken(TokenType.SEMICOLON))
                {
                    ReportSyntaxError($"Expected ';'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected '_'");
                return null;
            }

            var discardStatement = new DiscardStatement(targetFunctionInvocation);
            targetFunctionInvocation.Parent = discardStatement;
            return discardStatement;
        }

        ReturnStatement? ParseReturnStatement()
        {
            Expression? expression;

            if (MatchToken(TokenType.KEYWORD_RETURN))
            {
                AcceptTokenAndAdvance();

                expression = ParseExpression();
                if (expression is null)
                {
                    return null;
                }

                if (!MatchToken(TokenType.SEMICOLON))
                {
                    ReportSyntaxError($"Expected ';'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected 'return'");
                return null;
            }

            var returnStatement = new ReturnStatement(expression);
            expression.Parent = returnStatement;
            return returnStatement;
        }

        BooleanExpression? ParseBooleanExpression()
        {
            Expression? expression;

            if (MatchToken(TokenType.BOOL_CHECK))
            {
                AcceptTokenAndAdvance();

                if (!MatchToken(TokenType.L_PAREN))
                {
                    ReportSyntaxError($"Expected '('");
                    return null;
                }
                AcceptTokenAndAdvance();

                expression = ParseExpression();
                if (expression is null)
                {
                    return null;
                }

                if (!MatchToken(TokenType.R_PAREN))
                {
                    ReportSyntaxError($"Expected ')'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected '__bool_check'");
                return null;
            }

            var boolExpression = new BooleanExpression(expression);
            expression.Parent = boolExpression;
            return boolExpression;
        }

        Expression? ParseExpression()
        {
            Expression? expression;

            if (MatchToken(TokenType.NUMERIC_LITERAL))
            {
                expression = ParseTermNumericLiteral();
                System.Diagnostics.Debug.Assert(expression is not null);
            }
            else if (MatchToken(TokenType.IDENTIFIER))
            {
                if (m_tokenStream.Peek(1).Type == TokenType.L_PAREN) // look-ahead 1
                {
                    expression = ParseFunctionInvocation();
                    if (expression is null)
                    {
                        return null;
                    }
                }
                else
                {
                    expression = ParseTermIdentifier();
                    System.Diagnostics.Debug.Assert(expression is not null);
                }
            }
            else
            {
                ReportSyntaxError($"Invalid expression term '{CurToken.Value}'");
                return null;
            }

            return expression;
        }

        FunctionInvocation? ParseFunctionInvocation()
        {
            Identifier? targetFunctionName;
            FunctionInvocationTail? functionInvocationTail;

            if (MatchToken(TokenType.IDENTIFIER))
            {
                targetFunctionName = ParseIdentifier();
                if (targetFunctionName is null)
                {
                    ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.IDENTIFIER}'. Found '{CurToken.Type}'");
                    return null;
                }

                if (!MatchToken(TokenType.L_PAREN))
                {
                    ReportSyntaxError($"Expected '('");
                    return null;
                }

                functionInvocationTail = ParseFunctionInvocationTail();
                if (functionInvocationTail is null)
                {
                    return null;
                }
            }
            else
            {
                ReportSyntaxError($"Expected identifier");
                return null;
            }

            var functionInvocation = new FunctionInvocation(targetFunctionName, functionInvocationTail);
            targetFunctionName.Parent = functionInvocation;
            functionInvocationTail.Parent = functionInvocation;
            return functionInvocation;
        }

        FunctionInvocationTail? ParseFunctionInvocationTail()
        {
            List<Argument> arguments = [];

            if (MatchToken(TokenType.L_PAREN))
            {
                AcceptTokenAndAdvance();

                if (!MatchToken(TokenType.R_PAREN))
                {
                    if (!ParseArgumentList(arguments))
                    {
                        return null;
                    }
                }

                if (!MatchToken(TokenType.R_PAREN))
                {
                    ReportSyntaxError($"Expected ')'");
                    return null;
                }
                AcceptTokenAndAdvance();
            }
            else
            {
                ReportSyntaxError($"Expected '('");
                return null;
            }

            var functionInvocationTail = new FunctionInvocationTail(arguments);
            foreach (var argument in arguments)
            {
                argument.Parent = functionInvocationTail;
            }
            return functionInvocationTail;
        }

        bool ParseArgumentList(List<Argument> arguments)
        {
            var arg = ParseArgument();
            if (arg is not null)
            {
                arguments.Add(arg);
            }
            else
            {
                if (MatchToken(TokenType.COMMA))
                {
                    ReportSyntaxError($"Missing argument");
                }
                else
                {
                    ReportSyntaxError($"Unexpected token '{CurToken.Value}'");
                }

                // Try next param
                if (!AttemptSyncRecover([TokenType.COMMA, TokenType.R_PAREN]))
                {
                    return false;
                }
            }

            while (MatchToken(TokenType.COMMA))
            {
                AcceptTokenAndAdvance();

                arg = ParseArgument();
                if (arg is not null)
                {
                    arguments.Add(arg);
                }
                else
                {
                    if (MatchToken(TokenType.COMMA))
                    {
                        ReportSyntaxError($"Missing argument");
                    }
                    else
                    {
                        ReportSyntaxError($"Unexpected token '{CurToken.Value}'");
                    }

                    // Try next argument
                    if (!AttemptSyncRecover([TokenType.COMMA, TokenType.R_PAREN]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        Argument? ParseArgument()
        {
            Expression? expression = ParseExpression();
            if (expression is not null)
            {
                var argument = new Argument(expression);
                expression.Parent = argument;
                return argument;
            }

            return null;
        }

        TermIdentifier? ParseTermIdentifier()
        {
            if (MatchToken(TokenType.IDENTIFIER))
            {
                Identifier? identifier = ParseIdentifier();
                if (identifier is not null)
                {
                    var termIdentifier = new TermIdentifier(identifier);
                    identifier.Parent = termIdentifier;
                    return termIdentifier;
                }
                else
                {
                    ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.IDENTIFIER}'. Found '{CurToken.Type}'");
                }
            }

            return null;
        }

        TermNumericLiteral? ParseTermNumericLiteral()
        {
            if (MatchToken(TokenType.NUMERIC_LITERAL))
            {
                NumericLiteral? numericLiteral = ParseNumericLiteral();
                if (numericLiteral is not null)
                {
                    var termNumericLiteral = new TermNumericLiteral(numericLiteral);
                    numericLiteral.Parent = termNumericLiteral;
                    return termNumericLiteral;
                }
                else
                {
                    ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.NUMERIC_LITERAL}'. Found '{CurToken.Type}'");
                }
            }

            return null;
        }

        Type? ParseType()
        {
            if (MatchToken(TokenType.IDENTIFIER))
            {
                Identifier? typeName = ParseIdentifier();
                if (typeName is not null)
                {
                    var type = new Type(typeName);
                    typeName.Parent = type;
                    return type;
                }
                else
                {
                    ReportInternalError($"Unexpected state: CurToken type must be '{TokenType.IDENTIFIER}'. Found '{CurToken.Type}'");
                }
            }

            return null;
        }

        Identifier? ParseIdentifier()
        {
            if (MatchToken(TokenType.IDENTIFIER))
            {
                Token token = CurToken;
                AcceptTokenAndAdvance();
                return new Identifier(token);
            }

            return null;
        }

        NumericLiteral? ParseNumericLiteral()
        {
            if (MatchToken(TokenType.NUMERIC_LITERAL))
            {
                Token token = CurToken;
                AcceptTokenAndAdvance();
                return new NumericLiteral(token);
            }

            return null;
        }
    }
}
