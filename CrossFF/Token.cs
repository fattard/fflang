
namespace CrossFF
{
    enum TokenType
    {
        IDENTIFIER,
        NUMERICAL_LITERAL,

        KEYWORD_USING,
        KEYWORD_FUNC,
        KEYWORD_VAR,
        KEYWORD_SET,
        KEYWORD_IF,
        KEYWORD_ELSE,
        KEYWORD_GOTO,
        KEYWORD_RETURN,

        L_PAREN,
        R_PAREN,
        L_BRACE,
        R_BRACE,
        SEMICOLON,
        COLON,
        COMMA,
        EQUALS,
        UNDERSCORE,
        ARROW, // ->

        BOOL_CHECK,

        EOF_TOKEN,

        UNKNOWN = -1
    }

    class Token
    {
        public TokenType Type { get; private set; }
        public int Line { get; private set; }
        public int Column { get; private set; }
        public string Value { get; private set; }

        public Token(TokenType type, string value, int line, int col)
        {
            Type = type;
            Value = value;
            Line = line;
            Column = col;
        }

        public override string ToString()
        {
            return $"Line: {Line,4}:{Column,-4} {Type,-20}{Value}";
        }
    }
}
