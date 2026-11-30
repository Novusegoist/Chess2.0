"""Материалы для Steamworks, App Store Connect (Game Center) и Google Play Console: таблицы достижений и иконки.

Берёт список из Assets/Scripts/Game/Achievements.cs, английские названия — из словаря
Assets/Scripts/Game/Localization.En.cs. Пишет:
  Tools/Steam/achievements.md         — что вписать в Steamworks (Stats & Achievements → Achievements);
  Tools/Steam/icons/ACH_*.png         — иконка «открыто» (256×256);
  Tools/Steam/icons/ACH_*_locked.png  — иконка «закрыто» (серая).
  Tools/Mobile/achievements.md        — Game Center (ID, баллы) и Google Play (названия, описания);
  Tools/Mobile/icons/gamecenter/*.png — 1024×1024 для Game Center;
  Tools/Mobile/icons/play/*.png       — 512×512 для Google Play.
Иконки — заготовки на основе иконки игры с номером достижения; их можно заменить своими.

Запуск из корня проекта:  python Tools/Steam/make_achievements.py   (нужен Pillow)
"""
import os
import re

from PIL import Image, ImageDraw, ImageEnhance, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Tools', 'Steam')


def read(path):
    return open(os.path.join(ROOT, path), encoding='utf-8').read()


defs = re.findall(r'new Def \{ Id = "([^"]+)", Title = "([^"]+)", Description = "([^"]+)" \}',
                  read('Assets/Scripts/Game/Achievements.cs'))
english = dict(re.findall(r'\{ "((?:[^"\\]|\\.)*)", "((?:[^"\\]|\\.)*)" \}', read('Assets/Scripts/Game/Localization.En.cs')))
if not defs:
    raise SystemExit('Не нашёл достижения в Achievements.cs')


def font(size):
    for name in ('arialbd.ttf', 'Arial Bold.ttf', 'DejaVuSans-Bold.ttf'):
        for folder in ('C:/Windows/Fonts', '/Library/Fonts', '/usr/share/fonts/truetype/dejavu'):
            p = os.path.join(folder, name)
            if os.path.exists(p):
                return ImageFont.truetype(p, size)
    return ImageFont.load_default()


SOURCE = Image.open(os.path.join(ROOT, 'Assets/Art/Icon/icon.png')).convert('RGBA')


def make_icon(n, size):
    """Иконка «открыто» размером size: иконка игры, затемнённая, золотое кольцо и номер."""
    k = size / 256
    img = ImageEnhance.Brightness(SOURCE.resize((size, size), Image.LANCZOS)).enhance(0.55).convert('RGBA')
    d = ImageDraw.Draw(img)
    d.ellipse((8 * k, 8 * k, size - 8 * k, size - 8 * k), outline=(255, 215, 106, 255), width=int(10 * k))
    f = font(int(96 * k))
    text = str(n)
    box = d.textbbox((0, 0), text, font=f)
    w, h = box[2] - box[0], box[3] - box[1]
    d.text(((size - w) / 2 - box[0], (size - h) / 2 - box[1]), text, font=f, fill=(255, 225, 140, 255),
           stroke_width=int(5 * k), stroke_fill=(40, 20, 0, 255))
    return img.convert('RGB')


os.makedirs(os.path.join(OUT, 'icons'), exist_ok=True)
MOBILE = os.path.join(ROOT, 'Tools', 'Mobile')
os.makedirs(os.path.join(MOBILE, 'icons', 'gamecenter'), exist_ok=True)
os.makedirs(os.path.join(MOBILE, 'icons', 'play'), exist_ok=True)

# Баллы Game Center: у Apple не больше 100 за достижение и не больше 1000 на игру. Чем труднее — тем больше.
POINTS = {'first_win': 20, 'beat_easy': 10, 'beat_medium': 20, 'beat_hard': 50, 'beat_expert': 100,
          'king_fell': 30, 'kingless_win': 60, 'trojan_boom': 30, 'big_boom': 60, 'pierce': 30,
          'double_jump': 30, 'revive': 40, 'ghost_hunter': 50, 'streak3': 50, 'chaos_win': 40,
          'net_win': 50, 'all_lessons': 30, 'daily_first': 20, 'daily_week': 80}

rows = []
for n, (aid, title, desc) in enumerate(defs, 1):
    api = 'ACH_' + aid.upper()
    img = make_icon(n, 256)
    img.save(os.path.join(OUT, 'icons', api + '.png'))
    # «Закрыто» (Steam): то же, серое и темнее. Game Center и Google Play закрытые рисуют сами.
    ImageEnhance.Brightness(img.convert('L').convert('RGB')).enhance(0.6).save(os.path.join(OUT, 'icons', api + '_locked.png'))
    make_icon(n, 1024).save(os.path.join(MOBILE, 'icons', 'gamecenter', aid + '.png'))
    make_icon(n, 512).save(os.path.join(MOBILE, 'icons', 'play', aid + '.png'))
    rows.append((n, api, title, english.get(title, ''), desc, english.get(desc, '')))

md = ['# Достижения для Steamworks', '',
      'Steamworks → приложение → **Stats & Achievements → Achievements** → «New Achievement» для каждой строки.',
      '**API Name** должен совпадать точно: игра открывает достижения по нему (`SteamAchievements.cs`).',
      'Язык по умолчанию — English; русский добавляется в том же окне (Localization).',
      'Иконки: `icons/<API Name>.png` (открыто) и `icons/<API Name>_locked.png` (закрыто), 256×256.',
      'После добавления — «Publish» на странице Publish в Steamworks.', '',
      'Файл создаёт `Tools/Steam/make_achievements.py` из `Achievements.cs` — после изменения списка запусти его снова.', '',
      '| № | API Name | Название (EN) | Описание (EN) | Название (RU) | Описание (RU) |',
      '|---|---|---|---|---|---|']
for n, api, ru_t, en_t, ru_d, en_d in rows:
    md.append(f'| {n} | `{api}` | {en_t} | {en_d} | {ru_t} | {ru_d} |')
open(os.path.join(OUT, 'achievements.md'), 'w', encoding='utf-8', newline='\n').write('\n'.join(md) + '\n')

total = sum(POINTS.get(aid, 0) for aid, _, _ in defs)
if any(aid not in POINTS for aid, _, _ in defs) or total > 1000:
    raise SystemExit('Баллы Game Center: нужны для всех достижений, всего не больше 1000 (сейчас %d)' % total)
mob = ['# Достижения на телефонах', '',
       '## Game Center (iOS) — App Store Connect', '',
       'App Store Connect → приложение → **Services → Game Center → Achievements** → «+» для каждой строки.',
       '**Achievement ID** — точно как в таблице (игра отправляет по нему, `MobileAchievements.cs`).',
       'Image — `icons/gamecenter/<id>.png` (1024×1024). Баллы всего: %d из 1000.' % total,
       'Локализации: English (основной) и Russian; «Pre-earned description» и «Earned description» — описание из таблицы.', '',
       '| № | Achievement ID | Баллы | Название (EN) | Описание (EN) | Название (RU) | Описание (RU) |',
       '|---|---|---|---|---|---|---|']
for (n, api, ru_t, en_t, ru_d, en_d), (aid, _, _) in zip(rows, defs):
    mob.append(f'| {n} | `com.voidrunar.ashandcrown.{aid}` | {POINTS[aid]} | {en_t} | {en_d} | {ru_t} | {ru_d} |')
mob += ['', '## Google Play Games (Android) — Play Console', '',
        '1. Play Console → **Play Games Services → Setup and management → Configuration**: создать проект игровых сервисов,',
        '   привязать приложение `com.voidrunar.ashandcrown` (Android credentials с SHA-1 ключа подписи).',
        '2. **Achievements** → «Create achievement» для каждой строки (иконка — `icons/play/<id>.png`, 512×512; баллы — те же).',
        '3. Скопировать выданные ID (вида `CgkI…EAIQAQ`) в `MobileAchievements.GooglePlayIds`: `["first_win"] = "CgkI…"`.',
        '4. Поставить плагин Google Play Games for Unity и добавить символ `GPGS_INSTALLED` в Player Settings → Android →',
        '   Scripting Define Symbols. Без этого Android-версия работает как раньше, просто без Google Play Games.', '',
        '| № | id в игре | Название (EN) | Описание (EN) | Название (RU) | Описание (RU) |',
        '|---|---|---|---|---|---|']
for (n, api, ru_t, en_t, ru_d, en_d), (aid, _, _) in zip(rows, defs):
    mob.append(f'| {n} | `{aid}` | {en_t} | {en_d} | {ru_t} | {ru_d} |')
open(os.path.join(MOBILE, 'achievements.md'), 'w', encoding='utf-8', newline='\n').write('\n'.join(mob) + '\n')
print(f'{len(rows)} достижений: Tools/Steam (Steam), Tools/Mobile (Game Center, Google Play)')
