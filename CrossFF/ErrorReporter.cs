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
        readonly List<Error> m_warnings = [];

        public IReadOnlyList<Error> Errors => m_errors;

        public bool HasErrors => m_errors.Count > 0;
        public bool HasWarnings => m_warnings.Count > 0;

        public bool WarningsAsErrorsEnabled { get; set; } = false;

        public void Report(ErrorCategory category, string message, int line, int column, string? filePath = null)
        {
            var dest = m_errors;
            if (!WarningsAsErrorsEnabled && category == ErrorCategory.Warning)
            {
                dest = m_warnings;
            }

            dest.Add(new Error(category, message, line, column, filePath));
        }

        public void PrintAll()
        {
            var allList = m_errors.Concat(m_warnings);

            foreach (var error in allList.OrderBy(e => e.Line).ThenBy(e => e.Column))
            {
                Console.WriteLine(error.ToString());
            }
        }
    }
}
