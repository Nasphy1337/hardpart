# Hardpart

Форк [osu-trainer](https://github.com/FunOrange/osu-trainer) v1.8.0, коммит `c804554`. Это редактор сложности карты для osu! standard. Он не играет за тебя и не меняет клиент osu!.

Свой репозиторий: [Nasphy1337/hardpart](https://github.com/Nasphy1337/hardpart). Оригинальный проект остаётся у FunOrange. Эта сборка не подменяет его релизы. Проверка обновлений выключена, пока в `version.txt` стоит `check for updates: false`.

## Что умеет

- Меняет AR, OD, CS, HP и BPM у выбранной карты, как оригинальный тренер.
- Считает PP через [oppai-ng](https://github.com/Francesco149/oppai-ng) на твоём компьютере и рисует график стрейна.
- **Spike** оставляет только хардпарт. **Onward** срезает всё до него, и карта идёт до конца. Стрелки по краям графика переключают кнопку на **Cut**.
- Если на компьютере запущен [tosu](https://github.com/tosuapp/tosu), во время игры график сменяется на текущее PP, моды и тонкую полоску прогресса. Без tosu остаётся обычный график.
- **Remove trainer maps** в меню More удаляет только сложности, которые создал сам тренер. В osu! их можно найти по тегу `osutrainer`.

## Безопасность

- Программа не подписана. Windows SmartScreen покажет предупреждение на каждую новую сборку. Это не значит, что файл сам себя изменил. У него нет цифровой подписи издателя.
- Чтобы узнать, какая карта открыта в osu!, тренер читает память игры. Так же делает оригинальный osu-trainer. В память osu! он ничего не записывает и клики не подменяет.
- PP карты считает локальный oppai. Живые цифры приходят только от tosu на `127.0.0.1:24050`. Если tosu не запущен, наружу за PP никто не ходит.
- Проверка обновлений выключена. Пока в `version.txt` стоит `check for updates: false`, тренер не скачивает чужой релиз поверх себя.
- **Remove trainer maps** сначала показывает список. Файл удаляется, только если он лежит в папке Songs и в строке `Tags` есть отдельное слово `osutrainer`. Чужая карта с похожим названием не трогается.
- **Delete Unused MP3s** карты не удаляет. Она стирает только mp3, которые тренер сам записал в свой список, и только если на них больше не ссылается ни одна сложность.

## Как запустить

Нужны Windows 10 или 11 и .NET Framework 4.8.

1. Распакуй `dist/osu-trainer-windows.zip` в отдельную папку целиком.
2. Запусти `osu-trainer.exe`. Если SmartScreen спрашивает, открой **More info** и нажми **Run anyway**.
3. Если песни лежат не рядом с `osu!.exe`, укажи папку кнопкой Songs Folder.
4. Открой карту standard в osu! или перетащи `.osu` на тренер. Taiko, catch и mania oppai не считает.

Горячие клавиши по умолчанию, все с Ctrl+Shift: создать карту `X`, Spike `Q`, Onward `W`, удалить свои карты `R`. Их можно сменить в Edit Hotkeys.

## Сборка

Парсер карт взят из [FsBeatmapParser](https://github.com/FunOrange/FsBeatmapParser) на коммите `58986c6` и лежит в репозитории, потому что у оригинала подмодуль только по SSH.

```bash
bash scripts/cloud-agent-install.sh
mono osu-trainer/bin/Debug/osu-trainer.exe
```

На Linux окно открывается через Mono. Горячие клавиши и чтение памяти osu! работают на Windows.

## Лицензии

Интерфейс оригинала сделал [Craftplacer](https://github.com/Craftplacer).

- [Font Awesome](https://fontawesome.com/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- [Comfortaa](https://fonts.google.com/specimen/Comfortaa), [Open Font License](https://scripts.sil.org/cms/scripts/page.php?site_id=nrsi&id=OFL)
- [osu-resources](https://github.com/ppy/osu-resources), [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/legalcode)
- [oppai-ng](https://github.com/Francesco149/oppai-ng), [Unlicense](https://github.com/Francesco149/oppai-ng/blob/master/UNLICENSE)
- [ProcessMemoryDataFinder](https://github.com/Piotrekol/ProcessMemoryDataFinder), [GPL-3.0](https://github.com/Piotrekol/ProcessMemoryDataFinder/blob/master/LICENSE)
- [LAME](https://lame.sourceforge.io/)
