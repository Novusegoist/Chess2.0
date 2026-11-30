"""Материалы для Steamworks: таблица достижений и иконки-заготовки.

Берёт список из Assets/Scripts/Game/Achievements.cs, английские названия — из словаря
Assets/Scripts/Game/Localization.En.cs. Пишет:
  Tools/Steam/achievements.md         — что вписать в Steamworks (Stats & Achievements → Achievements);
  Tools/Steam/icons/ACH_*.png         — иконка «открыто» (256×256);
  Tools/Steam/icons/ACH_*_locked.png  — иконка «закрыто» (серая).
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


icon = Image.open(os.path.join(ROOT, 'Assets/Art/Icon/icon.png')).convert('RGBA').resize((256, 256), Image.LANCZOS)
os.makedirs(os.path.join(OUT, 'icons'), exist_ok=True)
big = font(96)

rows = []
for n, (aid, title, desc) in enumerate(defs, 1):
    api = 'ACH_' + aid.upper()
    # «Открыто»: иконка игры, затемнённая, золотое кольцо и номер.
    img = ImageEnhance.Brightness(icon).enhance(0.55).convert('RGBA')
    d = ImageDraw.Draw(img)
    d.ellipse((8, 8, 248, 248), outline=(255, 215, 106, 255), width=10)
    text = str(n)
    box = d.textbbox((0, 0), text, font=big)
    w, h = box[2] - box[0], box[3] - box[1]
    d.text(((256 - w) / 2 - box[0], (256 - h) / 2 - box[1]), text, font=big, fill=(255, 225, 140, 255),
           stroke_width=5, stroke_fill=(40, 20, 0, 255))
    img.convert('RGB').save(os.path.join(OUT, 'icons', api + '.png'))
    # «Закрыто»: то же, серое и темнее.
    locked = ImageEnhance.Brightness(img.convert('L').convert('RGB'), ).enhance(0.6)
    locked.save(os.path.join(OUT, 'icons', api + '_locked.png'))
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
print(f'{len(rows)} достижений, иконки в Tools/Steam/icons')
