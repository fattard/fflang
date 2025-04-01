using System.Collections.Generic;
using System.Text;

namespace CrossFF
{
    class Lexer(string srcCodeTxt)
    {
        int m_pos = 0;
        int m_curLine = 1;
        int m_curCol = 1;
        readonly string m_srcCodeTxt = srcCodeTxt;
        Token m_curToken = new(TokenType.UNKNOWN, string.Empty, -1, -1);
        readonly List<Token> m_tokensList = new(64 * 1024); // +64K tokens capacity
        readonly List<Token> m_invalidTokensList = new(100); // 100 tokens capacity
        readonly StringBuilder m_strBuffer = new(512); // 512 chars capacity

        public IReadOnlyList<Token> Tokens => m_tokensList;
        public IReadOnlyList<Token> InvalidTokens => m_invalidTokensList;

        public void Tokenize()
        {
            m_curToken = ScanNext();
            while (m_curToken.Type != TokenType.EOF_TOKEN)
            {
                m_tokensList.Add(m_curToken);

                if (m_curToken.Type == TokenType.UNKNOWN)
                {
                    m_invalidTokensList.Add(m_curToken);
                }

                m_curToken = ScanNext();
            }

            // Adds EOF
            m_tokensList.Add(m_curToken);
        }

        void IncPos()
        {
            m_pos++;
            m_curCol++;
        }

        void IncLine()
        {
            m_curLine++;
            m_curCol = 0;
        }

        Token ScanNext()
        {
            m_strBuffer.Length = 0;

            if (m_pos >= m_srcCodeTxt.Length)
            {
                return new Token(TokenType.EOF_TOKEN, "", m_curLine, m_curCol);
            }
            var c = m_srcCodeTxt[m_pos];


            // Skip whitespaces
            while (char.IsWhiteSpace(c))
            {
                if (c == '\n')
                {
                    IncLine();
                }

                IncPos();
                if (m_pos >= m_srcCodeTxt.Length)
                {
                    return new Token(TokenType.EOF_TOKEN, "", m_curLine, m_curCol);
                }
                c = m_srcCodeTxt[m_pos];
            }

            // Skip comments
            if (c == '/' && (m_pos + 1) < m_srcCodeTxt.Length && m_srcCodeTxt[m_pos + 1] == '/')
            {
                while (c != '\n')
                {
                    IncPos();
                    if (m_pos >= m_srcCodeTxt.Length)
                    {
                        return new Token(TokenType.EOF_TOKEN, "", m_curLine, m_curCol);
                    }
                    c = m_srcCodeTxt[m_pos];
                }
                return ScanNext();
            }

            if (char.IsLetter(c) || c == '_')
            {
                while (char.IsLetterOrDigit(c) || c == '_')
                {
                    m_strBuffer.Append(c);
                    IncPos();
                    if (m_pos >= m_srcCodeTxt.Length)
                    {
                        break;
                    }
                    c = m_srcCodeTxt[m_pos];
                }

                var tmpStr = m_strBuffer.ToString();
                var startCol = m_curCol - m_strBuffer.Length;

                var resolvedToken = tmpStr switch
                {
                    "using" => new(TokenType.KEYWORD_USING, tmpStr, m_curLine, startCol),
                    "func" => new(TokenType.KEYWORD_FUNC, tmpStr, m_curLine, startCol),
                    "var" => new(TokenType.KEYWORD_VAR, tmpStr, m_curLine, startCol),
                    "set" => new(TokenType.KEYWORD_SET, tmpStr, m_curLine, startCol),
                    "if" => new(TokenType.KEYWORD_IF, tmpStr, m_curLine, startCol),
                    "else" => new(TokenType.KEYWORD_ELSE, tmpStr, m_curLine, startCol),
                    "goto" => new(TokenType.KEYWORD_GOTO, tmpStr, m_curLine, startCol),
                    "return" => new(TokenType.KEYWORD_RETURN, tmpStr, m_curLine, startCol),
                    "_" => new(TokenType.UNDERSCORE, tmpStr, m_curLine, startCol),
                    "__bool_check" => new(TokenType.BOOL_CHECK, tmpStr, m_curLine, startCol),

                    // Macros
                    "__INT_MAX__" => new(TokenType.NUMERIC_LITERAL, int.MaxValue.ToString(), m_curLine, startCol),
                    "__INT_WIDTH_BITS__" => new(TokenType.NUMERIC_LITERAL, (sizeof(int) * 8).ToString(), m_curLine, startCol),
                    "__INT_WIDTH_BYTES__" => new(TokenType.NUMERIC_LITERAL, sizeof(int).ToString(), m_curLine, startCol),
                    "__INT_SIGN_BIT_MASK__" => new(TokenType.NUMERIC_LITERAL, int.MinValue.ToString(), m_curLine, startCol),

                    // Default: identifier
                    _ => new Token(TokenType.IDENTIFIER, tmpStr, m_curLine, startCol)
                };

                return resolvedToken;
            }
            else if (char.IsDigit(c))
            {
                while (char.IsDigit(c))
                {
                    m_strBuffer.Append(c);
                    IncPos();
                    if (m_pos >= m_srcCodeTxt.Length)
                    {
                        break;
                    }
                    c = m_srcCodeTxt[m_pos];
                }
                return new Token(TokenType.NUMERIC_LITERAL, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == '(')
            {
                m_strBuffer.Append(c);
                IncPos();
                return new Token(TokenType.L_PAREN, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == ')')
            {
                m_strBuffer.Append(c);
                IncPos();
                return new Token(TokenType.R_PAREN, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == '{')
            {
                m_strBuffer.Append(c);
                IncPos();
                return new Token(TokenType.L_BRACE, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == '}')
            {
                m_strBuffer.Append(c);
                IncPos();
                return new Token(TokenType.R_BRACE, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == ';')
            {
                m_strBuffer.Append(c);
                IncPos();
                return new Token(TokenType.SEMICOLON, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == ',')
            {
                m_strBuffer.Append(c);
                IncPos();
                return new Token(TokenType.COMMA, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == ':')
            {
                m_strBuffer.Append(c);
                IncPos();
                return new Token(TokenType.COLON, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == '=')
            {
                m_strBuffer.Append(c);
                IncPos();
                return new Token(TokenType.EQUALS, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
            }
            else if (c == '-')
            {
                IncPos();
                if (m_pos < m_srcCodeTxt.Length)
                {
                    m_strBuffer.Append(c);
                    c = m_srcCodeTxt[m_pos];
                    if (c == '>')
                    {
                        m_strBuffer.Append(c);
                        IncPos();
                        return new Token(TokenType.ARROW, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
                    }
                    else
                    {
                        return new Token(TokenType.UNKNOWN, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
                    }
                }
            }

            m_strBuffer.Append(c);
            IncPos();
            return new Token(TokenType.UNKNOWN, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
        }
    }
}
