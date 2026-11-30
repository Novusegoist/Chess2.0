using System.Text;

namespace Chess2.Core
{
    public enum GameResult : byte
    {
        Ongoing,
        WhiteWins,
        BlackWins,
        Draw
    }

    public enum EndReason : byte
    {
        None,
        Checkmate,
        Annihilation,      // у стороны не осталось фигур
        Stalemate,         // ходить нечем
        NoProgress,        // долго не было ударов и ходов пешек
        OnlyGhosts,        // на доске одни призраки — никто никого не может срубить
        Resignation,
        Timeout,
        Disconnected       // соперник по сети отключился
    }

    /// <summary>
    /// Полное состояние партии. Никакого Unity: это можно копировать, пересылать по сети,
    /// перебирать в ИИ и проверять в тестах.
    /// </summary>
    public sealed class GameState
    {
        public readonly Piece[] Cells = new Piece[64];

        /// <summary>Пассажиры троянских коней: Cargo[клетка коня]. Пусто — коня никто не занял.</summary>
        public readonly Piece[] Cargo = new Piece[64];

        public RuleSet Rules;

        /// <summary>Журнал изменений клеток для быстрой отмены хода в переборе (см. Rules.UndoMove).</summary>
        internal readonly System.Collections.Generic.List<JournalEntry> Journal =
            new System.Collections.Generic.List<JournalEntry>(32);

        internal struct JournalEntry
        {
            public int Sq;
            public Piece Cell;
            public Piece Cargo;
        }

        public Side SideToMove = Side.White;
        public int Ply;
        public int NoProgressPlies;
        public Move? LastMove;

        public GameResult Result = GameResult.Ongoing;
        public EndReason EndReason = EndReason.None;

        /// <summary>
        /// Зерно случайности партии (какие фигуры загорятся после падения короля).
        /// Одинаковое зерно — одинаковый результат, поэтому в сетевой игре его достаточно передать один раз.
        /// </summary>
        public int Seed;

        private int _nextId = 1;

        /// <summary>Счётчик id новых фигур (нужен для сохранения партии).</summary>
        internal int NextId { get => _nextId; set => _nextId = value; }

        public GameState(RuleSet rules = null)
        {
            Rules = rules ?? RuleSet.Default;
        }

        public bool IsOver => Result != GameResult.Ongoing;

        public Piece this[int sq] => Cells[sq];
        public Piece this[string square] => Cells[Sq.Parse(square)];

        public static GameState CreateStandard(RuleSet rules = null, int? seed = null)
        {
            var s = new GameState(rules) { Seed = seed ?? System.Environment.TickCount };
            PieceType[] back = s.Rules.RandomSetup ? BackRank960(Position960(s.Seed)) : StandardBackRank;

            foreach (Side side in new[] { Side.White, Side.Black })
            {
                int home = side.HomeRank();
                int pawns = home + side.Forward();
                for (int x = 0; x < 8; x++)
                {
                    s.Put(Sq.Of(x, home), side, back[x], hasMoved: false);
                    s.Put(Sq.Of(x, pawns), side, PieceType.Pawn, hasMoved: false);
                }
            }
            return s;
        }

        private static readonly PieceType[] StandardBackRank =
        {
            PieceType.Rook, PieceType.Knight, PieceType.Bishop, PieceType.Queen,
            PieceType.King, PieceType.Bishop, PieceType.Knight, PieceType.Rook
        };

        /// <summary>Номер обычной расстановки в нумерации Шахмат-960.</summary>
        public const int Standard960 = 518;

        /// <summary>
        /// Номер расстановки «Разминки» (0–959) из зерна партии. Своё перемешивание, а не System.Random:
        /// результат должен совпадать на всех платформах и версиях .NET (сетевая игра). Обычная — не выпадает.
        /// </summary>
        public static int Position960(int seed)
        {
            unchecked
            {
                uint x = (uint)seed * 0x9E3779B9u + 0x7F4A7C15u;
                x ^= x >> 16;
                x *= 0x85EBCA6Bu;
                x ^= x >> 13;
                x *= 0xC2B2AE35u;
                x ^= x >> 16;
                int n = (int)(x % 959);
                return n >= Standard960 ? n + 1 : n; // 0–959 без 518
            }
        }

        /// <summary>
        /// Задний ряд по номеру Шахмат-960 (схема Шарнагля): слон на светлом поле, слон на тёмном, ферзь,
        /// два коня, на оставшиеся три клетки — ладья, король, ладья. Номер 518 — обычная расстановка.
        /// </summary>
        public static PieceType[] BackRank960(int n)
        {
            var row = new PieceType[8];
            void PutEmpty(int index, PieceType t)
            {
                for (int x = 0; x < 8; x++)
                    if (row[x] == PieceType.None && index-- == 0)
                    {
                        row[x] = t;
                        return;
                    }
            }

            row[2 * (n % 4) + 1] = PieceType.Bishop; // светлое поле (b, d, f, h)
            n /= 4;
            row[2 * (n % 4)] = PieceType.Bishop;     // тёмное поле (a, c, e, g)
            n /= 4;
            PutEmpty(n % 6, PieceType.Queen);
            n /= 6;
            int[,] knights = { { 0, 1 }, { 0, 2 }, { 0, 3 }, { 0, 4 }, { 1, 2 }, { 1, 3 }, { 1, 4 }, { 2, 3 }, { 2, 4 }, { 3, 4 } };
            PutEmpty(knights[n, 1], PieceType.Knight); // сначала дальний — номер ближнего не сдвигается
            PutEmpty(knights[n, 0], PieceType.Knight);
            PutEmpty(0, PieceType.Rook);
            PutEmpty(0, PieceType.King);
            PutEmpty(0, PieceType.Rook);
            return row;
        }

        /// <summary>Поставить фигуру (для расстановок, тестов, редактора позиций).</summary>
        public void Put(int sq, Side side, PieceType type, PieceType original = PieceType.None, bool hasMoved = true)
        {
            Cells[sq] = new Piece
            {
                Type = type,
                Side = side,
                OriginalType = original == PieceType.None ? type : original,
                HasMoved = hasMoved,
                Id = _nextId++
            };
        }

        public void Put(string square, Side side, PieceType type, PieceType original = PieceType.None, bool hasMoved = true) =>
            Put(Sq.Parse(square), side, type, original, hasMoved);

        /// <summary>Посадить пассажира в коня на клетке knightSquare (для расстановок и тестов).</summary>
        public void PutCargo(string knightSquare, Side side, PieceType type, PieceType original = PieceType.None)
        {
            Cargo[Sq.Parse(knightSquare)] = new Piece
            {
                Type = type,
                Side = side,
                OriginalType = original == PieceType.None ? type : original,
                HasMoved = true,
                Id = _nextId++
            };
        }

        public GameState Clone()
        {
            var c = new GameState(Rules)
            {
                SideToMove = SideToMove,
                Ply = Ply,
                NoProgressPlies = NoProgressPlies,
                LastMove = LastMove,
                Result = Result,
                EndReason = EndReason,
                _nextId = _nextId,
                Seed = Seed
            };
            System.Array.Copy(Cells, c.Cells, 64);
            System.Array.Copy(Cargo, c.Cargo, 64);
            return c;
        }

        public int FindKing(Side side)
        {
            for (int sq = 0; sq < 64; sq++)
                if (Cells[sq].Type == PieceType.King && Cells[sq].Side == side)
                    return sq;
            return Sq.None;
        }

        public int CountPieces(Side side)
        {
            int n = 0;
            for (int sq = 0; sq < 64; sq++)
            {
                if (!Cells[sq].IsEmpty && Cells[sq].Side == side)
                    n++;
                if (!Cargo[sq].IsEmpty && Cargo[sq].Side == side)
                    n++;
            }
            return n;
        }

        /// <summary>Доска текстом (белые заглавными, чёрные строчными, G — призрак).</summary>
        public string ToAscii()
        {
            var sb = new StringBuilder();
            for (int y = 7; y >= 0; y--)
            {
                sb.Append((char)('1' + y)).Append(' ');
                for (int x = 0; x < 8; x++)
                    sb.Append(Cells[Sq.Of(x, y)].ToChar()).Append(' ');
                sb.AppendLine();
            }
            sb.AppendLine("  a b c d e f g h");
            return sb.ToString();
        }
    }
}
