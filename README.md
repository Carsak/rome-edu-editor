# Rome Remastered Cavalry Cost Editor

[Русский](#русский) · [English](#english)

## Русский

### О программе

Графическое приложение для изменения стоимости найма и содержания кавалерии в **Total War: ROME REMASTERED**.

Программа находит `export_descr_unit.txt` в выбранной папке игры, обрабатывает кавалерийские юниты и сохраняет результат как отдельную локальную копию. Исходный игровой файл открывается только для чтения и никогда не перезаписывается.

### Возможности

- Выбор корневой папки игры через графический интерфейс.
- Рекурсивный поиск всех файлов `export_descr_unit.txt`.
- Выбор нужного EDU-файла, если найдено несколько вариантов или модификаций.
- Автоматическое определение кавалерии по строке:

  ```text
  category cavalry
  ```

- Независимое изменение цены найма и содержания с помощью множителей.
- Установка минимально допустимых цен найма и содержания.
- Изменение всех строк `stat_cost` юнита, включая значения внутри `rebalance_statblock`.
- Исключение генеральских юнитов из обработки.
- Сохранение исходного форматирования, порядка записей и кодировки файла.
- Открытие папки с готовой копией прямо из приложения.
- Автоматическое сохранение введённых значений, папки игры и выбранного EDU-файла между запусками.

### Правила изменения стоимости

Стоимость берётся из строки `stat_cost`:

```text
stat_cost 1, 550, 150, 60, 90, 550
```

Программа изменяет:

- второе значение — стоимость найма (`550`);
- третье значение — стоимость содержания (`150`).

Расчёт стоимости найма:

```text
новый найм = максимум(
    исходный найм × множитель найма,
    минимальная цена найма
)
```

Расчёт содержания:

```text
новое содержание = максимум(
    исходное содержание × множитель содержания,
    минимальное содержание
)
```

Результат округляется до ближайшего целого числа.

Пример: при исходном содержании `150`, множителе `0,5` и минимуме `100` расчётное значение `75` будет поднято до `100`.

### Генеральские юниты

Кавалерийский юнит полностью исключается из обработки, если его строка `attributes` содержит отдельный атрибут `general_unit`:

```text
attributes sea_faring, hide_forest, frighten_foot, general_unit, hardy, cantabrian_circle
```

Для такого юнита не изменяется ни стоимость найма, ни стоимость содержания.

### Где сохраняется результат

Каждая обработка создаёт новую папку с датой и временем:

```text
%LocalAppData%\EDU-tool\Exports\ГГГГ-ММ-ДД_ЧЧ-мм-сс-мс\export_descr_unit.txt
```

Исходный `export_descr_unit.txt` остаётся без изменений. Чтобы применить результат в игре или модификации, скопируйте созданный файл в нужное место вручную.

Настройки интерфейса сохраняются отдельно в `%LocalAppData%\EDU-tool\settings.json`.

### Запуск из исходного кода

Требуется [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).

Откройте PowerShell в папке проекта и выполните:

```powershell
dotnet run
```

Для отдельной сборки:

```powershell
dotnet build
```

После сборки исполняемый файл находится здесь:

```text
bin\Debug\net10.0\EDU-tool.exe
```

### Использование

1. Нажмите **«Выбрать папку»** и укажите корневую папку Rome Remastered или папку модификации.
2. Выберите нужный `export_descr_unit.txt`, если программа нашла несколько файлов.
3. Задайте множитель и минимальную цену найма.
4. Задайте множитель и минимальную стоимость содержания.
5. Нажмите **«Создать копию»**.
6. Откройте папку результата соответствующей кнопкой.

---

## English

### About

A graphical application for changing cavalry recruitment and upkeep costs in **Total War: ROME REMASTERED**.

The application locates `export_descr_unit.txt` inside the selected game directory, processes cavalry units, and saves the result as a separate local copy. The original game file is opened for reading only and is never overwritten.

### Features

- Game root directory selection through a graphical interface.
- Recursive search for every `export_descr_unit.txt` file.
- EDU file selection when multiple base-game or mod files are found.
- Automatic cavalry detection using:

  ```text
  category cavalry
  ```

- Independent recruitment and upkeep cost multipliers.
- Configurable minimum recruitment and upkeep costs.
- Modification of every unit `stat_cost` line, including values inside `rebalance_statblock`.
- Automatic exclusion of general units.
- Preservation of the source file's formatting, record order, and encoding.
- Direct access to the generated copy's directory from the application.
- Automatic persistence of entered values, the game directory, and the selected EDU file between sessions.

### Cost modification rules

Costs are read from the `stat_cost` line:

```text
stat_cost 1, 550, 150, 60, 90, 550
```

The application changes:

- the second value — recruitment cost (`550`);
- the third value — upkeep cost (`150`).

Recruitment cost calculation:

```text
new recruitment cost = maximum(
    original recruitment cost × recruitment multiplier,
    minimum recruitment cost
)
```

Upkeep cost calculation:

```text
new upkeep cost = maximum(
    original upkeep cost × upkeep multiplier,
    minimum upkeep cost
)
```

The result is rounded to the nearest integer.

Example: with an original upkeep of `150`, a multiplier of `0.5`, and a minimum of `100`, the calculated value of `75` is raised to `100`.

### General units

A cavalry unit is completely excluded when its `attributes` line contains the standalone `general_unit` attribute:

```text
attributes sea_faring, hide_forest, frighten_foot, general_unit, hardy, cantabrian_circle
```

Neither recruitment nor upkeep cost is changed for that unit.

### Output location

Every operation creates a new timestamped directory:

```text
%LocalAppData%\EDU-tool\Exports\YYYY-MM-DD_HH-mm-ss-fff\export_descr_unit.txt
```

The original `export_descr_unit.txt` remains unchanged. To use the generated file in the game or a mod, copy it to the appropriate location manually.

Interface settings are stored separately in `%LocalAppData%\EDU-tool\settings.json`.

### Running from source

[.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) is required.

Open PowerShell in the project directory and run:

```powershell
dotnet run
```

To build the project separately:

```powershell
dotnet build
```

After building, the executable is located at:

```text
bin\Debug\net10.0\EDU-tool.exe
```

### Usage

1. Click **“Выбрать папку”** and select the Rome Remastered root directory or a mod directory.
2. Select the required `export_descr_unit.txt` if multiple files were found.
3. Enter the recruitment multiplier and minimum recruitment cost.
4. Enter the upkeep multiplier and minimum upkeep cost.
5. Click **“Создать копию”**.
6. Open the output directory using the button displayed by the application.
