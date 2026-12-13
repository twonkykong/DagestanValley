# Дагестанская долина
Дипломная одиночная 3D low-poly ферма. Источник требований: GDD + ТЗ v2.0 «Дагестанская долина».

## Статус
Начальная версия репозитория: конфигурация пакетов, каркас экономики и матрица соответствия. Игровые сцены, визуал, UI и полное прохождение пока не готовы. Компиляция в Unity не проверена.

## Технологии
Unity 2022.3 LTS (2022.3.62f3), URP 14, C#, UGUI/TMP, Windows + Android + iOS, горизонтальная ориентация. Без рекламы и сетевых зависимостей.

## Документация
- [Матрица требований](Documentation/ImplementationChecklist.md)
- [Учёт ассетов](Documentation/AssetLicenses.md)
- [Проверки](Documentation/Testing.md)

Не включать Library, Temp, Logs и пользовательские настройки в Git. Все .meta для собственных ассетов хранятся вместе с ними. Не применять force-push.

## Организация Unity
Assets/Scripts, Assets/Scenes, Assets/Prefabs, Assets/Materials, Assets/Data, Assets/Editor, Assets/UI, Assets/Audio, Assets/Models. Без _Project. Сцены и UI сохранены как обычные редактируемые assets; никакой runtime-сборки сцены и Bootstrap. Общие сервисы находятся на явно размещённом объекте сцены. Скрипты C# отформатированы табуляцией.
