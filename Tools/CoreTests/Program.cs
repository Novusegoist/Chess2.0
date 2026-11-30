using System;
using System.Collections.Generic;
using System.Linq;
using Chess2.Core;

// Простой набор проверок без внешних библиотек: dotnet run в этой папке.
internal static class Program
{
    private static int _failed;
    private static int _passed;

    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "puzzles")
            return MakePuzzles(args.Length > 1 ? int.Parse(args[1]) : 120,
                args.Length > 2 ? args[2] : "../../Assets/Resources/Puzzles/daily.txt");
        if (args.Length > 0 && args[0] == "versus")
            return Versus(args.Length > 1 ? int.Parse(args[1]) : 20, args.Length > 2 ? int.Parse(args[2]) : 300);
        if (args.Length > 0 && args[0] == "arena")
            return Arena(args.Length > 1 ? int.Parse(args[1]) : 10);

        Run("Стартовая позиция: 20 ходов в «Короне», 24/46 в «Хаосе»", StartPosition);
        Run("Взятие: цель слабеет на месте, атакующий не двигается", CaptureDegrades);
        Run("Полная цепочка деградации короля до исчезновения", FullChain);
        Run("Срубленный призрак уходит, атакующий встаёт на его клетку", GhostRemoved);
        Run("Призрак ходит на 1 клетку и не бьёт", GhostMoves);
        Run("Ферзь ходит как конь", QueenKnight);
        Run("Пробивание: сквозь фигуру и только раз за игру", PierceOnce);
        Run("Пробивание сквозь свои выключается настройкой", PierceOwnOption);
        Run("Пешка из коня возрождается конём", PawnRevivesOriginal);
        Run("Обычная пешка возрождается в запасной вариант (по умолчанию ферзь)", PawnFallback);
        Run("Пешка из деградации не ходит на 2 клетки", DegradedPawnNoDoubleStep);
        Run("Рокировка в обе стороны", Castling);
        Run("Режим «Мат»: нельзя оставить короля под ударом, мат = победа", CheckmateMode);
        Run("Режим «Мат»: снятие шаха ослаблением атакующей фигуры", EscapeByDegrading);
        Run("Режим «Уничтожение»: без фигур — поражение", Annihilation);
        Run("Одни призраки на доске — ничья", OnlyGhosts);
        Run("Подделанный ход отклоняется", RejectsIllegal);
        Run("Эффекты хода для UI", Effects);
        Run("IsSquareAttacked согласован с генерацией ударов (случайные партии)", AttackConsistency);
        Run("1000 случайных партий в обоих режимах доигрываются без ошибок", RandomGames);
        Run("Быстрый ход + отмена возвращают позицию точь-в-точь", UndoRestores);
        Run("Троянский конь: посадка, перевозка, высадка", TrojanRide);
        Run("Троянский конь: король и кони не садятся, в коня — только один", TrojanBoardingLimits);
        Run("Троянский конь: пассажир выпадает, когда коня ослабили", TrojanEject);
        Run("Троянский конь: пассажиру некуда выпасть — он пропадает", TrojanEjectNoRoom);
        Run("Троянский конь: пешка-пассажир возрождается на последней линии", TrojanPawnRevive);
        Run("Троянский конь: двойной прыжок раз за игру", TrojanDouble);
        Run("Троянский конь: двойной прыжок с ударом — конь остаётся на промежуточной клетке", TrojanDoubleCapture);
        Run("Троянский конь: взрыв ослабляет всех соседей, конь и пассажир исчезают", TrojanExplode);
        Run("Троянский конь: в режиме «Мат» взрыв не задевает королей, двойной прыжок даёт шах", TrojanMateMode);
        Run("«Корона»: мат — король уходит, 1–3 фигуры загораются, игра идёт", KingFallFirstMate);
        Run("«Корона»: выбор загоревшихся фигур зависит только от зерна партии", KingFallDeterministic);
        Run("«Корона»: армия без короля побеждает матом второму королю", KingFallSecondMate);
        Run("«Корона»: армия без короля проигрывает, когда фигур не осталось", KingFallAnnihilation);
        Run("«Корона»: способности только у загоревшихся фигур", KingFallAbilitiesOnlyEmpowered);
        Run("Часы: стартуют после первого хода, тикают у того, чей ход", ClockBasics);
        Run("Часы: флаг падает ровно на нуле, без контроля времени не тикают", ClockFlag);
        Run("Часы: формат времени", ClockFormat);
        Run("Сеть: хост и гость через localhost играют одну и ту же партию", NetFullGame);
        Run("Сеть: сдача, реванш со сменой цветов, отключение", NetResignRematchDisconnect);
        Run("Сеть: подключение к закрытому порту сообщает об ошибке", NetConnectFails);
        Run("Сеть: чат (кириллица, переносы, длина) и эмодзи", NetChat);
        Run("Сеть: пульс — пинг измеряется, молчание соперника = потеря связи", NetHeartbeat);
        Run("Сеть: партия поверх любого соединения (как будет со Steam)", NetCustomTransport);
        Run("Бот: мат в 1 ход", BotMateInOne);
        Run("Бот: добивает последнюю фигуру соперника", BotFinishes);
        Run("Бот: бьёт незащищённого ферзя", BotHitsQueen);
        Run("Бот: в режиме «Мат» не подставляет короля", BotLegalInMateMode);
        Run("Бот: скорость перебора", BotSpeed);
        Run("Сохранение партии: позиция, флаги, пассажиры и часы восстанавливаются точно", SaveRoundTrip);
        Run("Сохранение партии: повреждённый файл не загружается", SaveRejectsGarbage);
        Run("Прошлые партии: запись читается и повторяется ход в ход", RecordReplays);
        Run("Разминка: 960 правильных расстановок, обычная — номер 518, чёрные зеркально", WarmUpSetups);
        Run("Разминка: партии и бот работают, режим сохраняется", WarmUpPlays);
        Run("Редактор позиций: начальная расстановка как в партии, неверные позиции отклоняются", EditorPositions);
        Run("Рейтинг: победа над сильным даёт больше, ничья с равным — ноль, ниже пола не падает", EloChanges);
        Run("Разбор: взять висящего ферзя — лучший ход, пропустить — ошибка", ReviewFindsMissedQueen);
        Run("Задачи дня: файл читается, решения — допустимые ходы, день выбирается по дате", DailyPuzzlesValid);
        foreach (Lesson lesson in Tutorial.Lessons)
            Run("Урок «" + lesson.Title + "» проходится", () => LessonSolvable(lesson));

        Console.WriteLine();
        Console.WriteLine($"Итого: {_passed} прошло, {_failed} упало");
        return _failed == 0 ? 0 : 1;
    }

    // ---------- тесты ----------

    private static void StartPosition()
    {
        Eq(20, Rules.GetLegalMoves(GameState.CreateStandard()).Count, "«Корона»: как в классике, способностей нет");

        var s = GameState.CreateStandard(new RuleSet { WinCondition = WinCondition.Annihilation, AbilitiesForAll = true, TrojanKnight = false });
        var moves = Rules.GetLegalMoves(s);
        Eq(24, moves.Count, "число ходов");
        True(moves.Any(m => m.Kind == MoveKind.Pierce && m.ToString() == "a1*a7"), "a1*a7");
        True(moves.Any(m => m.ToString() == "d1-c3"), "ферзь d1-c3");
        Eq(24, Rules.GetLegalMoves(GameState.CreateStandard(
            new RuleSet { WinCondition = WinCondition.Checkmate, AbilitiesForAll = true, TrojanKnight = false })).Count, "в режиме мата тоже");

        // С троянским конём у каждого коня: 5 двойных прыжков, взрыв, и 5 соседних фигур могут в него сесть.
        var trojan = Rules.GetLegalMoves(GameState.CreateStandard(RuleSet.Chaos));
        Eq(46, trojan.Count, "с троянским конём");
        True(trojan.Any(m => m.ToString() == "b1:c3:e4"), "двойной прыжок b1-c3-e4");
        True(trojan.Any(m => m.ToString() == "a1@b1"), "ладья садится в коня");
        True(trojan.Any(m => m.ToString() == "g1!"), "взрыв");
    }

    private static void CaptureDegrades()
    {
        var s = Empty();
        s.Put("a1", Side.White, PieceType.Rook);
        s.Put("a5", Side.Black, PieceType.Knight);
        Kings(s);
        True(Rules.TryMakeMove(s, "a1", "a5"), "ход");
        Eq(PieceType.Rook, s["a1"].Type, "ладья осталась на a1");
        Eq(PieceType.Pawn, s["a5"].Type, "конь стал пешкой");
        Eq(Side.Black, s["a5"].Side, "цвет не поменялся");
        Eq(Side.Black, s.SideToMove, "ход перешёл");
    }

    private static void FullChain()
    {
        var s = Empty();
        s.Put("a1", Side.White, PieceType.Rook);
        s.Put("a8", Side.Black, PieceType.King);
        s.Put("h1", Side.White, PieceType.King);
        s.Put("h8", Side.Black, PieceType.Ghost); // чтобы у чёрных было чем ходить
        var expected = new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight, PieceType.Pawn, PieceType.Ghost };
        foreach (var t in expected)
        {
            True(Rules.TryMakeMove(s, "a1", "a8"), "удар по a8");
            Eq(t, s["a8"].Type, "a8");
            True(MoveGhostH(s), "чёрные ходят");
        }
        True(Rules.TryMakeMove(s, "a1", "a8"), "последний удар");
        Eq(PieceType.Rook, s["a8"].Type, "ладья встала на a8");
        Eq(Side.White, s["a8"].Side, "белая");
        True(s["a1"].IsEmpty, "a1 пустая");
    }

    private static void GhostRemoved()
    {
        var s = Empty();
        s.Put("d4", Side.White, PieceType.Knight);
        s.Put("e6", Side.Black, PieceType.Ghost);
        Kings(s);
        True(Rules.TryMakeMove(s, "d4", "e6"), "ход");
        Eq(PieceType.Knight, s["e6"].Type, "конь на e6");
        True(s["d4"].IsEmpty, "d4 пустая");
    }

    private static void GhostMoves()
    {
        var s = Empty();
        s.Put("d4", Side.White, PieceType.Ghost);
        s.Put("d5", Side.Black, PieceType.Pawn);
        Kings(s);
        var moves = Rules.GetLegalMovesFrom(s, Sq.Parse("d4"));
        Eq(7, moves.Count, "7 пустых соседних клеток");
        True(moves.All(m => m.Kind == MoveKind.Quiet), "без ударов");
    }

    private static void QueenKnight()
    {
        var s = Empty();
        s.Put("d4", Side.White, PieceType.Queen);
        Kings(s);
        var moves = Rules.GetLegalMovesFrom(s, Sq.Parse("d4"));
        Eq(27 + 8, moves.Count, "27 ферзевых + 8 конских");

        var off = Empty(new RuleSet { WinCondition = WinCondition.Annihilation, AbilitiesForAll = true, QueenMovesAsKnight = false });
        off.Put("d4", Side.White, PieceType.Queen);
        Kings(off);
        Eq(27, Rules.GetLegalMovesFrom(off, Sq.Parse("d4")).Count, "без коня");
    }

    private static void PierceOnce()
    {
        var s = Empty();
        s.Put("a1", Side.White, PieceType.Bishop);
        s.Put("c3", Side.Black, PieceType.Pawn);
        s.Put("e5", Side.Black, PieceType.Rook);
        s.Put("h1", Side.White, PieceType.King);
        s.Put("h8", Side.Black, PieceType.King);
        var moves = Rules.GetLegalMovesFrom(s, Sq.Parse("a1"));
        True(moves.Any(m => m.ToString() == "a1xc3"), "обычный удар");
        True(moves.Any(m => m.ToString() == "a1*e5"), "пробивание");
        True(Rules.TryMakeMove(s, new Move(Sq.Parse("a1"), Sq.Parse("e5"), MoveKind.Pierce)), "пробили");
        Eq(PieceType.Bishop, s["e5"].Type, "ладья → слон");
        Eq(PieceType.Pawn, s["c3"].Type, "экран не тронут");
        True(s["a1"].PierceUsed, "заряд потрачен");
        True(Rules.TryMakeMove(s, "h8", "g8"), "чёрные");
        True(!Rules.GetLegalMovesFrom(s, Sq.Parse("a1")).Any(m => m.Kind == MoveKind.Pierce), "второго нет");
    }

    private static void PierceOwnOption()
    {
        foreach (bool allow in new[] { true, false })
        {
            var s = Empty(new RuleSet { WinCondition = WinCondition.Annihilation, AbilitiesForAll = true, PierceThroughOwnPieces = allow });
            s.Put("a1", Side.White, PieceType.Rook);
            s.Put("a2", Side.White, PieceType.Pawn);
            s.Put("a7", Side.Black, PieceType.Pawn);
            Kings(s);
            bool has = Rules.GetLegalMoves(s).Any(m => m.ToString() == "a1*a7");
            Eq(allow, has, "сквозь свою пешку, allow=" + allow);
            Eq(allow, Rules.IsSquareAttacked(s, Sq.Parse("a7"), Side.White), "IsSquareAttacked, allow=" + allow);
        }
    }

    private static void PawnRevivesOriginal()
    {
        var s = Empty();
        s.Put("c7", Side.White, PieceType.Pawn, original: PieceType.Knight);
        Kings(s);
        True(Rules.TryMakeMove(s, "c7", "c8"), "ход");
        Eq(PieceType.Knight, s["c8"].Type, "конь вернулся");
    }

    private static void PawnFallback()
    {
        var s = Empty(new RuleSet { WinCondition = WinCondition.Annihilation, AbilitiesForAll = true, PawnPromotionFallback = PieceType.Rook });
        s.Put("c2", Side.Black, PieceType.Pawn);
        Kings(s);
        s.SideToMove = Side.Black;
        True(Rules.TryMakeMove(s, "c2", "c1"), "ход");
        Eq(PieceType.Rook, s["c1"].Type, "запасной вариант");
    }

    private static void DegradedPawnNoDoubleStep()
    {
        var s = Empty();
        s.Put("d1", Side.White, PieceType.Rook);
        s.Put("d7", Side.Black, PieceType.Knight, hasMoved: false);
        Kings(s);
        True(Rules.TryMakeMove(s, "d1", "d7"), "удар");
        var moves = Rules.GetLegalMovesFrom(s, Sq.Parse("d7"));
        Eq(1, moves.Count, "только d7-d6");
    }

    private static void Castling()
    {
        var s = Empty();
        s.Put("e1", Side.White, PieceType.King, hasMoved: false);
        s.Put("a1", Side.White, PieceType.Rook, hasMoved: false);
        s.Put("h1", Side.White, PieceType.Rook, hasMoved: false);
        s.Put("e8", Side.Black, PieceType.King);
        var ks = s.Clone();
        True(Rules.TryMakeMove(ks, "e1", "g1"), "короткая");
        Eq(PieceType.King, ks["g1"].Type, "король g1");
        Eq(PieceType.Rook, ks["f1"].Type, "ладья f1");
        True(Rules.TryMakeMove(s, "e1", "c1"), "длинная");
        Eq(PieceType.Rook, s["d1"].Type, "ладья d1");

        // В режиме мата нельзя рокироваться через битую клетку.
        var m = Empty(RuleSet.ClassicMate);
        m.Put("e1", Side.White, PieceType.King, hasMoved: false);
        m.Put("h1", Side.White, PieceType.Rook, hasMoved: false);
        m.Put("f8", Side.Black, PieceType.Rook);
        m.Put("a8", Side.Black, PieceType.King);
        True(!Rules.TryMakeMove(m, "e1", "g1"), "через f1 под ударом нельзя");
    }

    private static void CheckmateMode()
    {
        var s = Empty(RuleSet.ClassicMate);
        s.Put("h1", Side.White, PieceType.King);
        s.Put("g2", Side.White, PieceType.Pawn);
        s.Put("h2", Side.White, PieceType.Pawn);
        s.Put("a8", Side.Black, PieceType.Rook);
        s.Put("e8", Side.Black, PieceType.King);
        s.SideToMove = Side.Black;
        True(Rules.TryMakeMove(s, "a8", "a1"), "Ra1");
        Eq(GameResult.BlackWins, s.Result, "мат");
        Eq(EndReason.Checkmate, s.EndReason, "причина");

        var t = Empty(RuleSet.ClassicMate);
        t.Put("e1", Side.White, PieceType.King);
        t.Put("e2", Side.White, PieceType.Bishop);
        t.Put("e8", Side.Black, PieceType.Rook);
        t.Put("a8", Side.Black, PieceType.King);
        True(!Rules.TryMakeMove(t, "e2", "d3"), "связанный слон не ходит");
    }

    private static void EscapeByDegrading()
    {
        // Ферзь даёт шах, белый конь бьёт его — ферзь становится ладьёй на h4 и шах снят.
        var s = Empty(RuleSet.ClassicMate);
        s.Put("e1", Side.White, PieceType.King);
        s.Put("d1", Side.White, PieceType.Pawn); // закрываем d1
        s.Put("d2", Side.White, PieceType.Pawn);
        s.Put("e2", Side.White, PieceType.Pawn);
        s.Put("f1", Side.White, PieceType.Pawn);
        s.Put("f2", Side.White, PieceType.Ghost); // призрак не спасает — не бьёт
        s.Put("g2", Side.White, PieceType.Knight);
        s.Put("h4", Side.Black, PieceType.Queen);
        s.Put("a8", Side.Black, PieceType.King);
        // Ферзь h4 бьёт e1? Диагональ h4-g3-f2: f2 закрыт призраком — значит шаха нет.
        True(!Rules.IsInCheck(s, Side.White), "призрак закрывает");
        s.Cells[Sq.Parse("f2")] = default;
        True(Rules.IsInCheck(s, Side.White), "теперь шах");
        var moves = Rules.GetLegalMoves(s);
        True(moves.Any(m => m.ToString() == "g2xh4"), "можно ослабить ферзя конём");
        True(Rules.TryMakeMove(s, "g2", "h4"), "бьём");
        Eq(PieceType.Rook, s["h4"].Type, "ферзь → ладья");
        True(!Rules.IsInCheck(s, Side.White), "шах снят");
    }

    private static void Annihilation()
    {
        var s = Empty();
        s.Put("a1", Side.White, PieceType.Ghost);
        s.Put("a3", Side.Black, PieceType.Rook);
        s.SideToMove = Side.Black;
        True(Rules.TryMakeMove(s, "a3", "a1"), "рубим последнего");
        Eq(GameResult.BlackWins, s.Result, "чёрные выиграли");
        Eq(EndReason.Annihilation, s.EndReason, "причина");
    }

    private static void OnlyGhosts()
    {
        // Пешка ослабляет вражескую пешку до призрака, но у белых ещё есть пешка — игра идёт.
        var s = Empty();
        s.Put("a1", Side.White, PieceType.Ghost);
        s.Put("h8", Side.Black, PieceType.Ghost);
        s.Put("d4", Side.Black, PieceType.Pawn);
        s.Put("c3", Side.White, PieceType.Pawn);
        True(Rules.TryMakeMove(s, "c3", "d4"), "пешка бьёт пешку");
        Eq(PieceType.Ghost, s["d4"].Type, "стала призраком");
        Eq(GameResult.Ongoing, s.Result, "ещё есть пешка");

        // Одни призраки — никто никого не может срубить.
        var ghosts = Empty();
        ghosts.Put("a1", Side.White, PieceType.Ghost);
        ghosts.Put("h8", Side.Black, PieceType.Ghost);
        True(Rules.TryMakeMove(ghosts, "a1", "a2"), "ход призрака");
        Eq(GameResult.Draw, ghosts.Result, "ничья");
        Eq(EndReason.OnlyGhosts, ghosts.EndReason, "причина");
    }

    private static void RejectsIllegal()
    {
        var s = GameState.CreateStandard();
        True(!Rules.TryMakeMove(s, new Move(Sq.Parse("e2"), Sq.Parse("e5"), MoveKind.Quiet)), "e2-e5");
        True(!Rules.TryMakeMove(s, new Move(Sq.Parse("e7"), Sq.Parse("e5"), MoveKind.Quiet)), "чужой ход");
        True(!Rules.TryMakeMove(s, new Move(Sq.Parse("a1"), Sq.Parse("a7"), MoveKind.Capture)), "удар вместо пробивания");
        Eq(0, s.Ply, "ничего не сыграно");
    }

    private static void Effects()
    {
        var s = Empty();
        s.Put("a1", Side.White, PieceType.Rook);
        s.Put("a5", Side.Black, PieceType.Bishop);
        s.Put("b7", Side.Black, PieceType.Ghost);
        s.Put("b1", Side.White, PieceType.Knight);
        Kings(s);
        var fx = new List<MoveEffect>();
        Rules.TryMakeMove(s, "a1", "a5", fx);
        Eq(1, fx.Count, "один эффект");
        Eq(EffectKind.Degraded, fx[0].Kind, "Degraded");
        Eq(PieceType.Knight, fx[0].NewType, "слон → конь");
    }

    private static void AttackConsistency()
    {
        var rnd = new Random(1);
        var moves = new List<Move>();
        foreach (var rules in new[] { RuleSet.Default, RuleSet.Chaos, RuleSet.ClassicMate, new RuleSet { WinCondition = WinCondition.Annihilation, AbilitiesForAll = true, PierceThroughOwnPieces = false } })
        {
            for (int game = 0; game < 100; game++)
            {
                var s = GameState.CreateStandard(rules);
                while (!s.IsOver && s.Ply < 200)
                {
                    foreach (Side by in new[] { Side.White, Side.Black })
                    {
                        moves.Clear();
                        Rules.GeneratePseudoMoves(s, by, moves);
                        for (int sq = 0; sq < 64; sq++)
                        {
                            var p = s.Cells[sq];
                            if (p.IsEmpty || p.Side == by) continue;
                            bool gen = moves.Any(m => m.IsCapture && m.To == sq);
                            bool att = Rules.IsSquareAttacked(s, sq, by);
                            if (gen != att)
                            {
                                Fail($"рассинхрон на {Sq.Name(sq)} (by {by}): gen={gen} att={att}\n{s.ToAscii()}");
                                return;
                            }
                        }
                    }
                    var legal = Rules.GetLegalMoves(s);
                    if (legal.Count == 0) break;
                    Rules.MakeMove(s, legal[rnd.Next(legal.Count)]);
                }
            }
        }
    }

    private static void RandomGames()
    {
        var rnd = new Random(42);
        var results = new Dictionary<string, int>();
        foreach (var rules in new[] { RuleSet.Default, RuleSet.Chaos, RuleSet.ClassicMate })
        {
            for (int game = 0; game < 500; game++)
            {
                var s = GameState.CreateStandard(rules);
                int guard = 0;
                while (!s.IsOver)
                {
                    var legal = Rules.GetLegalMoves(s);
                    True(legal.Count > 0, "ходы есть, пока игра не закончилась");
                    Rules.MakeMove(s, legal[rnd.Next(legal.Count)]);
                    if (++guard > 5000) { Fail("партия не закончилась за 5000 полуходов"); return; }

                    if (rules.WinCondition != WinCondition.Annihilation)
                    {
                        // В режимах с шахом короля никогда не бьют: он либо стоит, либо ушёл после мата.
                        for (int sq = 0; sq < 64; sq++)
                            if (s.Cells[sq].Type == PieceType.Queen && s.Cells[sq].OriginalType == PieceType.King)
                            { Fail("короля ослабили в режиме с шахом\n" + s.ToAscii()); return; }
                    }
                    if (rules.WinCondition == WinCondition.Checkmate)
                    {
                        // Короля в этом режиме никогда не бьют.
                        if (s.FindKing(Side.White) < 0 || s.FindKing(Side.Black) < 0)
                        { Fail("пропал король в режиме мата\n" + s.ToAscii()); return; }
                    }
                }
                string key = $"{rules.WinCondition}/{s.Result}/{s.EndReason}";
                results[key] = results.TryGetValue(key, out int n) ? n + 1 : 1;
            }
        }
        foreach (var kv in results.OrderBy(k => k.Key))
            Console.WriteLine($"      {kv.Key}: {kv.Value}");
    }

    private static void UndoRestores()
    {
        var rnd = new Random(7);
        var moves = new List<Move>();
        foreach (var rules in new[] { RuleSet.Default, RuleSet.Chaos, RuleSet.ClassicMate })
        {
            for (int game = 0; game < 50; game++)
            {
                var s = GameState.CreateStandard(rules);
                while (!s.IsOver && s.Ply < 150)
                {
                    moves.Clear();
                    Rules.GeneratePseudoMoves(s, s.SideToMove, moves);
                    string before = Snapshot(s);
                    foreach (var m in moves)
                    {
                        var u = Rules.MakeMoveForSearch(s, m);
                        Rules.UndoMove(s, u);
                        if (Snapshot(s) != before) { Fail($"после {m} позиция изменилась"); return; }
                    }
                    var legal = Rules.GetLegalMoves(s);
                    if (Snapshot(s) != before) { Fail("GetLegalMoves изменил позицию"); return; }
                    if (legal.Count == 0) break;
                    Rules.MakeMove(s, legal[rnd.Next(legal.Count)]);
                }
            }
        }
    }

    private static void TrojanRide()
    {
        var s = Empty();
        s.Put("d4", Side.White, PieceType.Knight);
        s.Put("d3", Side.White, PieceType.Rook);
        Kings(s);
        True(Rules.TryMakeMove(s, new Move(Sq.Parse("d3"), Sq.Parse("d4"), MoveKind.Embark)), "ладья садится");
        True(s["d3"].IsEmpty, "d3 пустая");
        Eq(PieceType.Rook, s.Cargo[Sq.Parse("d4")].Type, "ладья в коне");
        Eq(3, s.CountPieces(Side.White), "пассажир считается фигурой (конь + ладья + король)");
        True(Rules.TryMakeMove(s, "h8", "g8"), "чёрные");
        True(Rules.TryMakeMove(s, new Move(Sq.Parse("d4"), Sq.Parse("f5"), MoveKind.Quiet)), "конь прыгает");
        Eq(PieceType.Rook, s.Cargo[Sq.Parse("f5")].Type, "пассажир переехал");
        True(s.Cargo[Sq.Parse("d4")].IsEmpty, "старая клетка пустая");
        True(Rules.TryMakeMove(s, "g8", "h8"), "чёрные");
        var fx = new List<MoveEffect>();
        True(Rules.TryMakeMove(s, new Move(Sq.Parse("f5"), Sq.Parse("g6"), MoveKind.Disembark), fx), "высадка");
        Eq(PieceType.Rook, s["g6"].Type, "ладья на g6");
        True(s.Cargo[Sq.Parse("f5")].IsEmpty, "конь пустой");
        Eq(EffectKind.Disembarked, fx[0].Kind, "эффект высадки");
    }

    private static void TrojanBoardingLimits()
    {
        var s = Empty();
        s.Put("d4", Side.White, PieceType.Knight);
        s.Put("e4", Side.White, PieceType.Knight);
        s.Put("d5", Side.White, PieceType.Pawn);
        s.Put("c5", Side.White, PieceType.Ghost);
        s.Put("d3", Side.White, PieceType.King);
        s.Put("h8", Side.Black, PieceType.King);
        var moves = Rules.GetLegalMoves(s);
        True(!moves.Any(m => m.Kind == MoveKind.Embark && m.From == Sq.Parse("d3")), "король не садится");
        True(!moves.Any(m => m.Kind == MoveKind.Embark && m.From == Sq.Parse("e4")), "конь в коня не садится");
        True(moves.Any(m => m.ToString() == "c5@d4"), "призрак может сесть");
        True(Rules.TryMakeMove(s, new Move(Sq.Parse("d5"), Sq.Parse("d4"), MoveKind.Embark)), "пешка села");
        True(Rules.TryMakeMove(s, "h8", "g8"), "чёрные");
        True(!Rules.GetLegalMoves(s).Any(m => m.Kind == MoveKind.Embark && m.To == Sq.Parse("d4")), "второй не влезет");
    }

    private static void TrojanEject()
    {
        var s = Empty();
        s.Put("d4", Side.White, PieceType.Knight);
        s.PutCargo("d4", Side.White, PieceType.Queen);
        s.Put("d8", Side.Black, PieceType.Rook);
        Kings(s);
        s.SideToMove = Side.Black;
        var fx = new List<MoveEffect>();
        True(Rules.TryMakeMove(s, "d8", "d4", fx), "удар по коню");
        Eq(PieceType.Pawn, s["d4"].Type, "конь → пешка");
        True(s.Cargo[Sq.Parse("d4")].IsEmpty, "трюм пуст");
        True(fx.Any(e => e.Kind == EffectKind.Ejected), "эффект выпадения");
        int landed = fx.First(e => e.Kind == EffectKind.Ejected).To;
        Eq(PieceType.Queen, s.Cells[landed].Type, "ферзь выпал рядом");
        Eq(Side.White, s.Cells[landed].Side, "свой");
    }

    private static void TrojanEjectNoRoom()
    {
        var s = Empty();
        s.Put("a1", Side.White, PieceType.Knight);
        s.PutCargo("a1", Side.White, PieceType.Rook);
        s.Put("a2", Side.White, PieceType.Pawn);
        s.Put("b2", Side.White, PieceType.Pawn);
        s.Put("b1", Side.White, PieceType.Bishop);
        s.Put("c2", Side.Black, PieceType.Knight); // бьёт a1 прыжком
        s.Put("h1", Side.White, PieceType.King);
        s.Put("h8", Side.Black, PieceType.King);
        s.SideToMove = Side.Black;
        int before = s.CountPieces(Side.White);
        True(Rules.TryMakeMove(s, "c2", "a1"), "удар");
        Eq(PieceType.Pawn, s["a1"].Type, "конь → пешка");
        Eq(before - 1, s.CountPieces(Side.White), "пассажир пропал");
    }

    private static void TrojanPawnRevive()
    {
        var s = Empty();
        s.Put("d6", Side.White, PieceType.Knight);
        s.PutCargo("d6", Side.White, PieceType.Pawn, original: PieceType.Bishop);
        Kings(s);
        True(Rules.TryMakeMove(s, new Move(Sq.Parse("d6"), Sq.Parse("d7"), MoveKind.Disembark)), "высадка на d7");
        Eq(PieceType.Pawn, s["d7"].Type, "d7 ещё не конец");
        True(Rules.TryMakeMove(s, "h8", "g8"), "чёрные");
        True(Rules.TryMakeMove(s, "d7", "d8"), "пешка идёт");
        Eq(PieceType.Bishop, s["d8"].Type, "возродилась слоном");

        var t = Empty();
        t.Put("d7", Side.White, PieceType.Knight);
        t.PutCargo("d7", Side.White, PieceType.Pawn, original: PieceType.Rook);
        Kings(t);
        True(Rules.TryMakeMove(t, new Move(Sq.Parse("d7"), Sq.Parse("d8"), MoveKind.Disembark)), "высадка сразу на d8");
        Eq(PieceType.Rook, t["d8"].Type, "возродилась ладьёй");
    }

    private static void TrojanDouble()
    {
        var s = Empty();
        s.Put("b1", Side.White, PieceType.Knight);
        Kings(s);
        var m = Rules.GetLegalMoves(s).First(x => x.ToString() == "b1:c3:e4");
        True(Rules.TryMakeMove(s, m), "двойной прыжок");
        Eq(PieceType.Knight, s["e4"].Type, "конь на e4");
        True(s["e4"].DoubleUsed, "заряд потрачен");
        True(Rules.TryMakeMove(s, "h8", "g8"), "чёрные");
        True(!Rules.GetLegalMoves(s).Any(x => x.IsDouble), "второго двойного нет");

        // Через занятые клетки прыгать нельзя.
        var t = Empty();
        t.Put("b1", Side.White, PieceType.Knight);
        t.Put("a3", Side.White, PieceType.Pawn);
        t.Put("c3", Side.White, PieceType.Pawn);
        t.Put("d2", Side.White, PieceType.Pawn);
        Kings(t);
        True(!Rules.GetLegalMoves(t).Any(x => x.IsDouble), "все промежуточные заняты");
    }

    private static void TrojanDoubleCapture()
    {
        var s = Empty();
        s.Put("b1", Side.White, PieceType.Knight);
        s.Put("e4", Side.Black, PieceType.Queen);
        Kings(s);
        var m = Rules.GetLegalMoves(s).First(x => x.Kind == MoveKind.DoubleCapture && x.To == Sq.Parse("e4"));
        True(Rules.TryMakeMove(s, m), "двойной удар");
        Eq(PieceType.Rook, s["e4"].Type, "ферзь → ладья");
        Eq(PieceType.Knight, s.Cells[m.Via].Type, "конь на промежуточной клетке " + Sq.Name(m.Via));
        True(s["b1"].IsEmpty, "b1 пустая");
    }

    private static void TrojanExplode()
    {
        var s = Empty();
        s.Put("d4", Side.White, PieceType.Knight);
        s.PutCargo("d4", Side.White, PieceType.Rook);
        s.Put("d5", Side.Black, PieceType.Queen);
        s.Put("e5", Side.Black, PieceType.Ghost);
        s.Put("c3", Side.White, PieceType.Bishop);
        s.Put("e3", Side.Black, PieceType.Knight);
        s.PutCargo("e3", Side.Black, PieceType.Pawn);
        s.Put("d6", Side.Black, PieceType.Rook); // не сосед — не задета
        s.Put("a1", Side.White, PieceType.King);
        s.Put("h8", Side.Black, PieceType.King);
        var fx = new List<MoveEffect>();
        True(Rules.TryMakeMove(s, new Move(Sq.Parse("d4"), Sq.Parse("d4"), MoveKind.Explode), fx), "взрыв");
        True(s["d4"].IsEmpty && s.Cargo[Sq.Parse("d4")].IsEmpty, "конь и пассажир исчезли");
        Eq(PieceType.Rook, s["d5"].Type, "ферзь → ладья");
        True(s["e5"].IsEmpty, "призрак ушёл");
        Eq(PieceType.Knight, s["c3"].Type, "свой слон тоже ослаб");
        Eq(PieceType.Pawn, s["e3"].Type, "вражеский конь → пешка");
        True(fx.Any(e => e.Kind == EffectKind.Ejected && e.Side == Side.Black), "из него выпала пешка");
        Eq(PieceType.Rook, s["d6"].Type, "d6 не задета");
        True(fx.Any(e => e.Kind == EffectKind.Exploded), "эффект взрыва");
    }

    private static void TrojanMateMode()
    {
        var s = Empty(RuleSet.ClassicMate);
        s.Put("d4", Side.White, PieceType.Knight);
        s.Put("e5", Side.Black, PieceType.King);
        s.Put("d5", Side.Black, PieceType.Pawn);
        s.Put("a1", Side.White, PieceType.King);
        True(Rules.TryMakeMove(s, new Move(Sq.Parse("d4"), Sq.Parse("d4"), MoveKind.Explode)), "взрыв");
        Eq(PieceType.King, s["e5"].Type, "король не задет");
        Eq(PieceType.Ghost, s["d5"].Type, "пешка задета");

        // Двойной прыжок даёт шах: королю нельзя встать туда, куда конь достаёт за два прыжка.
        var t = Empty(RuleSet.ClassicMate);
        t.Put("b1", Side.Black, PieceType.Knight);
        t.Put("h8", Side.Black, PieceType.King);
        t.Put("e5", Side.White, PieceType.King);
        True(Rules.IsSquareAttacked(t, Sq.Parse("e4"), Side.Black), "e4 под двойным прыжком");
        True(!Rules.GetLegalMoves(t).Any(m => m.ToString() == "e5-e4"), "король туда не идёт");
    }

    /// <summary>Позиция, где чёрные ставят мат ходом a8-a1 (белые: король h1, пешки g2/h2, конь h4, слон b7).</summary>
    private static GameState KingFallPosition(int seed)
    {
        var s = new GameState(RuleSet.Default) { Seed = seed };
        s.Put("h1", Side.White, PieceType.King);
        s.Put("g2", Side.White, PieceType.Pawn);
        s.Put("h2", Side.White, PieceType.Pawn);
        s.Put("h4", Side.White, PieceType.Knight);
        s.Put("b7", Side.White, PieceType.Bishop);
        s.Put("a8", Side.Black, PieceType.Rook);
        s.Put("e8", Side.Black, PieceType.King);
        s.SideToMove = Side.Black;
        return s;
    }

    private static void KingFallFirstMate()
    {
        var s = KingFallPosition(1);
        var fx = new List<MoveEffect>();
        True(Rules.TryMakeMove(s, "a8", "a1", fx), "мат ладьёй");
        Eq(GameResult.Ongoing, s.Result, "партия продолжается");
        Eq(Sq.None, s.FindKing(Side.White), "белого короля нет");
        Eq(Side.White, s.SideToMove, "ходят белые");
        True(fx.Any(e => e.Kind == EffectKind.KingFell), "эффект падения короля");
        int lit = fx.Count(e => e.Kind == EffectKind.Empowered);
        True(lit >= 1 && lit <= 2, "загорелось 1–2 из двух подходящих фигур, а не " + lit);
        True(s["h4"].Empowered || s["b7"].Empowered, "загорелся конь или слон");
        True(!s["g2"].Empowered && !s["h2"].Empowered, "пешки не загораются");
        // Армия без короля ходит без оглядки на шах.
        True(Rules.GetLegalMoves(s).Count > 0, "белым есть чем ходить");
    }

    private static void KingFallDeterministic()
    {
        string Lit(int seed)
        {
            var s = KingFallPosition(seed);
            Rules.TryMakeMove(s, "a8", "a1");
            return (s["h4"].Empowered ? "N" : "") + (s["b7"].Empowered ? "B" : "");
        }
        for (int seed = 0; seed < 20; seed++)
            Eq(Lit(seed), Lit(seed), "одно зерно — один результат, seed=" + seed);
        var variants = new HashSet<string>();
        for (int seed = 0; seed < 50; seed++)
            variants.Add(Lit(seed));
        True(variants.Count >= 2, "при разных зёрнах выбор разный");
    }

    private static void KingFallSecondMate()
    {
        var s = new GameState(RuleSet.Default);
        s.Put("a1", Side.White, PieceType.Rook);
        s.Put("c3", Side.White, PieceType.Pawn);
        s.Put("h8", Side.Black, PieceType.King);
        s.Put("g7", Side.Black, PieceType.Pawn);
        s.Put("h7", Side.Black, PieceType.Pawn);
        True(Rules.TryMakeMove(s, "a1", "a8"), "мат второму королю");
        Eq(GameResult.WhiteWins, s.Result, "армия без короля победила");
        Eq(EndReason.Checkmate, s.EndReason, "причина");
    }

    private static void KingFallAnnihilation()
    {
        var s = new GameState(RuleSet.Default);
        s.Put("a1", Side.White, PieceType.Ghost);
        s.Put("a3", Side.Black, PieceType.Rook);
        s.Put("h8", Side.Black, PieceType.King);
        s.SideToMove = Side.Black;
        True(Rules.TryMakeMove(s, "a3", "a1"), "срубили последнего");
        Eq(GameResult.BlackWins, s.Result, "чёрные победили");
        Eq(EndReason.Annihilation, s.EndReason, "причина");
    }

    private static void KingFallAbilitiesOnlyEmpowered()
    {
        var s = new GameState(RuleSet.Default);
        s.Put("d4", Side.White, PieceType.Queen);
        s.Put("a1", Side.White, PieceType.Knight);
        s.Put("h1", Side.White, PieceType.Rook);
        s.Put("h2", Side.White, PieceType.Pawn);
        s.Put("h7", Side.Black, PieceType.Pawn);
        s.Put("a8", Side.Black, PieceType.King);
        int plain = Rules.GetLegalMovesFrom(s, Sq.Parse("d4")).Count;
        True(!Rules.GetLegalMoves(s).Any(m => m.Kind == MoveKind.Pierce || m.IsDouble || m.Kind == MoveKind.Explode),
            "без огня способностей нет");

        foreach (var sq in new[] { "d4", "a1", "h1" })
        {
            var p = s.Cells[Sq.Parse(sq)];
            p.Empowered = true;
            s.Cells[Sq.Parse(sq)] = p;
        }
        Eq(plain + 8, Rules.GetLegalMovesFrom(s, Sq.Parse("d4")).Count, "загоревшийся ферзь ходит и как конь");
        True(Rules.GetLegalMoves(s).Any(m => m.ToString() == "h1*h7"), "загоревшаяся ладья пробивает");
        True(Rules.GetLegalMoves(s).Any(m => m.ToString() == "a1!"), "загоревшийся конь может взорваться");
    }

    private static void ClockBasics()
    {
        var c = new ChessClock(10);
        True(c.Enabled, "включены");
        True(!c.Tick(Side.White, 30), "до первого хода не тикают");
        Eq(600.0, c.WhiteSeconds, "белые 10:00");
        c.OnMoveMade();
        True(!c.Tick(Side.Black, 12.5), "тикают чёрные");
        Eq(587.5, c.BlackSeconds, "чёрные потратили 12.5 с");
        Eq(600.0, c.WhiteSeconds, "белые не тратили");
        True(!c.Tick(Side.White, 100), "тикают белые");
        Eq(500.0, c.WhiteSeconds, "белые потратили 100 с");
    }

    private static void ClockFlag()
    {
        var c = new ChessClock(10);
        c.OnMoveMade();
        True(!c.Tick(Side.Black, 599.9), "ещё есть время");
        True(c.Tick(Side.Black, 0.2), "флаг упал");
        Eq(0.0, c.BlackSeconds, "не уходит в минус");
        True(!c.Running, "часы остановились");
        True(!c.Tick(Side.Black, 1), "после флага не тикают");

        var off = new ChessClock(0);
        off.OnMoveMade();
        True(!off.Enabled && !off.Tick(Side.White, 1e6), "без контроля времени");
    }

    private static void ClockFormat()
    {
        Eq("10:00", ChessClock.Format(600), "10 минут");
        Eq("1:05", ChessClock.Format(64.2), "округление вверх");
        Eq("0:10", ChessClock.Format(10), "ровно 10 секунд");
        Eq("0:09.9", ChessClock.Format(9.95), "десятые");
        Eq("0:00.0", ChessClock.Format(-1), "ноль");
    }

    // ---------- сеть ----------

    /// <summary>Крутит Poll у обоих, пока не выполнится условие (или 5 секунд).</summary>
    private static bool Pump(Chess2.Core.Net.NetMatch a, List<Chess2.Core.Net.NetEvent> aEvents,
                             Chess2.Core.Net.NetMatch b, List<Chess2.Core.Net.NetEvent> bEvents, Func<bool> done)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 5000)
        {
            aEvents.AddRange(a.Poll());
            bEvents.AddRange(b.Poll());
            if (done())
                return true;
            System.Threading.Thread.Sleep(5);
        }
        return false;
    }

    private static (Chess2.Core.Net.NetMatch host, Chess2.Core.Net.NetMatch guest,
        List<Chess2.Core.Net.NetEvent> he, List<Chess2.Core.Net.NetEvent> ge) NetPair(int hostColor = 0)
    {
        var template = new Chess2.Core.Net.NetSetup { HostColorChoice = hostColor, Mode = 0, TimeMinutes = 10 };
        var host = Chess2.Core.Net.NetMatch.Host(0, template);
        var guest = Chess2.Core.Net.NetMatch.Join("127.0.0.1", ((Chess2.Core.Net.TcpTransport)host.Transport).ListenPort);
        var he = new List<Chess2.Core.Net.NetEvent>();
        var ge = new List<Chess2.Core.Net.NetEvent>();
        bool ok = Pump(host, he, guest, ge, () =>
            he.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.GameStarted) &&
            ge.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.GameStarted));
        True(ok, "обе стороны получили начало партии");
        return (host, guest, he, ge);
    }

    private static void NetFullGame()
    {
        var (host, guest, he, ge) = NetPair(hostColor: 1);
        try
        {
            Eq(host.Setup.Seed, guest.Setup.Seed, "одинаковое зерно");
            Eq(Side.Black, host.LocalSide, "хост за чёрных, как выбрал");
            Eq(Side.White, guest.LocalSide, "гость за белых");
            Eq(10, guest.Setup.TimeMinutes, "время пришло гостю");

            var hs = GameState.CreateStandard(host.Setup.BuildRules(), host.Setup.Seed);
            var gs = GameState.CreateStandard(guest.Setup.BuildRules(), guest.Setup.Seed);
            var rnd = new Random(11);
            he.Clear();
            ge.Clear();

            for (int ply = 0; ply < 80 && !hs.IsOver; ply++)
            {
                bool hostMoves = hs.SideToMove == host.LocalSide;
                var (me, meState, other, otherState, otherEvents, meEvents) = hostMoves
                    ? (host, hs, guest, gs, ge, he)
                    : (guest, gs, host, hs, he, ge);

                var legal = Rules.GetLegalMoves(meState);
                var move = legal[rnd.Next(legal.Count)];
                True(Rules.TryMakeMove(meState, move), "свой ход");
                me.SendMove(move, 500 - ply);

                int before = otherEvents.Count;
                True(Pump(me, meEvents, other, otherEvents, () => otherEvents.Count > before), "ход дошёл, ply " + ply);
                var ev = otherEvents[otherEvents.Count - 1];
                Eq(Chess2.Core.Net.NetEventKind.RemoteMove, ev.Kind, "это ход");
                Eq(500.0 - ply, ev.ClockSeconds, "время соперника");
                True(Rules.TryMakeMove(otherState, ev.Move), $"ход {move} принят у соперника");
            }
            Eq(Snapshot(hs), Snapshot(gs), "позиции у обоих совпадают");
        }
        finally
        {
            host.Close();
            guest.Close();
        }
    }

    private static void NetResignRematchDisconnect()
    {
        var (host, guest, he, ge) = NetPair(hostColor: 0);
        try
        {
            Side hostSide = host.LocalSide;
            he.Clear();
            ge.Clear();

            host.SendResign();
            True(Pump(host, he, guest, ge, () => ge.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.RemoteResigned)), "гость узнал о сдаче");

            guest.RequestRematch();
            True(Pump(host, he, guest, ge, () => he.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.RematchRequested)), "хост видит просьбу о реванше");
            True(host.RemoteWantsRematch, "флаг реванша");

            host.RequestRematch();
            True(Pump(host, he, guest, ge, () =>
                he.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.GameStarted) &&
                ge.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.GameStarted)), "реванш начался у обоих");
            Eq(hostSide.Opponent(), host.LocalSide, "хост сменил цвет");
            Eq(hostSide, guest.LocalSide, "гость сменил цвет");
            Eq(host.Setup.Seed, guest.Setup.Seed, "новое общее зерно");

            guest.Close();
            True(Pump(host, he, guest, ge, () => he.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.Disconnected)), "хост узнал об отключении");
        }
        finally
        {
            host.Close();
            guest.Close();
        }
    }

    private static void NetChat()
    {
        var (host, guest, he, ge) = NetPair();
        try
        {
            he.Clear();
            ge.Clear();
            string sent = host.SendChat("  Привет!\nХороший ход 👍  ");
            Eq("Привет! Хороший ход 👍", sent, "перенос заменён пробелом, края обрезаны");
            guest.SendEmote(7);
            True(Pump(host, he, guest, ge, () =>
                ge.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.Chat) &&
                he.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.Emote)), "сообщения дошли");
            Eq(sent, ge.First(e => e.Kind == Chess2.Core.Net.NetEventKind.Chat).Text, "текст как отправлен");
            Eq(7, he.First(e => e.Kind == Chess2.Core.Net.NetEventKind.Emote).Value, "номер эмодзи");

            Eq(Chess2.Core.Net.NetMatch.MaxChatLength, Chess2.Core.Net.NetMatch.CleanChat(new string('а', 500)).Length, "длинное обрезано");
            Eq("", host.SendChat("   \n  "), "пустое не отправляется");
        }
        finally
        {
            host.Close();
            guest.Close();
        }
    }

    private static void NetHeartbeat()
    {
        var (host, guest, he, ge) = NetPair();
        try
        {
            host.PingInterval = guest.PingInterval = 0.05;
            True(Pump(host, he, guest, ge, () => host.PingMs.HasValue && guest.PingMs.HasValue), "пинг измерен у обоих");
            True(host.PingMs.Value < 1000, "на localhost пинг маленький: " + host.PingMs + " мс");
            True(!host.Shaky && !guest.Shaky, "связь стабильна");

            // Гость «завис»: перестал отвечать (Poll не вызывается). Хост должен это заметить.
            host.ShakyAfter = 0.3;
            host.LostAfter = 0.8;
            he.Clear();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            bool sawShaky = false;
            while (sw.ElapsedMilliseconds < 5000 && !he.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.Disconnected))
            {
                he.AddRange(host.Poll());
                sawShaky |= host.Shaky;
                System.Threading.Thread.Sleep(20);
            }
            True(sawShaky, "сначала «связь нестабильна»");
            var lost = he.FirstOrDefault(e => e.Kind == Chess2.Core.Net.NetEventKind.Disconnected);
            Eq("Связь с соперником потеряна", lost.Text, "потом — потеря связи");
            True(sw.ElapsedMilliseconds < 3000, "заметил быстро: " + sw.ElapsedMilliseconds + " мс");
        }
        finally
        {
            host.Close();
            guest.Close();
        }
    }

    /// <summary>Соединение «в памяти»: две очереди. Так же устроен Steam-транспорт — сообщения приходят снаружи.</summary>
    private sealed class MemoryTransport : Chess2.Core.Net.INetTransport
    {
        public MemoryTransport Other;
        public readonly Queue<string> Inbox = new Queue<string>();
        public Chess2.Core.Net.TransportStatus Status { get; set; } = Chess2.Core.Net.TransportStatus.Connected;
        public string Error => null;
        public bool Send(string line)
        {
            if (Status != Chess2.Core.Net.TransportStatus.Connected) return false;
            Other.Inbox.Enqueue(line);
            return true;
        }
        public bool TryReceive(out string line)
        {
            if (Inbox.Count > 0) { line = Inbox.Dequeue(); return true; }
            line = null;
            return false;
        }
        public void Close()
        {
            Status = Chess2.Core.Net.TransportStatus.Closed;
            Other.Status = Chess2.Core.Net.TransportStatus.Closed;
        }
        public void Dispose() => Close();
    }

    private static void NetCustomTransport()
    {
        var a = new MemoryTransport();
        var b = new MemoryTransport { Other = a };
        a.Other = b;
        var host = Chess2.Core.Net.NetMatch.Create(Chess2.Core.Net.NetRole.Host, a,
            new Chess2.Core.Net.NetSetup { HostColorChoice = 0, TimeMinutes = 15 });
        var guest = Chess2.Core.Net.NetMatch.Create(Chess2.Core.Net.NetRole.Guest, b);
        var he = new List<Chess2.Core.Net.NetEvent>();
        var ge = new List<Chess2.Core.Net.NetEvent>();
        True(Pump(host, he, guest, ge, () =>
            he.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.GameStarted) &&
            ge.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.GameStarted)), "партия началась");
        Eq(15, guest.Setup.TimeMinutes, "настройки дошли");

        var hs = GameState.CreateStandard(host.Setup.BuildRules(), host.Setup.Seed);
        var gs = GameState.CreateStandard(guest.Setup.BuildRules(), guest.Setup.Seed);
        True(Rules.TryMakeMove(hs, "e2", "e4"), "ход хоста");
        host.SendMove(hs.LastMove.Value, 899);
        ge.Clear();
        True(Pump(host, he, guest, ge, () => ge.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.RemoteMove)), "ход дошёл");
        True(Rules.TryMakeMove(gs, ge.First(e => e.Kind == Chess2.Core.Net.NetEventKind.RemoteMove).Move), "ход принят");
        Eq(Snapshot(hs), Snapshot(gs), "позиции совпадают");

        b.Close();
        True(Pump(host, he, guest, ge, () => he.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.Disconnected)), "закрытие замечено");
    }

    private static void NetConnectFails()
    {
        // Берём свободный порт и сразу закрываем — подключаться некуда.
        var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        probe.Start();
        int port = ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        var guest = Chess2.Core.Net.NetMatch.Join("127.0.0.1", port);
        var events = new List<Chess2.Core.Net.NetEvent>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 5000 && events.Count == 0)
        {
            events.AddRange(guest.Poll());
            System.Threading.Thread.Sleep(10);
        }
        True(events.Any(e => e.Kind == Chess2.Core.Net.NetEventKind.Disconnected), "событие отключения");
        True(!string.IsNullOrEmpty(guest.Transport.Error), "есть текст ошибки: " + guest.Transport.Error);
        guest.Close();
    }

    private static string Snapshot(GameState s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var p in s.Cells)
            sb.Append($"{(int)p.Type}{(int)p.Side}{(int)p.OriginalType}{(p.HasMoved ? 1 : 0)}{(p.PierceUsed ? 1 : 0)}{(p.DoubleUsed ? 1 : 0)}#{p.Id};");
        foreach (var p in s.Cargo)
            sb.Append($"{(int)p.Type}{(int)p.Side}#{p.Id};");
        sb.Append($"{s.SideToMove}|{s.Ply}|{s.NoProgressPlies}|{s.LastMove}|{s.Result}|{s.EndReason}");
        return sb.ToString();
    }

    private static void BotMateInOne()
    {
        foreach (var level in new[] { BotDifficulty.Medium, BotDifficulty.Hard, BotDifficulty.Expert })
        {
            var s = Empty(RuleSet.ClassicMate);
            s.Put("h1", Side.White, PieceType.King);
            s.Put("g2", Side.White, PieceType.Pawn);
            s.Put("h2", Side.White, PieceType.Pawn);
            s.Put("a8", Side.Black, PieceType.Rook);
            s.Put("e8", Side.Black, PieceType.King);
            s.Put("e7", Side.Black, PieceType.Pawn);
            s.SideToMove = Side.Black;
            var m = new Bot(level, seed: 1).FindBestMove(s);
            Eq("a8-a1", m?.ToString(), "мат ладьёй, " + level);
        }
    }

    private static void BotFinishes()
    {
        var s = Empty();
        s.Put("a1", Side.White, PieceType.Rook);
        s.Put("c3", Side.White, PieceType.King);
        s.Put("a8", Side.Black, PieceType.Ghost);
        var m = new Bot(BotDifficulty.Hard, seed: 1).FindBestMove(s);
        Eq("a1xa8", m?.ToString(), "добить призрака");
    }

    private static void BotHitsQueen()
    {
        var s = Empty();
        s.Put("b1", Side.White, PieceType.King);
        s.Put("h1", Side.White, PieceType.Rook);
        s.Put("h7", Side.Black, PieceType.Queen);
        s.Put("a8", Side.Black, PieceType.King);
        s.Put("a7", Side.Black, PieceType.Pawn);
        s.Put("b7", Side.Black, PieceType.Pawn);
        var m = new Bot(BotDifficulty.Hard, seed: 1).FindBestMove(s);
        Eq("h1xh7", m?.ToString(), "ослабить ферзя");
    }

    private static void BotLegalInMateMode()
    {
        var rnd = new Random(3);
        var bot = new Bot(new BotSettings { MaxDepth = 2, TimeLimitMs = 200, QuiescenceDepth = 2 }, seed: 5);
        for (int game = 0; game < 10; game++)
        {
            var s = GameState.CreateStandard(RuleSet.ClassicMate);
            while (!s.IsOver && s.Ply < 120)
            {
                Move? m = s.SideToMove == Side.White ? bot.FindBestMove(s) : RandomMove(s, rnd);
                if (m == null) break;
                if (!Rules.TryMakeMove(s, m.Value)) { Fail($"бот выбрал запрещённый ход {m}\n{s.ToAscii()}"); return; }
            }
        }
    }

    private static Move? RandomMove(GameState s, Random rnd)
    {
        var legal = Rules.GetLegalMoves(s);
        return legal.Count == 0 ? (Move?)null : legal[rnd.Next(legal.Count)];
    }

    private static void BotSpeed()
    {
        foreach (var level in new[] { BotDifficulty.Easy, BotDifficulty.Medium, BotDifficulty.Hard, BotDifficulty.Expert })
        {
            var s = GameState.CreateStandard();
            Rules.TryMakeMove(s, "e2", "e4");
            Rules.TryMakeMove(s, "e7", "e5");
            var bot = new Bot(level, seed: 2);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var m = bot.FindBestMove(s);
            sw.Stop();
            Console.WriteLine($"      {level,-7} ход {m}  глубина {bot.LastDepth}  узлов {bot.LastNodes,9:N0}  {sw.ElapsedMilliseconds} мс  оценка {bot.LastScore}");
            True(sw.ElapsedMilliseconds < bot.Settings.TimeLimitMs + 300, "уложился во время");
        }
    }

    /// <summary>Турнир уровней: dotnet run -- arena [партий на пару]</summary>
    private static int Arena(int gamesPerPair)
    {
        var levels = new[] { BotDifficulty.Easy, BotDifficulty.Medium, BotDifficulty.Hard };
        foreach (var rules in new[] { RuleSet.Default, RuleSet.Chaos, RuleSet.ClassicMate })
        {
            Console.WriteLine($"=== Режим {rules.WinCondition}");
            for (int a = 0; a < levels.Length; a++)
            for (int b = a + 1; b < levels.Length; b++)
            {
                int winA = 0, winB = 0, draw = 0;
                for (int g = 0; g < gamesPerPair; g++)
                {
                    // Чтобы не ждать вечность, режем время, но глубину оставляем как у уровня.
                    var sa = BotSettings.For(levels[a]); sa.TimeLimitMs = Math.Min(sa.TimeLimitMs, 150);
                    var sb = BotSettings.For(levels[b]); sb.TimeLimitMs = Math.Min(sb.TimeLimitMs, 150);
                    var botA = new Bot(sa, seed: 100 + g);
                    var botB = new Bot(sb, seed: 200 + g);
                    bool aWhite = g % 2 == 0;
                    var s = GameState.CreateStandard(rules);
                    while (!s.IsOver && s.Ply < 300)
                    {
                        bool aTurn = (s.SideToMove == Side.White) == aWhite;
                        var m = (aTurn ? botA : botB).FindBestMove(s);
                        if (m == null) break;
                        Rules.MakeMove(s, m.Value);
                    }
                    if (s.Result == GameResult.Draw || s.Result == GameResult.Ongoing) draw++;
                    else if ((s.Result == GameResult.WhiteWins) == aWhite) winA++;
                    else winB++;
                }
                Console.WriteLine($"{levels[a]} vs {levels[b]}: {winA} : {winB}, ничьих {draw}");
            }
        }
        return 0;
    }

    /// <summary>
    /// Новый бот против старого (BotV1) с одинаковым временем на ход:
    /// dotnet run -- versus [пар партий] [мс на ход]. Каждая пара — одно и то же случайное начало,
    /// новый бот играет его и белыми, и чёрными.
    /// </summary>
    private static int Versus(int pairs, int ms)
    {
        foreach (var rules in new[] { RuleSet.Default, RuleSet.Chaos })
        {
            int win = 0, loss = 0, draw = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int g = 0; g < pairs * 2; g++)
            {
                bool newWhite = g % 2 == 0;
                var settings = new BotSettings { MaxDepth = 64, TimeLimitMs = ms, QuiescenceDepth = 8 };
                var fresh = new Bot(settings, seed: 1);
                var old = new Chess2.Core.V1.BotV1(settings, seed: 1);
                var s = GameState.CreateStandard(rules, seed: 1000 + g / 2);

                // Одинаковое случайное начало для обеих партий пары: 4 полухода.
                var rnd = new Random(7000 + g / 2);
                for (int i = 0; i < 4 && !s.IsOver; i++)
                {
                    var moves = Rules.GetLegalMoves(s);
                    Rules.MakeMove(s, moves[rnd.Next(moves.Count)]);
                }

                while (!s.IsOver && s.Ply < 240)
                {
                    bool newTurn = (s.SideToMove == Side.White) == newWhite;
                    Move? m = newTurn ? fresh.FindBestMove(s) : old.FindBestMove(s);
                    if (m == null) break;
                    Rules.MakeMove(s, m.Value);
                }
                GameResult result = s.Result;
                if (result == GameResult.Ongoing)
                {
                    // Партия упёрлась в лимит — присуждаем по материалу (перевес от «ладьи без пешки»).
                    int diff = Material(s, Side.White) - Material(s, Side.Black);
                    result = diff >= 300 ? GameResult.WhiteWins : diff <= -300 ? GameResult.BlackWins : GameResult.Draw;
                }
                if (result == GameResult.Draw) draw++;
                else if ((result == GameResult.WhiteWins) == newWhite) win++;
                else loss++;
            }
            double score = (win + draw * 0.5) / (pairs * 2.0);
            Console.WriteLine($"{rules.WinCondition}: новый {win} : {loss} старый, ничьих {draw}  "
                              + $"(очки нового {score:P0}, {sw.Elapsed.TotalSeconds:0} с)");
        }
        return 0;
    }

    /// <summary>
    /// Генератор задач дня: dotnet run -- puzzles [сколько] [файл].
    /// Боты играют партии («Корона» и «Хаос»); в каждой позиции ищем ход, который заметно лучше всех остальных
    /// (выигрыш от 2,5 пешки, второй по силе ход хуже лучшего на 2,5 пешки). Всё детерминировано.
    /// </summary>
    private static int MakePuzzles(int count, string outPath)
    {
        var analysis = new BotSettings { MaxDepth = 3, TimeLimitMs = 600_000, QuiescenceDepth = 6 };
        var player = new BotSettings { MaxDepth = 2, TimeLimitMs = 600_000, QuiescenceDepth = 4, EvalNoise = 60 };
        // Партии разбираются параллельно на всех ядрах; результат не зависит от порядка —
        // берём задачи по возрастанию номера партии, поэтому файл всегда одинаковый.
        var found = new System.Collections.Concurrent.ConcurrentDictionary<int, Puzzle>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int batch = Environment.ProcessorCount * 4;
        for (int from = 0; from < 20_000; from += batch)
        {
            System.Threading.Tasks.Parallel.For(from, from + batch, g =>
            {
                Puzzle p = PuzzleFromGame(g, analysis, player);
                if (p != null)
                    found[g] = p;
            });
            Console.WriteLine($"партий {from + batch}, задач {found.Count}/{count} ({sw.Elapsed.TotalSeconds:0} с)");
            if (found.Count >= count)
                break;
        }
        var puzzles = new List<Puzzle>();
        int[] themes = new int[3];
        foreach (int g in found.Keys.OrderBy(k => k).Take(count))
        {
            puzzles.Add(found[g]);
            themes[(int)found[g].Theme]++;
        }

        // Перемешиваем детерминированно, чтобы темы чередовались.
        var order = new Random(12345);
        for (int i = puzzles.Count - 1; i > 0; i--)
        {
            int j = order.Next(i + 1);
            (puzzles[i], puzzles[j]) = (puzzles[j], puzzles[i]);
        }

        var sb = new System.Text.StringBuilder();
        foreach (Puzzle p in puzzles)
            sb.Append(DailyPuzzles.Serialize(p)).Append(DailyPuzzles.Separator).Append('\n');
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(outPath)));
        System.IO.File.WriteAllText(outPath, sb.ToString());
        Console.WriteLine($"Готово: {puzzles.Count} задач (мат {themes[0]}, способности {themes[1]}, материал {themes[2]}) → {System.IO.Path.GetFullPath(outPath)}");
        return 0;
    }

    private static Puzzle PuzzleFromGame(int g, BotSettings analysis, BotSettings player)
    {
        RuleSet rules = g % 3 == 2 ? RuleSet.Chaos : RuleSet.Default;
        var s = GameState.CreateStandard(rules, seed: 50_000 + g);
        var white = new Bot(player, seed: g * 2 + 1);
        var black = new Bot(player, seed: g * 2 + 2);
        var rnd = new Random(g);
        for (int i = 0; i < 2; i++)
        {
            var opening = Rules.GetLegalMoves(s);
            Rules.MakeMove(s, opening[rnd.Next(opening.Count)]);
        }
        while (!s.IsOver && s.Ply < 140)
        {
            if (s.Ply >= 12 && TryPuzzle(s, analysis, out Puzzle p))
                return p; // одна задача с партии — чтобы задачи были разными
            Move? m = (s.SideToMove == Side.White ? white : black).FindBestMove(s);
            if (m == null)
                break;
            Rules.MakeMove(s, m.Value);
        }
        return null;
    }

    private static bool TryPuzzle(GameState s, BotSettings analysis, out Puzzle puzzle)
    {
        puzzle = null;
        Side side = s.SideToMove;
        var legal = Rules.GetLegalMoves(s);
        if (legal.Count < 4)
            return false;

        // Быстрая проверка: есть ли вообще что-то сильно лучшее текущего материала.
        int material = Material(s, side) - Material(s, side.Opponent());
        if (material < -150)
            return false; // вероятно, просто отыгрыш только что потерянного
        var bot = new Bot(analysis, seed: 1);
        bot.FindBestMove(s);
        if (bot.LastScore < material + 250)
            return false;

        // Полная проверка: оценка каждого хода.
        var scored = new List<(Move move, int score)>();
        foreach (Move m in legal)
            scored.Add((m, GameAnalysis.ScoreAfter(s, m, analysis)));
        scored.Sort((x, y) => y.score.CompareTo(x.score));
        int best = scored[0].score;
        if (best < material + 250 || best - scored[1].score < 250 || best < 0)
            return false;

        puzzle = new Puzzle { State = s.Clone() };
        foreach (var (move, score) in scored)
            if (score >= best - 60)
                puzzle.Solutions.Add(move);
        if (puzzle.Solutions.Count > 2)
            return false; // слишком много «правильных» ответов — неинтересно

        // Тема: мат / способность / материал.
        Move first = puzzle.Solutions[0];
        var after = s.Clone();
        var effects = new List<MoveEffect>();
        Rules.TryMakeMove(after, first, effects);
        bool mate = effects.Exists(e => e.Kind == EffectKind.KingFell)
                    || (after.IsOver && (after.Result == GameResult.WhiteWins) == (side == Side.White));
        bool ability = first.Kind == MoveKind.Pierce || first.IsDouble || first.Kind == MoveKind.Explode
                       || first.Kind == MoveKind.Embark || first.Kind == MoveKind.Disembark
                       || (s.Cells[first.From].Type == PieceType.Queen && Rules.HasAbility(s, s.Cells[first.From])
                           && IsKnightJump(first));
        puzzle.Theme = mate ? PuzzleTheme.Mate : ability ? PuzzleTheme.Ability : PuzzleTheme.Material;
        return true;
    }

    private static bool IsKnightJump(Move m)
    {
        int dx = Math.Abs(Sq.X(m.From) - Sq.X(m.To)), dy = Math.Abs(Sq.Y(m.From) - Sq.Y(m.To));
        return (dx == 1 && dy == 2) || (dx == 2 && dy == 1);
    }

    private static int Material(GameState s, Side side)
    {
        int[] value = { 0, 40, 100, 310, 330, 500, 950, 1000 }; // None, Ghost, Pawn, Knight, Bishop, Rook, Queen, King
        int sum = 0;
        for (int sq = 0; sq < 64; sq++)
        {
            if (!s.Cells[sq].IsEmpty && s.Cells[sq].Side == side) sum += value[(int)s.Cells[sq].Type];
            if (!s.Cargo[sq].IsEmpty && s.Cargo[sq].Side == side) sum += value[(int)s.Cargo[sq].Type];
        }
        return sum;
    }

    // ---------- помощники ----------

    private static GameState Empty(RuleSet rules = null) => new GameState(rules ?? RuleSet.Chaos);

    private static void Kings(GameState s)
    {
        s.Put("h1", Side.White, PieceType.King);
        s.Put("h8", Side.Black, PieceType.King);
    }

    private static bool MoveGhostH(GameState s)
    {
        string from = s["h8"].IsEmpty ? "g8" : "h8";
        string to = from == "h8" ? "g8" : "h8";
        return Rules.TryMakeMove(s, from, to);
    }

    private static void ReviewFindsMissedQueen()
    {
        var s = new GameState(RuleSet.Default);
        s.Put("h1", Side.White, PieceType.King);
        s.Put("a1", Side.White, PieceType.Rook);
        s.Put("h8", Side.Black, PieceType.King);
        s.Put("a5", Side.Black, PieceType.Queen);

        Move take = Rules.GetLegalMoves(s).First(m => m.From == Sq.Parse("a1") && m.To == Sq.Parse("a5"));
        MoveReview good = GameAnalysis.Review(s, take);
        Eq(MoveQuality.Best, good.Quality, "взять ферзя");

        Move idle = Rules.GetLegalMoves(s).First(m => m.From == Sq.Parse("h1") && m.To == Sq.Parse("g1"));
        MoveReview bad = GameAnalysis.Review(s, idle);
        True(bad.Quality == MoveQuality.Mistake || bad.Quality == MoveQuality.Blunder,
            "пропустить ферзя — ошибка или зевок, а не " + bad.Quality + " (потеря " + bad.Loss + ")");
        True(bad.Best.HasValue && bad.Best.Value.To == Sq.Parse("a5"), "бот советует бить на a5");
    }

    private static void DailyPuzzlesValid()
    {
        Eq(0, DailyPuzzles.IndexFor(DailyPuzzles.Epoch, 365), "1 января 2026 — задача 0");
        Eq(364, DailyPuzzles.IndexFor(DailyPuzzles.Epoch.AddDays(-1), 365), "день до начала — последняя задача");
        Eq(1, DailyPuzzles.IndexFor(DailyPuzzles.Epoch.AddDays(366), 365), "через год — по кругу");

        string path = System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources/Puzzles/daily.txt");
        if (!System.IO.File.Exists(path))
        {
            Fail("нет файла задач " + System.IO.Path.GetFullPath(path));
            return;
        }
        var puzzles = DailyPuzzles.Parse(System.IO.File.ReadAllText(path));
        True(puzzles.Count >= 30, "задач хотя бы на месяц: " + puzzles.Count);
        foreach (Puzzle p in puzzles)
        {
            True(!p.State.IsOver, "позиция не закончена");
            var legal = Rules.GetLegalMoves(p.State);
            foreach (Move m in p.Solutions)
                True(legal.Exists(x => x.SameAs(m)), "решение — допустимый ход: " + m);
            // Сериализация туда-обратно не теряет решений.
            var back = DailyPuzzles.Parse(DailyPuzzles.Serialize(p) + DailyPuzzles.Separator + "\n");
            Eq(1, back.Count, "задача читается обратно");
            Eq(p.Solutions.Count, back[0].Solutions.Count, "число решений");
        }
    }

    private static void SaveRoundTrip()
    {
        foreach (RuleSet rules in new[] { RuleSet.Default, RuleSet.Chaos })
        {
            for (int game = 0; game < 6; game++)
            {
                var rnd = new Random(100 + game);
                GameState s = GameState.CreateStandard(rules, seed: 7 + game);
                for (int ply = 0; ply < 120 && !s.IsOver; ply++)
                {
                    var moves = Rules.GetLegalMoves(s);
                    if (moves.Count == 0)
                        break;
                    True(Rules.TryMakeMove(s, moves[rnd.Next(moves.Count)]), "ход");
                    if (ply % 15 != 14)
                        continue;

                    var saved = new SavedGame
                    {
                        State = s, VsBot = true, BotSide = Side.White, Difficulty = BotDifficulty.Hard,
                        TimeMinutes = 15, WhiteSeconds = 612.25, BlackSeconds = 1.0 / 3
                    };
                    string text = saved.Serialize();
                    True(SavedGame.TryParse(text, out SavedGame back), "прочиталось");
                    if (back == null)
                        return;
                    Eq(text, back.Serialize(), "сохранение после загрузки то же самое");
                    Eq(s.ToAscii(), back.State.ToAscii(), "доска");
                    Eq(Rules.GetLegalMoves(s).Count, Rules.GetLegalMoves(back.State).Count, "ходы те же");
                    Eq(1.0 / 3, back.BlackSeconds, "время чёрных до долей секунды");
                    Eq(BotDifficulty.Hard, back.Difficulty, "сложность");
                    Eq(rules.WinCondition, back.State.Rules.WinCondition, "режим");
                }
            }
        }
    }

    private static void RecordReplays()
    {
        foreach (RuleSet rules in new[] { RuleSet.Default, RuleSet.Chaos })
        {
            for (int game = 0; game < 8; game++)
            {
                var rnd = new Random(300 + game);
                GameState s = GameState.CreateStandard(rules, seed: 40 + game);
                // Половина партий — «продолженные»: запись начинается с середины.
                int skip = game % 2 == 0 ? 0 : 10;
                var positions = new List<GameState>();
                for (int ply = 0; ply < 400 && !s.IsOver; ply++)
                {
                    if (ply >= skip)
                        positions.Add(s.Clone());
                    var moves = Rules.GetLegalMoves(s);
                    if (moves.Count == 0)
                        break;
                    True(Rules.TryMakeMove(s, moves[rnd.Next(moves.Count)]), "ход");
                }
                if (!s.IsOver)
                    Rules.EndGame(s, Side.White, EndReason.Resignation); // сдача — не ход

                GameRecord rec = GameRecord.FromPositions(positions, s);
                True(rec != null, "запись собрана");
                if (rec == null)
                    return;
                rec.Date = new DateTime(2026, 11, 28, 15, 30, 0);
                rec.Opponent = RecordOpponent.Bot;
                rec.PlayerSide = Side.Black;
                string text = rec.Serialize();
                True(GameRecord.TryParse(text, out GameRecord back), "прочиталась");
                if (back == null)
                    return;
                Eq(text, back.Serialize(), "запись после чтения та же");

                // Код для друга: туда-обратно, в том числе разорванный мессенджером на строки и с текстом вокруг.
                string code = rec.ToCode();
                True(code.Length < 4000, "код влезает в сообщение (до 4096 символов): " + code.Length);
                True(GameRecord.TryFromCode(code, out GameRecord fromCode), "код читается");
                Eq(text, fromCode?.Serialize(), "код — та же партия");
                string chopped = "Смотри партию: " + code.Substring(0, 40) + "\n" + code.Substring(40, 30) + " \r\n" + code.Substring(70) + " — ну как?";
                True(GameRecord.TryFromCode(chopped, out _), "код с переносами и текстом вокруг");
                True(!GameRecord.TryFromCode(code.Substring(0, code.Length / 2), out _), "обрезанный код не читается");
                Eq(rec.Date, back.Date, "дата");

                List<GameState> replay = back.Replay();
                Eq(positions.Count + 1, replay.Count, "число позиций");
                for (int i = 0; i < positions.Count && i < replay.Count; i++)
                    Eq(positions[i].ToAscii(), replay[i].ToAscii(), "позиция " + i);
                GameState last = replay[replay.Count - 1];
                Eq(s.ToAscii(), last.ToAscii(), "последняя позиция");
                Eq(s.Result, last.Result, "итог");
                Eq(s.EndReason, last.EndReason, "причина");
            }
        }
        True(!GameRecord.TryParse("", out _), "пустая");
        True(!GameRecord.TryFromCode("ASHC1:!!!", out _), "мусор вместо кода");
        True(!GameRecord.TryFromCode("привет", out _), "нет кода");
        True(!GameRecord.TryParse("record 1 0 0 0 0 0 0", out _), "без позиции");
    }

    private static void EloChanges()
    {
        Eq(0, Elo.Change(1000, 1000, 0.5, 50), "ничья с равным");
        Eq(20, Elo.Change(1000, 1000, 1, 0), "победа над равным в начале (K=40)");
        Eq(12, Elo.Change(1000, 1000, 1, 30), "победа над равным потом (K=24)");
        Eq(-12, Elo.Change(1000, 1000, 0, 30), "поражение от равного");
        True(Elo.Change(1000, 1800, 1, 30) > Elo.Change(1000, 600, 1, 30), "победа над мастером ценнее");
        True(Elo.Change(1000, 600, 0, 30) < Elo.Change(1000, 1800, 0, 30), "поражение от новичка обиднее");
        Eq(-5, Elo.Change(Elo.Floor + 5, Elo.Floor + 5, 0, 0), "ниже пола не падает: только до 100");
        for (BotDifficulty d = BotDifficulty.Easy; d < BotDifficulty.Expert; d++)
            True(Elo.BotRating(d) < Elo.BotRating(d + 1), "уровни бота по возрастанию");
    }

    private static void WarmUpSetups()
    {
        PieceType[] std = GameState.BackRank960(GameState.Standard960);
        Eq("RNBQKBNR", string.Concat(std.Select(Letter)), "518 — обычная расстановка");

        var seen = new HashSet<string>();
        for (int n = 0; n < 960; n++)
        {
            PieceType[] r = GameState.BackRank960(n);
            string key = string.Concat(r.Select(Letter));
            seen.Add(key);
            int b1 = Array.IndexOf(r, PieceType.Bishop), b2 = Array.LastIndexOf(r, PieceType.Bishop);
            int k = Array.IndexOf(r, PieceType.King), r1 = Array.IndexOf(r, PieceType.Rook), r2 = Array.LastIndexOf(r, PieceType.Rook);
            bool ok = r.Count(t => t == PieceType.Knight) == 2 && r.Count(t => t == PieceType.Queen) == 1
                      && b1 != b2 && (b1 + b2) % 2 == 1 && r1 < k && k < r2 && r.All(t => t != PieceType.None);
            if (!ok)
            {
                True(false, "неправильная расстановка №" + n + ": " + key);
                return;
            }
        }
        Eq(960, seen.Count, "все 960 разные");

        var numbers = new HashSet<int>();
        for (int seed = -500; seed < 3000; seed++)
        {
            int n = GameState.Position960(seed);
            True(n >= 0 && n < 960 && n != GameState.Standard960, "номер в пределах и не обычный: " + n);
            numbers.Add(n);
        }
        True(numbers.Count > 900, "выпадают почти все расстановки: " + numbers.Count);
        Eq(GameState.Position960(12345), GameState.Position960(12345), "одно зерно — одна расстановка");

        var rules = new RuleSet { RandomSetup = true };
        GameState s = GameState.CreateStandard(rules, seed: 777);
        for (int x = 0; x < 8; x++)
        {
            Eq(s.Cells[Sq.Of(x, 0)].Type, s.Cells[Sq.Of(x, 7)].Type, "чёрные зеркально, вертикаль " + x);
            Eq(PieceType.Pawn, s.Cells[Sq.Of(x, 1)].Type, "белые пешки");
            Eq(PieceType.Pawn, s.Cells[Sq.Of(x, 6)].Type, "чёрные пешки");
        }
        Eq(string.Concat(GameState.BackRank960(GameState.Position960(777)).Select(Letter)),
           string.Concat(Enumerable.Range(0, 8).Select(x => Letter(s.Cells[Sq.Of(x, 0)].Type))), "расстановка из зерна");
        True(!GameState.CreateStandard(RuleSet.Default, seed: 777).ToAscii().Equals(s.ToAscii()), "без разминки — обычная");
    }

    private static char Letter(PieceType t) => t switch
    {
        PieceType.King => 'K', PieceType.Queen => 'Q', PieceType.Rook => 'R', PieceType.Bishop => 'B',
        PieceType.Knight => 'N', _ => '.'
    };

    private static void WarmUpPlays()
    {
        foreach (RuleSet baseRules in new[] { RuleSet.Default, RuleSet.Chaos })
        {
            baseRules.RandomSetup = true;
            for (int game = 0; game < 10; game++)
            {
                var rnd = new Random(900 + game);
                GameState s = GameState.CreateStandard(baseRules, seed: 4000 + game);
                for (int ply = 0; ply < 200 && !s.IsOver; ply++)
                {
                    var moves = Rules.GetLegalMoves(s);
                    if (moves.Count == 0)
                        break;
                    True(Rules.TryMakeMove(s, moves[rnd.Next(moves.Count)]), "ход");
                }
            }
        }

        var rules = new RuleSet { RandomSetup = true };
        GameState start = GameState.CreateStandard(rules, seed: 31337);
        var bot = new Bot(BotSettings.For(BotDifficulty.Medium), seed: 1);
        Move? m = bot.FindBestMove(start.Clone());
        True(m != null && Rules.GetLegalMoves(start).Exists(x => x.SameAs(m.Value)), "бот находит допустимый ход");

        string text = new SavedGame { State = start }.Serialize();
        True(SavedGame.TryParse(text, out SavedGame back), "сохранение читается");
        True(back != null && back.State.Rules.RandomSetup, "режим «Разминка» сохраняется");
        Eq(start.ToAscii(), back?.State.ToAscii(), "расстановка сохраняется");
        True(SavedGame.TryParse(text.Replace(" 1\nstate", "\nstate"), out SavedGame old) && !old.State.Rules.RandomSetup,
             "старое сохранение без поля читается");
    }

    private static void EditorPositions()
    {
        // Расставили начальную позицию руками — ходов столько же, как в обычной партии (с рокировками потом).
        GameState std = GameState.CreateStandard(RuleSet.Default, seed: 1);
        GameState e = PositionEditor.Empty(RuleSet.Default, 1);
        for (int sq = 0; sq < 64; sq++)
            if (!std.Cells[sq].IsEmpty)
                PositionEditor.Set(e, sq, std.Cells[sq].Side, std.Cells[sq].Type);
        Eq(null, PositionEditor.Problem(e), "начальная позиция подходит");
        Eq(std.ToAscii(), e.ToAscii(), "та же доска");
        Eq(Rules.GetLegalMoves(std).Count, Rules.GetLegalMoves(e).Count, "те же ходы (пешки шагают на две)");
        True(!e.Cells[Sq.Parse("e1")].HasMoved && !e.Cells[Sq.Parse("h1")].HasMoved, "король и ладья могут рокироваться");

        // Король и ладья на своих местах, между ними пусто — рокировка есть.
        GameState c = PositionEditor.Empty(RuleSet.Default, 1);
        PositionEditor.Set(c, Sq.Parse("e1"), Side.White, PieceType.King);
        PositionEditor.Set(c, Sq.Parse("h1"), Side.White, PieceType.Rook);
        PositionEditor.Set(c, Sq.Parse("e8"), Side.Black, PieceType.King);
        True(Rules.GetLegalMoves(c).Exists(m => m.Kind == MoveKind.Castle), "рокировка в своей позиции");
        PositionEditor.Set(c, Sq.Parse("h1"), Side.White, PieceType.None);
        Eq(PieceType.None, c.Cells[Sq.Parse("h1")].Type, "фигура убирается");

        string Problem(params (string sq, Side side, PieceType t)[] pieces)
        {
            GameState g = PositionEditor.Empty(RuleSet.Default, 1);
            foreach (var x in pieces)
                PositionEditor.Set(g, Sq.Parse(x.sq), x.side, x.t);
            return PositionEditor.Problem(g);
        }
        True(Problem(("e1", Side.White, PieceType.King)) != null, "у чёрных нет фигур");
        True(Problem(("e1", Side.White, PieceType.King), ("a1", Side.White, PieceType.King), ("e8", Side.Black, PieceType.King)) != null, "два короля");
        True(Problem(("e1", Side.White, PieceType.King), ("a8", Side.White, PieceType.Pawn), ("e8", Side.Black, PieceType.King)) != null, "пешка на 8-й");
        True(Problem(("a1", Side.White, PieceType.Rook), ("h8", Side.Black, PieceType.Rook)) != null, "в «Короне» без королей нельзя");
        // Ходят белые, а чёрный король под ударом ладьи.
        True(Problem(("e1", Side.White, PieceType.King), ("e2", Side.White, PieceType.Rook), ("e8", Side.Black, PieceType.King)) != null,
             "король того, кто не ходит, под ударом");
        Eq(null, Problem(("e1", Side.White, PieceType.King), ("a2", Side.White, PieceType.Rook), ("e8", Side.Black, PieceType.King)),
           "обычная позиция подходит");
        // Пат: белый король a1 заперт, ходят белые.
        True(Problem(("a1", Side.White, PieceType.King), ("b3", Side.Black, PieceType.Queen), ("h8", Side.Black, PieceType.King)) != null,
             "нет ходов");

        // «Хаос»: короли не обязательны.
        GameState chaos = PositionEditor.Empty(RuleSet.Chaos, 1);
        PositionEditor.Set(chaos, Sq.Parse("a1"), Side.White, PieceType.Rook);
        PositionEditor.Set(chaos, Sq.Parse("h8"), Side.Black, PieceType.Rook);
        Eq(null, PositionEditor.Problem(chaos), "в «Хаосе» можно без королей");

        GameState play = PositionEditor.ForPlay(e);
        Eq(0, play.Ply, "партия с нуля");
        True(play.LastMove == null && !play.IsOver, "без последнего хода");
    }

    private static void SaveRejectsGarbage()
    {
        True(!SavedGame.TryParse("", out _), "пустой");
        True(!SavedGame.TryParse("hello world", out _), "мусор");
        True(!SavedGame.TryParse("version 999\nstate 0 0 0 0 0 1 1\ncell 0 1 0 1 0 1", out _), "чужая версия");
        True(!SavedGame.TryParse("version 1\nstate 0 0 0 0 0 1 1\ncell x 1 0 1 0 1", out _), "битое число");
    }

    /// <summary>Каждый шаг урока выполним: найдётся цепочка правильных ходов (до 5), ведущая к цели.</summary>
    private static void LessonSolvable(Lesson lesson)
    {
        GameState s = lesson.Setup();
        True(!s.IsOver, "позиция не закончена");
        True(s.SideToMove == Side.White, "ходят белые");
        True(Rules.GetLegalMoves(s).Count > 0, "у белых есть ходы");
        foreach (LessonStep step in lesson.Steps)
        {
            GameState next = SolveStep(s, step, 5);
            if (next == null)
            {
                Fail("не решается шаг: " + step.Task + Environment.NewLine + s.ToAscii());
                return;
            }
            s = next;
        }
    }

    private static GameState SolveStep(GameState s, LessonStep step, int depth)
    {
        if (depth == 0)
            return null;
        foreach (Move m in Rules.GetLegalMoves(s))
        {
            GameState c = s.Clone();
            var effects = new List<MoveEffect>();
            if (!Rules.TryMakeMove(c, m, effects))
                continue;
            LessonVerdict v = step.Check(c, c.LastMove ?? m, effects);
            if (v == LessonVerdict.Wrong)
                continue;
            if (v == LessonVerdict.StepDone)
            {
                // Последний шаг может закончить партию, остальные — нет.
                Tutorial.PassTurn(c);
                return c;
            }
            if (c.IsOver)
                continue;
            Tutorial.PassTurn(c);
            GameState r = SolveStep(c, step, depth - 1);
            if (r != null)
                return r;
        }
        return null;
    }

    private static void Run(string name, Action test)
    {
        int before = _failed;
        try { test(); }
        catch (Exception e) { Fail("исключение: " + e); }
        if (_failed == before) { _passed++; Console.WriteLine("  OK   " + name); }
        else Console.WriteLine("  FAIL " + name);
    }

    private static void True(bool cond, string what)
    {
        if (!cond) Fail(what);
    }

    private static void Eq<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            Fail($"{what}: ждали {expected}, получили {actual}");
    }

    private static void Fail(string msg)
    {
        _failed++;
        Console.WriteLine("       ✗ " + msg);
    }
}
