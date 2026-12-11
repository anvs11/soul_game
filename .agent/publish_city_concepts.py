from pathlib import Path
import re

base = Path(__file__).resolve().parent
root = base.parent
docs = root / 'Game' / 'Docs'
target = docs / 'CITY_BOSSES_AND_DODGE_CONCEPT.md'
if target.exists():
    raise FileExistsError(target)

def readable(text):
    text = re.sub(r'(?<=[А-Яа-яЁё])(?=\d)', ' ', text)
    text = re.sub(r'(?<=\d)(?=[А-Яа-яЁё])', ' ', text)
    text = re.sub(r'\bStage([1-4])\b', r'Stage \1', text)
    text = re.sub(r'\bHP(?=\d)', 'HP ', text)
    text = re.sub(r'(?<=\d)HP\b', ' HP', text)
    return text.rstrip() + '\n'

draft = (base / 'CITY_BOSSES_DRAFT.md').read_text(encoding='utf-8')
draft = draft.replace('Короткие перемещения делают её труднее уязвимой.', 'Из-за коротких перемещений по ней сложнее попасть.')
draft = draft.replace('Stage4 теперь предусматривает', 'Обновлённый предлагаемый объём Stage4 предусматривает')
draft = readable(draft)
target.write_text(draft, encoding='utf-8')

strategy = docs / 'STREET_MAP_AND_BOSS_STRATEGY.md'
text = strategy.read_text(encoding='utf-8')
old = 'Одна комната каждой такой стадии содержит усиленную встречу с2–3 мини-боссами со своими особенностями.'
new = 'По уточнению17 ноября2026 одна комната каждой такой стадии содержит3 экземпляра2 случайно выбранных видов мини-боссов из пула3; рабочий состав2+1.'
if old not in text:
    raise ValueError('Strategy paragraph changed; review before modifying.')
text = text.replace(old, new)
text = text.replace('Типы мини-боссов, их конкретные атаки, HP, бюджеты и награды требуют отдельного проектирования и ручной оценки.', 'Три вида мини-боссов и второй большой кислотный босс подробно описаны в CITY_BOSSES_AND_DODGE_CONCEPT.md (запрос17 ноября2026): гранатомётчик200/100, щитоносец300/100, телепортирующаяся зомби-женщина120/60 HP; кислотный босс600/400/200. Для1-4 действует тот же состав3/2, за завершённый путь1-1/1-2/1-4 должны встретиться все3 вида. Назначение кислотного босса на1-3 предложено, но ещё не закреплено пользователем. Не заданные числа урона/таймингов, бюджеты и награды требуют проектирования и ручной оценки.')
text += '\n## Уточнение17 ноября2026: прототипы и мобильность\n\nПолная новая спецификация: [CITY_BOSSES_AND_DODGE_CONCEPT.md](CITY_BOSSES_AND_DODGE_CONCEPT.md). Она сохраняет пороговые способности, состояния героя и запрос кувырка на отдельной кнопке существующего ввода. Личные планы Stage4 обновлены под3 вида мини-боссов/3 экземпляра2 видов в комнате1-1 и кувырок; остальные стадии и большой кислотный босс идут последующими прототипами. Значения и идеи пока не являются результатами реализации/приёмки. Прежние предложения Brute/Spitter100/80 больше не служат настройками новых мини-боссов.\n'
strategy.write_text(readable(text), encoding='utf-8')

for name in ['START_STAGE_4_ROLE_1.md', 'START_STAGE_4_ROLE_2.md', 'NEXT_CHAT_STAGE_4.md']:
    path = base / name
    path.write_text(readable(path.read_text(encoding='utf-8')), encoding='utf-8')
print('Created Game/Docs/CITY_BOSSES_AND_DODGE_CONCEPT.md; updated map strategy and Stage4 plans/context.')
