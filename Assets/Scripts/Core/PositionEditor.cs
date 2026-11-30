using System.Collections.Generic;

namespace Chess2.Core
{
    /// <summary>
    /// Своя позиция (редактор позиций): поставить или убрать фигуру, проверить, можно ли с неё играть.
    /// Флаги «ещё не ходила» выставляются по клеткам: пешка на своей второй горизонтали может шагнуть на две,
    /// король на e1/e8 и ладьи в углах могут рокироваться — как в начале обычной партии.
    /// </summary>
    public static class PositionEditor
    {
        /// <summary>Пустая доска с правилами rules; первыми ходят белые.</summary>
        public static GameState Empty(RuleSet rules, int seed)
        {
            var s = new GameState(rules) { Seed = seed, SideToMove = Side.White };
            return s;
        }

        /// <summary>Поставить фигуру (или заменить ту, что стоит). type = None — убрать.</summary>
        public static void Set(GameState s, int sq, Side side, PieceType type)
        {
            s.Cargo[sq] = default;
            if (type == PieceType.None)
            {
                s.Cells[sq] = default;
                return;
            }
            s.Put(sq, side, type, hasMoved: !AtHome(sq, side, type));
        }

        /// <summary>Стоит ли фигура там, где стоит в начале партии (тогда ей доступны первый двойной шаг и рокировка).</summary>
        private static bool AtHome(int sq, Side side, PieceType type)
        {
            int x = Sq.X(sq), y = Sq.Y(sq);
            int home = side.HomeRank();
            switch (type)
            {
                case PieceType.Pawn: return y == home + side.Forward();
                case PieceType.King: return y == home && x == 4;
                case PieceType.Rook: return y == home && (x == 0 || x == 7);
                default: return false;
            }
        }

        /// <summary>
        /// Можно ли начать партию с этой позиции. null — можно, иначе причина (текст для игрока, через CoreText).
        /// </summary>
        public static string Problem(GameState s)
        {
            var kings = new Dictionary<Side, int> { { Side.White, 0 }, { Side.Black, 0 } };
            foreach (Side side in new[] { Side.White, Side.Black })
            {
                if (s.CountPieces(side) == 0)
                    return side == Side.White ? CoreText.T("У белых нет ни одной фигуры.") : CoreText.T("У чёрных нет ни одной фигуры.");
            }
            for (int sq = 0; sq < 64; sq++)
            {
                Piece p = s.Cells[sq];
                if (p.IsEmpty)
                    continue;
                if (p.Type == PieceType.King)
                    kings[p.Side]++;
                if (p.Type == PieceType.Pawn && (Sq.Y(sq) == 0 || Sq.Y(sq) == 7))
                    return CoreText.T("Пешки не могут стоять на первой и последней горизонталях.");
            }
            if (kings[Side.White] > 1 || kings[Side.Black] > 1)
                return CoreText.T("У каждой стороны может быть только один король.");

            bool withCheck = s.Rules.WinCondition != WinCondition.Annihilation;
            if (withCheck)
            {
                // «Корона»: армия без короля играет дальше, но хотя бы один король нужен — иначе не будет мата.
                if (kings[Side.White] + kings[Side.Black] == 0)
                    return CoreText.T("Нужен хотя бы один король — без королей в «Короне» некому ставить мат.");
                if (s.Rules.WinCondition == WinCondition.Checkmate && (kings[Side.White] == 0 || kings[Side.Black] == 0))
                    return CoreText.T("Нужны оба короля.");
                Side waiting = s.SideToMove.Opponent();
                if (kings[waiting] > 0 && Rules.IsInCheck(s, waiting))
                    return CoreText.T("Король того, кто не ходит, под ударом — так не бывает. Поменяй, кто ходит, или убери угрозу.");
            }
            if (Rules.GetLegalMoves(s).Count == 0)
                return CoreText.T("У того, кто ходит, нет ни одного хода.");
            return null;
        }

        /// <summary>Готовая к игре копия: счётчики с нуля, без «последнего хода».</summary>
        public static GameState ForPlay(GameState s)
        {
            GameState c = s.Clone();
            c.Ply = 0;
            c.NoProgressPlies = 0;
            c.LastMove = null;
            c.Result = GameResult.Ongoing;
            c.EndReason = EndReason.None;
            return c;
        }
    }
}
