using System;
using System.Collections.Generic;
using System.Linq;

namespace CrossFF
{
    enum ErrorCategory
    {
        InternalCompilerError,
        LexicalError,
        SyntaxError,
        SemanticError,
        Warning,
    }

    record Error(ErrorCategory Category, string Message, int Line, int Column, string? FilePath = null)
    {
        public override string ToString()
        {
            var prefix = Category switch
            {
                ErrorCategory.LexicalError => "Error",
                ErrorCategory.SyntaxError => "Error",
                ErrorCategory.SemanticError => "Error",
                ErrorCategory.InternalCompilerError => "Fatal Error",
                ErrorCategory.Warning => "Warning",
                _ => "Error"
            };

            return $"{prefix}: Line {Line,4}:{Column,-4} {Message}";
        }
    }

    class ErrorReporter
    {
        readonly List<Error> m_errors = [];

        public IReadOnlyList<Error> Errors => m_errors;

        public bool HasErrors => m_errors.Count > 0;

        public void Report(ErrorCategory category, string message, int line, int column, string? filePath = null)
        {
            m_errors.Add(new Error(category, message, line, column, filePath));
        }

        public void PrintAll()
        {
            foreach (var error in m_errors.OrderBy(e => e.Line).ThenBy(e => e.Column))
            {
                Console.WriteLine(error.ToString());
            }
        }
    }
}
