using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace CrossFF
{
    class Lexer
    {
        int m_pos;
        int m_curLine;
        int m_curCol;
        string m_srcCodeTxt;
        Token m_curToken;
        List<Token> m_tokensList;
        List<Token> m_invalidTokensList;
        StringBuilder m_strBuffer;

        public ReadOnlyCollection<Token> Tokens => m_tokensList.AsReadOnly();
        public ReadOnlyCollection<Token> InvalidTokens => m_invalidTokensList.AsReadOnly();

        public Lexer(string srcCodeTxt)
        {
            m_srcCodeTxt = srcCodeTxt;

            m_pos = 0;
            m_curLine = 1;
            m_curCol = 1;

            m_curToken = new Token(TokenType.UNKNOWN, string.Empty, 0, 0);
            m_tokensList = new List<Token>(64 * 1024); // +64K tokens capacity
            m_invalidTokensList = new List<Token>(100); // 100 tokens capacity
            m_strBuffer = new StringBuilder(512); // 512 chars capacity
        }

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
            if (c == '/' && m_srcCodeTxt[m_pos + 1] == '/')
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

                switch (tmpStr)
                {
                    case "using":
                        return new Token(TokenType.KEYWORD_USING, tmpStr, m_curLine, startCol);
                    case "func":
                        return new Token(TokenType.KEYWORD_FUNC, tmpStr, m_curLine, startCol);
                    case "var":
                        return new Token(TokenType.KEYWORD_VAR, tmpStr, m_curLine, startCol);
                    case "set":
                        return new Token(TokenType.KEYWORD_SET, tmpStr, m_curLine, startCol);
                    case "if":
                        return new Token(TokenType.KEYWORD_IF, tmpStr, m_curLine, startCol);
                    case "else":
                        return new Token(TokenType.KEYWORD_ELSE, tmpStr, m_curLine, startCol);
                    case "goto":
                        return new Token(TokenType.KEYWORD_GOTO, tmpStr, m_curLine, startCol);
                    case "return":
                        return new Token(TokenType.KEYWORD_RETURN, tmpStr, m_curLine, startCol);
                    case "_":
                        return new Token(TokenType.UNDERSCORE, tmpStr, m_curLine, startCol);
                    case "__bool_check":
                        return new Token(TokenType.BOOL_CHECK, tmpStr, m_curLine, startCol);

                    // Macros
                    case "__INT_MAX__":
                        return new Token(TokenType.NUMERICAL_LITERAL, int.MaxValue.ToString(), m_curLine, startCol);
                    case "__INT_WIDTH_BITS__":
                        return new Token(TokenType.NUMERICAL_LITERAL, (sizeof(int) * 8).ToString(), m_curLine, startCol);
                    case "__INT_WIDTH_BYTES__":
                        return new Token(TokenType.NUMERICAL_LITERAL, sizeof(int).ToString(), m_curLine, startCol);
                    case "__INT_SIGN_BIT_MASK__":
                        return new Token(TokenType.NUMERICAL_LITERAL, int.MinValue.ToString(), m_curLine, startCol);

                }

                return new Token(TokenType.IDENTIFIER, tmpStr, m_curLine, startCol);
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
                return new Token(TokenType.NUMERICAL_LITERAL, m_strBuffer.ToString(), m_curLine, m_curCol - m_strBuffer.Length);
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
                        m_strBuffer.Append(c);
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
