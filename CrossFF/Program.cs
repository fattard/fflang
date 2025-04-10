using CrossFF;
using CrossFF.ASTNodes;
using System;
using System.IO;

class Program
{
    static void Main(string[] args)
    {
        string srcCodePath = "";
        int ramBinLength_MB = 100;
        bool isDebug = false;

        if (args.Length == 0)
        {
            Console.WriteLine("Nothing to compile.");
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine("    xFF <src_file_path> [--ramBinLength=<length>] [--debug]");
            Console.WriteLine();
            Console.WriteLine("Params:");
            Console.WriteLine("    src_file_path:               Path to the FFLang source code file");
            Console.WriteLine("    --debug:                     (Optional) Includes built-in: 'func __dbg_int(v: Int) -> Int'");
            Console.WriteLine("    --ramBinLength=<length>:     (Optional) Specifies 'RAM.bin' file size in MB.");
            Console.WriteLine("                                 Allowed range: 1 to 1024. Default 100");
            return;
        }

        foreach (var arg in args)
        {
            if (arg.StartsWith("--ramBinLength="))
            {
                if (int.TryParse(arg.Replace("--ramBinLength=", ""), out ramBinLength_MB))
                {
                    if (ramBinLength_MB <= 0 || ramBinLength_MB > 1024)
                    {
                        Console.WriteLine($"Invalid 'RAM.bin' size. Allowed range (in MB): 1 to 1024. Default 100");
                        return;
                    }
                }
                else
                {
                    Console.WriteLine($"Invalid 'RAM.bin' size. Allowed range (in MB): 1 to 1024. Default 100");
                    return;
                }
            }
            else if (arg == "--debug")
            {
                isDebug = true;
            }
            else
            {
                srcCodePath = arg;
            }
        }

        System.Diagnostics.Stopwatch stopwatch = new();
        FileInfo fileInfo = new(srcCodePath);

        ErrorReporter errorReporter = new();

        stopwatch.Start();
        Lexer lexer = new(File.ReadAllText(fileInfo.FullName));
        lexer.Tokenize();

#if DEBUG
        foreach (var t in lexer.Tokens)
        {
            Console.WriteLine(t);
        }
        Console.WriteLine();
        Console.WriteLine($"TOTAL: {lexer.Tokens.Count} tokens");
#endif

        if (lexer.InvalidTokens.Count > 0)
        {
            foreach (var t in lexer.InvalidTokens)
            {
                errorReporter.Report(ErrorCategory.LexicalError, $"Invalid token '{t.Value}'", t.Line, t.Column);
            }
        }

        Parser parser = new(new(lexer.Tokens), errorReporter);
        var ast = parser.BuildAST(fileInfo.Name, fileInfo.FullName);

        if (ast is not null)
        {
            SemanticAnalyzer semanticAnalyzer = new(ast, errorReporter);
            semanticAnalyzer.Analyze();
        }
        stopwatch.Stop();

        errorReporter.PrintAll();
        if (errorReporter.HasErrors || ast is null)
        {
            Console.WriteLine();
            Console.WriteLine($"Finished in {FormatElapsedTime(stopwatch.Elapsed)}. Compilation failed");
        }
        else
        {
            GenerateILCode(ast, ramBinLength_MB);

            Console.WriteLine();
            Console.WriteLine($"Finished in {FormatElapsedTime(stopwatch.Elapsed)}. Compilation succeeded");
        }
    }

    static string FormatElapsedTime(TimeSpan timeSpan)
    {
        if (timeSpan.TotalDays >= 1)
        {
            return $"{(int)timeSpan.TotalDays}d {timeSpan:hh\\:mm\\:ss\\.fff} hours";
        }
        if (timeSpan.TotalHours >= 1)
        {
            return $"{timeSpan:hh\\:mm\\:ss\\.fff} hours";
        }
        if (timeSpan.TotalMinutes >= 1)
        {
            return $"{timeSpan:mm\\:ss\\.fff} minutes";
        }

        return $"{timeSpan:ss\\.fff} seconds";
    }

    static void GenerateILCode(CompilationUnit ast, int ramBinLength_MB)
    {
        IL_Emitter.InitEmitter(ramBinLength_MB);
        foreach (var f in ast.FunctionDeclarations)
        {
            GenerateILCode_Function(f);
        }
        IL_Emitter.FinishEmitter();
        IL_Emitter.RunILASM();
    }

    static int _ifLabelCounter = 0;
    static void GenerateILCode_Function(FunctionDeclaration funcDecl)
    {
        _ifLabelCounter = 0;

        IL_Emitter.Emit_MethodHeader(funcDecl.FunctionHeader.FunctionName.Token.Value, funcDecl.FunctionHeader.Parameters.Count);
        IL_Emitter.Emit_MethodBodyBegin();
        if (funcDecl.FunctionBody.LocalVariableDeclarations.Count > 0)
        {
            IL_Emitter.Emit_InitLocals(funcDecl.FunctionBody.LocalVariableDeclarations.Count);
        }

        foreach (var stmt in funcDecl.FunctionBody.Statements)
        {
            GenerateILCode_Statement(funcDecl, stmt);
        }


        GenerateILCode_Expression(funcDecl, funcDecl.FunctionBody.FinalReturnStatement.Expression);
        IL_Emitter.Emit_Return();

        IL_Emitter.Emit_MethodBodyEnd();
    }

    static void GenerateILCode_Statement(FunctionDeclaration func, Statement stmt)
    {
        switch (stmt)
        {
            case LabelDeclaration labelDeclaration:
                {
                    IL_Emitter.Emit_Label(labelDeclaration.LabelName.Token.Value);
                }
                break;

            case GotoStatement gotoStatement:
                {
                    IL_Emitter.Emit_Goto(gotoStatement.TargetLabel.Token.Value);
                }
                break;

            case SetStatement setStatement:
                {
                    GenerateILCode_Expression(func, setStatement.AssignmentExpression);
                    for (int i = 0; i < func.FunctionHeader.Parameters.Count; ++i)
                    {
                        if (func.FunctionHeader.Parameters[i].ParamName.Token.Value == setStatement.TargetVarName.Token.Value)
                        {
                            IL_Emitter.Emit_StoreArgVar(i);
                            break;
                        }
                    }
                    for (int i = 0; i < func.FunctionBody.LocalVariableDeclarations.Count; ++i)
                    {
                        if (func.FunctionBody.LocalVariableDeclarations[i].VarName.Token.Value == setStatement.TargetVarName.Token.Value)
                        {
                            IL_Emitter.Emit_StoreLocalVar(i);
                            break;
                        }
                    }
                }
                break;

            case DiscardStatement discardStatement:
                {
                    foreach (var arg in discardStatement.FunctionInvocation.FunctionInvocationTail.Arguments)
                    {
                        GenerateILCode_Expression(func, arg.Expression);
                    }
                    IL_Emitter.Emit_Call(discardStatement.FunctionInvocation.TargetFunctionName.Token.Value, discardStatement.FunctionInvocation.FunctionInvocationTail.Arguments.Count);
                    IL_Emitter.Emit_DiscardReturn();
                }
                break;

            case IfStatement ifStatement:
                {
                    GenerateILCode_Expression(func, ifStatement.Condition.Expression);
                    IL_Emitter.Emit_BoolCheck();
                    int curIfLabelCount = _ifLabelCounter;
                    _ifLabelCounter++;
                    IL_Emitter.Emit_IfBegin(curIfLabelCount);
                    foreach (var if_stmt in ifStatement.Statements)
                    {
                        GenerateILCode_Statement(func, if_stmt);
                    }
                    if (ifStatement.ElseStatement is not null)
                    {
                        IL_Emitter.Emit_Else(true, curIfLabelCount);
                        GenerateILCode_Statement(func, ifStatement.ElseStatement);
                    }
                    else
                    {
                        IL_Emitter.Emit_Else(false, curIfLabelCount);
                    }

                    IL_Emitter.Emit_IfEnd(curIfLabelCount);
                }
                break;

            case ElseStatement elseStatement:
                {
                    foreach (var else_stmt in elseStatement.Statements)
                    {
                        GenerateILCode_Statement(func, else_stmt);
                    }
                }
                break;
        }
    }

    static void GenerateILCode_Expression(FunctionDeclaration func, Expression expr)
    {
        switch (expr)
        {
            case TermIdentifier termIdentifier:
                {
                    for (int i = 0; i < func.FunctionHeader.Parameters.Count; ++i)
                    {
                        if (func.FunctionHeader.Parameters[i].ParamName.Token.Value == termIdentifier.Identifier.Token.Value)
                        {
                            IL_Emitter.Emit_LoadArgVar(i);
                            break;
                        }
                    }
                    for (int i = 0; i < func.FunctionBody.LocalVariableDeclarations.Count; ++i)
                    {
                        if (func.FunctionBody.LocalVariableDeclarations[i].VarName.Token.Value == termIdentifier.Identifier.Token.Value)
                        {
                            IL_Emitter.Emit_LoadLocalVar(i);
                            break;
                        }
                    }
                }
                break;

            case TermNumericLiteral termNumericLiteral:
                {
                    IL_Emitter.Emit_LoadConst(termNumericLiteral.NumericLiteral.Token.Value);
                }
                break;

            case FunctionInvocation functionInvocation:
                {
                    foreach (var arg in functionInvocation.FunctionInvocationTail.Arguments)
                    {
                        GenerateILCode_Expression(func, arg.Expression);
                    }
                    IL_Emitter.Emit_Call(functionInvocation.TargetFunctionName.Token.Value, functionInvocation.FunctionInvocationTail.Arguments.Count);
                }
                break;
        }
    }
}
