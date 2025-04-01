using System;
using System.Collections.Generic;

namespace CrossFF
{
    enum TokenType
    {
        UNKNOWN = -1,

        // Identifiers & Literals (0-49)
        IDENTIFIER = 0,
        NUMERIC_LITERAL = 1,

        // Keywords (100-599)
        KEYWORD_USING = 100,
        KEYWORD_FUNC = 101,
        KEYWORD_VAR = 102,
        KEYWORD_SET = 103,
        KEYWORD_IF = 104,
        KEYWORD_ELSE = 105,
        KEYWORD_GOTO = 106,
        KEYWORD_RETURN = 107,

        // Operators & Punctuation (600-699)
        L_PAREN = 600,    // (
        R_PAREN = 601,    // )
        L_BRACE = 602,    // {
        R_BRACE = 603,    // }
        SEMICOLON = 604,  // ;
        COLON = 605,      // :
        COMMA = 606,      // ,
        EQUALS = 607,     // =
        UNDERSCORE = 608, // _
        ARROW = 609,      // ->

        // Special Tokens (999+)
        BOOL_CHECK = 999,

        EOF_TOKEN = 10000
    }

    class Token(TokenType type, string value, int line, int col)
    {
        public TokenType Type { get; } = type;
        public int Line { get; } = line;
        public int Column { get; } = col;
        public string Value { get; } = value;

        public override string ToString()
        {
            return $"Line: {Line,4}:{Column,-4} {Type,-20}{Value}";
        }
    }

    class TokenStream(IReadOnlyList<Token> allTokens)
    {
        int m_curIdx = 0;
        readonly int m_count = allTokens.Count;

        public IReadOnlyList<Token> AllTokens { get; private set; } = allTokens;

        public int Position
        {
            get => m_curIdx;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                m_curIdx = value;
            }
        }

        public int Length => m_count;

        public bool HasMoreTokens => m_curIdx < m_count;

        public Token Peek(int amount = 0) => AllTokens[Math.Clamp(m_curIdx + amount, 0, m_count - 1)];

        public Token Advance() => AllTokens[Math.Clamp(++m_curIdx, 0, m_count - 1)];

        public void Reset() => m_curIdx = 0;

        public override string ToString() => $"TokenStream(Position={m_curIdx}, Length={m_count})";
    }
}
