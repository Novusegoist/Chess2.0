# Достижения на телефонах

## Game Center (iOS) — App Store Connect

App Store Connect → приложение → **Services → Game Center → Achievements** → «+» для каждой строки.
**Achievement ID** — точно как в таблице (игра отправляет по нему, `MobileAchievements.cs`).
Image — `icons/gamecenter/<id>.png` (1024×1024). Баллы всего: 800 из 1000.
Локализации: English (основной) и Russian; «Pre-earned description» и «Earned description» — описание из таблицы.

| № | Achievement ID | Баллы | Название (EN) | Описание (EN) | Название (RU) | Описание (RU) |
|---|---|---|---|---|---|---|
| 1 | `com.voidrunar.ashandcrown.first_win` | 20 | First win | Win a game against the bot or online | Первая победа | Выиграй партию у бота или по сети |
| 2 | `com.voidrunar.ashandcrown.beat_easy` | 10 | Warm-up | Beat the beginner bot | Разминка | Победи бота-новичка |
| 3 | `com.voidrunar.ashandcrown.beat_medium` | 20 | Amateur defeated | Beat the amateur bot | Любитель повержен | Победи бота-любителя |
| 4 | `com.voidrunar.ashandcrown.beat_hard` | 50 | Stronger than strong | Beat the strong bot | Сильнее сильного | Победи сильного бота |
| 5 | `com.voidrunar.ashandcrown.beat_expert` | 100 | Master | Beat the master bot | Мастер | Победи бота-мастера |
| 6 | `com.voidrunar.ashandcrown.king_fell` | 30 | The king has fallen | Checkmate an enemy king | Король пал | Поставь мат чужому королю |
| 7 | `com.voidrunar.ashandcrown.kingless_win` | 60 | Kingless | Win a game after losing your own king | Без короля | Выиграй партию, потеряв своего короля |
| 8 | `com.voidrunar.ashandcrown.trojan_boom` | 30 | Trojan blast | Explode a trojan knight | Троянский взрыв | Взорви троянского коня |
| 9 | `com.voidrunar.ashandcrown.big_boom` | 60 | Big boom | Weaken three enemy pieces with one explosion | Большой бум | Ослабь взрывом сразу три чужие фигуры |
| 10 | `com.voidrunar.ashandcrown.pierce` | 30 | Straight through | Strike through a piece with a rook or bishop | Насквозь | Ударь сквозь фигуру ладьёй или слоном |
| 11 | `com.voidrunar.ashandcrown.double_jump` | 30 | Double jump | Jump twice with a knight in one move | Двойной прыжок | Прыгни конём дважды за ход |
| 12 | `com.voidrunar.ashandcrown.revive` | 40 | Revival | Bring a weakened piece back by taking a pawn to the end of the board | Возрождение | Верни ослабленную фигуру, проведя пешку до конца доски |
| 13 | `com.voidrunar.ashandcrown.ghost_hunter` | 50 | Ghost hunter | Remove 10 enemy ghosts from the board | Охотник за призраками | Убери с доски 10 чужих призраков |
| 14 | `com.voidrunar.ashandcrown.streak3` | 50 | Streak | Win three games in a row | Серия | Выиграй три партии подряд |
| 15 | `com.voidrunar.ashandcrown.chaos_win` | 40 | Lord of chaos | Win a game in “Chaos” mode | Повелитель хаоса | Выиграй партию в режиме «Хаос» |
| 16 | `com.voidrunar.ashandcrown.net_win` | 50 | Online fighter | Win a game online | Сетевой боец | Выиграй партию по сети |
| 17 | `com.voidrunar.ashandcrown.all_lessons` | 30 | Student | Complete every tutorial lesson | Ученик | Пройди все уроки обучения |
| 18 | `com.voidrunar.ashandcrown.daily_first` | 20 | Solver | Solve a daily puzzle | Решатель | Реши задачу дня |
| 19 | `com.voidrunar.ashandcrown.daily_week` | 80 | Puzzle week | Solve daily puzzles 7 days in a row | Неделя задач | Решай задачи дня 7 дней подряд |

## Google Play Games (Android) — Play Console

1. Play Console → **Play Games Services → Setup and management → Configuration**: создать проект игровых сервисов,
   привязать приложение `com.voidrunar.ashandcrown` (Android credentials с SHA-1 ключа подписи).
2. **Achievements** → «Create achievement» для каждой строки (иконка — `icons/play/<id>.png`, 512×512; баллы — те же).
3. Скопировать выданные ID (вида `CgkI…EAIQAQ`) в `MobileAchievements.GooglePlayIds`: `["first_win"] = "CgkI…"`.
4. Поставить плагин Google Play Games for Unity и добавить символ `GPGS_INSTALLED` в Player Settings → Android →
   Scripting Define Symbols. Без этого Android-версия работает как раньше, просто без Google Play Games.

| № | id в игре | Название (EN) | Описание (EN) | Название (RU) | Описание (RU) |
|---|---|---|---|---|---|
| 1 | `first_win` | First win | Win a game against the bot or online | Первая победа | Выиграй партию у бота или по сети |
| 2 | `beat_easy` | Warm-up | Beat the beginner bot | Разминка | Победи бота-новичка |
| 3 | `beat_medium` | Amateur defeated | Beat the amateur bot | Любитель повержен | Победи бота-любителя |
| 4 | `beat_hard` | Stronger than strong | Beat the strong bot | Сильнее сильного | Победи сильного бота |
| 5 | `beat_expert` | Master | Beat the master bot | Мастер | Победи бота-мастера |
| 6 | `king_fell` | The king has fallen | Checkmate an enemy king | Король пал | Поставь мат чужому королю |
| 7 | `kingless_win` | Kingless | Win a game after losing your own king | Без короля | Выиграй партию, потеряв своего короля |
| 8 | `trojan_boom` | Trojan blast | Explode a trojan knight | Троянский взрыв | Взорви троянского коня |
| 9 | `big_boom` | Big boom | Weaken three enemy pieces with one explosion | Большой бум | Ослабь взрывом сразу три чужие фигуры |
| 10 | `pierce` | Straight through | Strike through a piece with a rook or bishop | Насквозь | Ударь сквозь фигуру ладьёй или слоном |
| 11 | `double_jump` | Double jump | Jump twice with a knight in one move | Двойной прыжок | Прыгни конём дважды за ход |
| 12 | `revive` | Revival | Bring a weakened piece back by taking a pawn to the end of the board | Возрождение | Верни ослабленную фигуру, проведя пешку до конца доски |
| 13 | `ghost_hunter` | Ghost hunter | Remove 10 enemy ghosts from the board | Охотник за призраками | Убери с доски 10 чужих призраков |
| 14 | `streak3` | Streak | Win three games in a row | Серия | Выиграй три партии подряд |
| 15 | `chaos_win` | Lord of chaos | Win a game in “Chaos” mode | Повелитель хаоса | Выиграй партию в режиме «Хаос» |
| 16 | `net_win` | Online fighter | Win a game online | Сетевой боец | Выиграй партию по сети |
| 17 | `all_lessons` | Student | Complete every tutorial lesson | Ученик | Пройди все уроки обучения |
| 18 | `daily_first` | Solver | Solve a daily puzzle | Решатель | Реши задачу дня |
| 19 | `daily_week` | Puzzle week | Solve daily puzzles 7 days in a row | Неделя задач | Решай задачи дня 7 дней подряд |
