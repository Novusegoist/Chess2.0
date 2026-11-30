# Достижения для Steamworks

Steamworks → приложение → **Stats & Achievements → Achievements** → «New Achievement» для каждой строки.
**API Name** должен совпадать точно: игра открывает достижения по нему (`SteamAchievements.cs`).
Язык по умолчанию — English; русский добавляется в том же окне (Localization).
Иконки: `icons/<API Name>.png` (открыто) и `icons/<API Name>_locked.png` (закрыто), 256×256.
После добавления — «Publish» на странице Publish в Steamworks.

Файл создаёт `Tools/Steam/make_achievements.py` из `Achievements.cs` — после изменения списка запусти его снова.

| № | API Name | Название (EN) | Описание (EN) | Название (RU) | Описание (RU) |
|---|---|---|---|---|---|
| 1 | `ACH_FIRST_WIN` | First win | Win a game against the bot or online | Первая победа | Выиграй партию у бота или по сети |
| 2 | `ACH_BEAT_EASY` | Warm-up | Beat the beginner bot | Разминка | Победи бота-новичка |
| 3 | `ACH_BEAT_MEDIUM` | Amateur defeated | Beat the amateur bot | Любитель повержен | Победи бота-любителя |
| 4 | `ACH_BEAT_HARD` | Stronger than strong | Beat the strong bot | Сильнее сильного | Победи сильного бота |
| 5 | `ACH_BEAT_EXPERT` | Master | Beat the master bot | Мастер | Победи бота-мастера |
| 6 | `ACH_KING_FELL` | The king has fallen | Checkmate an enemy king | Король пал | Поставь мат чужому королю |
| 7 | `ACH_KINGLESS_WIN` | Kingless | Win a game after losing your own king | Без короля | Выиграй партию, потеряв своего короля |
| 8 | `ACH_TROJAN_BOOM` | Trojan blast | Explode a trojan knight | Троянский взрыв | Взорви троянского коня |
| 9 | `ACH_BIG_BOOM` | Big boom | Weaken three enemy pieces with one explosion | Большой бум | Ослабь взрывом сразу три чужие фигуры |
| 10 | `ACH_PIERCE` | Straight through | Strike through a piece with a rook or bishop | Насквозь | Ударь сквозь фигуру ладьёй или слоном |
| 11 | `ACH_DOUBLE_JUMP` | Double jump | Jump twice with a knight in one move | Двойной прыжок | Прыгни конём дважды за ход |
| 12 | `ACH_REVIVE` | Revival | Bring a weakened piece back by taking a pawn to the end of the board | Возрождение | Верни ослабленную фигуру, проведя пешку до конца доски |
| 13 | `ACH_GHOST_HUNTER` | Ghost hunter | Remove 10 enemy ghosts from the board | Охотник за призраками | Убери с доски 10 чужих призраков |
| 14 | `ACH_STREAK3` | Streak | Win three games in a row | Серия | Выиграй три партии подряд |
| 15 | `ACH_CHAOS_WIN` | Lord of chaos | Win a game in “Chaos” mode | Повелитель хаоса | Выиграй партию в режиме «Хаос» |
| 16 | `ACH_NET_WIN` | Online fighter | Win a game online | Сетевой боец | Выиграй партию по сети |
| 17 | `ACH_ALL_LESSONS` | Student | Complete every tutorial lesson | Ученик | Пройди все уроки обучения |
| 18 | `ACH_DAILY_FIRST` | Solver | Solve a daily puzzle | Решатель | Реши задачу дня |
| 19 | `ACH_DAILY_WEEK` | Puzzle week | Solve daily puzzles 7 days in a row | Неделя задач | Решай задачи дня 7 дней подряд |
