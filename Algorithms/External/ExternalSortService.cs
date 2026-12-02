using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SortingLabApp.Data;
using SortingLabApp.Models;

namespace SortingLabApp.Algorithms.External
{
    public enum ExternalSortMethod
    {
        DirectMerge,
        NaturalMerge,
        MultiWayMerge
    }

    /// <summary>
    /// Сервис внешней сортировки табличных данных на диске.
    /// Реализует прямое простое слияние, естественное слияние и многопутевое (3-путевое) слияние файлов
    /// с подробным протоколом, разметкой цветных серий, промежуточным выходом на арену и траекториями полета карточек.
    /// </summary>
    public static class ExternalSortService
    {
        public static List<ExternalSortStep> ExecuteExternalSort(
            List<Country> sourceList,
            string? continentFilter,
            string sortAttribute,
            bool ascending,
            ExternalSortMethod method,
            string workDirectory)
        {
            var steps = new List<ExternalSortStep>();
            Directory.CreateDirectory(workDirectory);

            string file0Path = Path.Combine(workDirectory, "file_F0.csv");
            string file1Path = Path.Combine(workDirectory, "file_F1.csv");
            string file2Path = Path.Combine(workDirectory, "file_F2.csv");
            string file3Path = Path.Combine(workDirectory, "file_F3.csv");

            bool isMultiWay = method == ExternalSortMethod.MultiWayMerge;

            // Применяем фильтр по континенту/категории, если задан
            bool noFilter = string.IsNullOrWhiteSpace(continentFilter)
                            || continentFilter == "Все континенты"
                            || continentFilter == "Все записи";

            var records = noFilter
                ? new List<Country>(sourceList)
                : sourceList.Where(c => c.Continent.Equals(continentFilter, StringComparison.OrdinalIgnoreCase)).ToList();

            // Сохраняем исходный файл F0
            InitialCountries.SaveToFile(file0Path, records);

            long comps = 0;
            long fileOps = records.Count;
            int stepNum = 1;

            string filterDesc = noFilter
                ? "без фильтрации"
                : $"категория «{continentFilter}»";

            var f0Initial = records.Select((c, i) => CountryRunRecord.Create(c, 0, i == 0)).ToList();

            steps.Add(ExternalSortStep.CreateSnapshot(
                stepNum++, 0, "Инициализация",
                f0Initial, Enumerable.Empty<CountryRunRecord>(), Enumerable.Empty<CountryRunRecord>(),
                null, null, null, "—", "", "", null, "F0", comps, fileOps,
                $"Подготовили исходный файл F0 ({records.Count} записей {filterDesc}). " +
                $"Сортируем по полю «{sortAttribute}» ({(ascending ? "по возрастанию" : "по убыванию")}).",
                $"Записан файл F0: {records.Count} строк",
                isMultiWay: isMultiWay));

            if (records.Count <= 1)
            {
                steps.Add(ExternalSortStep.CreateSnapshot(
                    stepNum++, 0, "Завершено",
                    f0Initial, Enumerable.Empty<CountryRunRecord>(), Enumerable.Empty<CountryRunRecord>(),
                    null, null, null, "OK", "", "", null, "F0", comps, fileOps,
                    "В файле всего одна или ноль записей — сортировка не требуется!",
                    "Сортировка завершена (тривиальный случай)",
                    isMultiWay: isMultiWay));
                return steps;
            }

            switch (method)
            {
                case ExternalSortMethod.DirectMerge:
                    ExecuteDirectMerge(file0Path, file1Path, file2Path, sortAttribute, ascending, steps, ref stepNum, ref comps, ref fileOps);
                    break;
                case ExternalSortMethod.NaturalMerge:
                    ExecuteNaturalMerge(file0Path, file1Path, file2Path, sortAttribute, ascending, steps, ref stepNum, ref comps, ref fileOps);
                    break;
                case ExternalSortMethod.MultiWayMerge:
                    ExecuteMultiWayMerge(file0Path, file1Path, file2Path, file3Path, sortAttribute, ascending, steps, ref stepNum, ref comps, ref fileOps);
                    break;
            }

            return steps;
        }

        #region Прямое простое слияние (Direct Merge)

        private static void ExecuteDirectMerge(
            string f0, string f1, string f2,
            string sortAttr, bool asc,
            List<ExternalSortStep> steps,
            ref int stepNum, ref long comps, ref long fileOps)
        {
            int pass = 1;
            int runSize = 1;
            int totalRecords = InitialCountries.LoadFromFile(f0).Count;

            while (runSize < totalRecords)
            {
                // ФАЗА 1: Распределение из F0 в F1 и F2 блоками по runSize с цветными сериями
                var f0List = InitialCountries.LoadFromFile(f0);
                var f1RunItems = new List<CountryRunRecord>();
                var f2RunItems = new List<CountryRunRecord>();

                steps.Add(ExternalSortStep.CreateSnapshot(
                    stepNum++, pass, "Разбиение на серии",
                    f0List.Select((c, i) => CountryRunRecord.Create(c, i / runSize, i % runSize == 0)),
                    f1RunItems, f2RunItems, null, null, null, "Разбиение", "", "", null, "F1/F2", comps, fileOps,
                    $"[Проход {pass}] Начинаем разбиение файла F0 на серии длиной {runSize}. " +
                    $"Поочередно перекладываем блоки по {runSize} карточек в файлы F1 и F2.",
                    $"Фаза разбиения: серия={runSize}"));

                bool toFile1 = true;
                int currentInRun = 0;
                int runCounter = 0;

                for (int i = 0; i < f0List.Count; i++)
                {
                    var record = f0List[i];
                    fileOps++;

                    bool isHeader = currentInRun == 0;
                    var runItem = CountryRunRecord.Create(record, runCounter, isHeader);

                    string targetName = toFile1 ? "F1" : "F2";
                    if (toFile1) f1RunItems.Add(runItem);
                    else f2RunItems.Add(runItem);

                    // Шаг полета карточки из F0 в F1 или F2
                    var remainingF0 = f0List.Skip(i + 1).Select((c, idx) => CountryRunRecord.Create(c, (i + 1 + idx) / runSize, (i + 1 + idx) % runSize == 0));

                    steps.Add(ExternalSortStep.CreateSnapshot(
                        stepNum++, pass, $"Разбиение в {targetName}",
                        remainingF0, f1RunItems, f2RunItems,
                        null, null, null, "➔", "F0", targetName, record, targetName, comps, fileOps,
                        $"Карточка «{record.Name}» летит из F0 во вспомогательный файл {targetName} (в серию #{runCounter + 1}).",
                        $"Запись в {targetName}: {record.Name}"));

                    currentInRun++;
                    if (currentInRun == runSize)
                    {
                        toFile1 = !toFile1;
                        currentInRun = 0;
                        runCounter++;
                    }
                }

                // Записываем во временные файлы на диске
                InitialCountries.SaveToFile(f1, f1RunItems.ConvertAll(i => i.Country));
                InitialCountries.SaveToFile(f2, f2RunItems.ConvertAll(i => i.Country));

                // ПРОМЕЖУТОЧНЫЙ ШАГ: Распределение завершено, претенденты из подфайлов выходят на арену сравнения
                var head1 = f1RunItems.FirstOrDefault()?.Country;
                var head2 = f2RunItems.FirstOrDefault()?.Country;
                steps.Add(ExternalSortStep.CreateSnapshot(
                    stepNum++, pass, "Переход к сравнению",
                    Enumerable.Empty<CountryRunRecord>(), f1RunItems, f2RunItems,
                    head1, head2, null, "VS", "", "", null, "Арена", comps, fileOps,
                    $"Распределение в F1 ({f1RunItems.Count} зап.) и F2 ({f2RunItems.Count} зап.) завершено! " +
                    $"Первые страны-претенденты выходят на арену для сравнения перед записью в F0.",
                    $"Переход к слиянию: старт арены ({head1?.Name ?? "—"} vs {head2?.Name ?? "—"})",
                    animateArenaEntry: true));

                // ФАЗА 2: Слияние серий из F1 и F2 обратно в F0
                var f1List = f1RunItems;
                var f2List = f2RunItems;
                var newF0Items = new List<CountryRunRecord>();
                int i1 = 0, i2 = 0;
                int mergedRunId = 0;

                while (i1 < f1List.Count || i2 < f2List.Count)
                {
                    int run1Count = 0;
                    int run2Count = 0;
                    bool isMergedRunHeader = true;

                    while (run1Count < runSize && i1 < f1List.Count &&
                           run2Count < runSize && i2 < f2List.Count)
                    {
                        comps++;
                        var item1 = f1List[i1];
                        var item2 = f2List[i2];
                        var c1 = item1.Country;
                        var c2 = item2.Country;
                        int cmp = c1.CompareTo(c2, sortAttr, asc);

                        string compSymbol = cmp <= 0 ? "≤" : ">";
                        var winner = cmp <= 0 ? c1 : c2;
                        string winnerFile = cmp <= 0 ? "F1" : "F2";

                        var winnerRunItem = CountryRunRecord.Create(winner, mergedRunId, isMergedRunHeader);
                        isMergedRunHeader = false;
                        newF0Items.Add(winnerRunItem);
                        fileOps++;

                        if (cmp <= 0) { i1++; run1Count++; }
                        else { i2++; run2Count++; }

                        string cmpMsg = $"Сравнение на арене: «{c1.Name}» ({c1.GetAttributeValue(sortAttr):N0}) из F1 " +
                                        $"против «{c2.Name}» ({c2.GetAttributeValue(sortAttr):N0}) из F2. " +
                                        $"Побеждает «{winner.Name}»! Карточка летит в файл F0.";

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, "Поединок слияния",
                            newF0Items, f1List.Skip(i1), f2List.Skip(i2),
                            c1, c2, winner, compSymbol, winnerFile, "F0", winner, "F0", comps, fileOps,
                            cmpMsg, $"Победа {winner.Name}: запись в F0",
                            winnerFile: winnerFile));
                    }

                    // Дописываем остаток серии из F1
                    while (run1Count < runSize && i1 < f1List.Count)
                    {
                        var rem1Item = f1List[i1++];
                        run1Count++;
                        var added = CountryRunRecord.Create(rem1Item.Country, mergedRunId, isMergedRunHeader);
                        isMergedRunHeader = false;
                        newF0Items.Add(added);
                        fileOps++;

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, "Слияние (хвост F1)",
                            newF0Items, f1List.Skip(i1), f2List.Skip(i2),
                            rem1Item.Country, null, rem1Item.Country, "Остаток", "F1", "F0", rem1Item.Country, "F0", comps, fileOps,
                            $"Серия из F2 исчерпана! Оставшаяся карточка «{rem1Item.Country.Name}» из F1 отправляется в F0.",
                            $"Запись остатка F1: {rem1Item.Country.Name}",
                            winnerFile: "F1"));
                    }

                    // Дописываем остаток серии из F2
                    while (run2Count < runSize && i2 < f2List.Count)
                    {
                        var rem2Item = f2List[i2++];
                        run2Count++;
                        var added = CountryRunRecord.Create(rem2Item.Country, mergedRunId, isMergedRunHeader);
                        isMergedRunHeader = false;
                        newF0Items.Add(added);
                        fileOps++;

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, "Слияние (хвост F2)",
                            newF0Items, f1List.Skip(i1), f2List.Skip(i2),
                            null, rem2Item.Country, rem2Item.Country, "Остаток", "F2", "F0", rem2Item.Country, "F0", comps, fileOps,
                            $"Серия из F1 исчерпана! Оставшаяся карточка «{rem2Item.Country.Name}» из F2 отправляется в F0.",
                            $"Запись остатка F2: {rem2Item.Country.Name}",
                            winnerFile: "F2"));
                    }

                    mergedRunId++;
                }

                // Перезаписываем F0
                InitialCountries.SaveToFile(f0, newF0Items.ConvertAll(i => i.Country));
                runSize *= 2;
                pass++;
            }

            var finalSorted = InitialCountries.LoadFromFile(f0);
            var finalRunItems = finalSorted.Select((c, i) => CountryRunRecord.Create(c, 0, i == 0)).ToList();

            steps.Add(ExternalSortStep.CreateSnapshot(
                stepNum++, pass - 1, "Завершено",
                finalRunItems, Enumerable.Empty<CountryRunRecord>(), Enumerable.Empty<CountryRunRecord>(),
                null, null, null, "Успех", "", "", null, "F0", comps, fileOps,
                $"Внешняя сортировка прямым слиянием успешно завершена! Итоговый файл F0 содержит {finalSorted.Count} отсортированных записей.",
                $"Сортировка завершена. Всего сравнений: {comps}, дисковых операций: {fileOps}"));
        }

        #endregion

        #region Естественное слияние (Natural Merge)

        private static void ExecuteNaturalMerge(
            string f0, string f1, string f2,
            string sortAttr, bool asc,
            List<ExternalSortStep> steps,
            ref int stepNum, ref long comps, ref long fileOps)
        {
            int pass = 1;
            bool isSorted = false;

            while (!isSorted)
            {
                var f0List = InitialCountries.LoadFromFile(f0);
                var f1RunItems = new List<CountryRunRecord>();
                var f2RunItems = new List<CountryRunRecord>();

                steps.Add(ExternalSortStep.CreateSnapshot(
                    stepNum++, pass, "Поиск естественных серий",
                    f0List.Select((c, i) => CountryRunRecord.Create(c, 0, i == 0)),
                    f1RunItems, f2RunItems, null, null, null, "Поиск серий", "", "", null, "F1/F2", comps, fileOps,
                    $"[Проход {pass}] Ищем в файле F0 естественные цепочки стран, которые уже идут в нужном порядке. " +
                    $"Каждую найденную серию отправляем по очереди в F1 или F2.",
                    $"Поиск естественных серий (проход {pass})"));

                bool toFile1 = true;
                int runsCount = 0;

                if (f0List.Count > 0)
                {
                    runsCount = 1;
                    var firstItem = CountryRunRecord.Create(f0List[0], runsCount - 1, true);
                    if (toFile1) f1RunItems.Add(firstItem);
                    else f2RunItems.Add(firstItem);
                    fileOps++;

                    string target1 = toFile1 ? "F1" : "F2";
                    steps.Add(ExternalSortStep.CreateSnapshot(
                        stepNum++, pass, $"Серия #{runsCount} ➔ {target1}",
                        f0List.Skip(1).Select((c, idx) => CountryRunRecord.Create(c, 0, false)),
                        f1RunItems, f2RunItems,
                        null, null, null, "➔", "F0", target1, f0List[0], target1, comps, fileOps,
                        $"Начало серии #{runsCount}: страна «{f0List[0].Name}» перелетает в {target1}.",
                        $"Запись серии #{runsCount} в {target1}"));

                    for (int i = 1; i < f0List.Count; i++)
                    {
                        comps++;
                        var prev = f0List[i - 1];
                        var curr = f0List[i];
                        int cmp = prev.CompareTo(curr, sortAttr, asc);

                        bool newRunStarted = cmp > 0;
                        if (newRunStarted)
                        {
                            runsCount++;
                            toFile1 = !toFile1;
                        }

                        var item = CountryRunRecord.Create(curr, runsCount - 1, newRunStarted);
                        string target = toFile1 ? "F1" : "F2";

                        if (toFile1) f1RunItems.Add(item);
                        else f2RunItems.Add(item);
                        fileOps++;

                        var remF0 = f0List.Skip(i + 1).Select((c, idx) => CountryRunRecord.Create(c, 0, false));

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, newRunStarted ? $"Новая серия #{runsCount} ➔ {target}" : $"Серия #{runsCount} ➔ {target}",
                            remF0, f1RunItems, f2RunItems,
                            null, null, null, "➔", "F0", target, curr, target, comps, fileOps,
                            newRunStarted
                                ? $"Порядок нарушился («{prev.Name}» > «{curr.Name}»). Начинается серия #{runsCount}! Карточка «{curr.Name}» летит в {target}."
                                : $"Порядок сохраняется («{prev.Name}» <= «{curr.Name}»). «{curr.Name}» продолжает серию #{runsCount} в {target}.",
                            $"Запись в {target}: {curr.Name}"));
                    }
                }

                InitialCountries.SaveToFile(f1, f1RunItems.ConvertAll(i => i.Country));
                InitialCountries.SaveToFile(f2, f2RunItems.ConvertAll(i => i.Country));

                if (runsCount <= 1)
                {
                    isSorted = true;
                    break;
                }

                // ПРОМЕЖУТОЧНЫЙ ШАГ: выход первых претендентов из F1 и F2 на арену сравнения
                var head1 = f1RunItems.FirstOrDefault()?.Country;
                var head2 = f2RunItems.FirstOrDefault()?.Country;
                steps.Add(ExternalSortStep.CreateSnapshot(
                    stepNum++, pass, "Переход к сравнению",
                    Enumerable.Empty<CountryRunRecord>(), f1RunItems, f2RunItems,
                    head1, head2, null, "VS", "", "", null, "Арена", comps, fileOps,
                    $"Распределение естественных серий в F1 ({f1RunItems.Count} зап.) и F2 ({f2RunItems.Count} зап.) завершено! " +
                    $"Первые страны выходят на арену для сравнения перед слиянием в F0.",
                    $"Переход к слиянию: старт арены ({head1?.Name ?? "—"} vs {head2?.Name ?? "—"})",
                    animateArenaEntry: true));

                // Слияние естественных серий по точным границам RunId
                var newF0Items = new List<CountryRunRecord>();
                int i1 = 0, i2 = 0;
                int mergedRunId = 0;

                while (i1 < f1RunItems.Count || i2 < f2RunItems.Count)
                {
                    int? targetRun1 = i1 < f1RunItems.Count ? f1RunItems[i1].RunId : null;
                    int? targetRun2 = i2 < f2RunItems.Count ? f2RunItems[i2].RunId : null;
                    bool isMergedRunHeader = true;

                    while (targetRun1.HasValue && i1 < f1RunItems.Count && f1RunItems[i1].RunId == targetRun1.Value &&
                           targetRun2.HasValue && i2 < f2RunItems.Count && f2RunItems[i2].RunId == targetRun2.Value)
                    {
                        comps++;
                        var item1 = f1RunItems[i1];
                        var item2 = f2RunItems[i2];
                        var c1 = item1.Country;
                        var c2 = item2.Country;
                        int cmp = c1.CompareTo(c2, sortAttr, asc);

                        var winner = cmp <= 0 ? c1 : c2;
                        string winnerFile = cmp <= 0 ? "F1" : "F2";
                        string compSym = cmp <= 0 ? "≤" : ">";

                        var winnerItem = CountryRunRecord.Create(winner, mergedRunId, isMergedRunHeader);
                        isMergedRunHeader = false;
                        newF0Items.Add(winnerItem);
                        fileOps++;

                        if (cmp <= 0) i1++;
                        else i2++;

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, "Поединок естественных серий",
                            newF0Items, f1RunItems.Skip(i1), f2RunItems.Skip(i2),
                            c1, c2, winner, compSym, winnerFile, "F0", winner, "F0", comps, fileOps,
                            $"Сравнение: «{c1.Name}» против «{c2.Name}». Побеждает «{winner.Name}» и отправляется в файл F0!",
                            $"Слияние в F0: {winner.Name}",
                            winnerFile: winnerFile));
                    }

                    // Дописываем остаток текущей серии из F1
                    while (targetRun1.HasValue && i1 < f1RunItems.Count && f1RunItems[i1].RunId == targetRun1.Value)
                    {
                        var rem1 = f1RunItems[i1++];
                        newF0Items.Add(CountryRunRecord.Create(rem1.Country, mergedRunId, isMergedRunHeader));
                        isMergedRunHeader = false;
                        fileOps++;

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, "Слияние (хвост F1)",
                            newF0Items, f1RunItems.Skip(i1), f2RunItems.Skip(i2),
                            rem1.Country, null, rem1.Country, "Хвост", "F1", "F0", rem1.Country, "F0", comps, fileOps,
                            $"Серия в F2 закончилась! Дописываем «{rem1.Country.Name}» из F1 в F0.",
                            $"Остаток в F0: {rem1.Country.Name}",
                            winnerFile: "F1"));
                    }

                    // Дописываем остаток текущей серии из F2
                    while (targetRun2.HasValue && i2 < f2RunItems.Count && f2RunItems[i2].RunId == targetRun2.Value)
                    {
                        var rem2 = f2RunItems[i2++];
                        newF0Items.Add(CountryRunRecord.Create(rem2.Country, mergedRunId, isMergedRunHeader));
                        isMergedRunHeader = false;
                        fileOps++;

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, "Слияние (хвост F2)",
                            newF0Items, f1RunItems.Skip(i1), f2RunItems.Skip(i2),
                            null, rem2.Country, rem2.Country, "Хвост", "F2", "F0", rem2.Country, "F0", comps, fileOps,
                            $"Серия в F1 закончилась! Дописываем «{rem2.Country.Name}» из F2 в F0.",
                            $"Остаток в F0: {rem2.Country.Name}",
                            winnerFile: "F2"));
                    }

                    mergedRunId++;
                }

                InitialCountries.SaveToFile(f0, newF0Items.ConvertAll(i => i.Country));
                pass++;
            }

            var finalResult = InitialCountries.LoadFromFile(f0);
            var finalRunItems = finalResult.Select((c, i) => CountryRunRecord.Create(c, 0, i == 0)).ToList();

            steps.Add(ExternalSortStep.CreateSnapshot(
                stepNum++, pass - 1, "Завершено",
                finalRunItems, Enumerable.Empty<CountryRunRecord>(), Enumerable.Empty<CountryRunRecord>(),
                null, null, null, "Успех", "", "", null, "F0", comps, fileOps,
                $"Внешняя сортировка естественным слиянием успешно завершена! Файл F0 отсортирован ({finalResult.Count} записей).",
                $"Сортировка завершена. Сравнений: {comps}, дисковых операций: {fileOps}"));
        }

        #endregion

        #region Многопутевое 3-путевое слияние (Multi-Way Merge)

        private static void ExecuteMultiWayMerge(
            string f0, string f1, string f2, string f3,
            string sortAttr, bool asc,
            List<ExternalSortStep> steps,
            ref int stepNum, ref long comps, ref long fileOps)
        {
            int pass = 1;
            bool isSorted = false;

            while (!isSorted)
            {
                var f0List = InitialCountries.LoadFromFile(f0);
                var f1RunItems = new List<CountryRunRecord>();
                var f2RunItems = new List<CountryRunRecord>();
                var f3RunItems = new List<CountryRunRecord>();

                steps.Add(ExternalSortStep.CreateSnapshot(
                    stepNum++, pass, "Поиск серий (3 пути)",
                    f0List.Select((c, i) => CountryRunRecord.Create(c, 0, i == 0)),
                    f1RunItems, f2RunItems, null, null, null, "Поиск серий", "", "", null, "F1/F2/F3", comps, fileOps,
                    $"[Проход {pass}] Многопутевое (3-путевое) слияние: выделяем естественные серии в F0 и распределяем их по очереди сразу в три файла: F1, F2 и F3.",
                    $"Поиск серий для 3-путевого слияния (проход {pass})",
                    f3: f3RunItems, isMultiWay: true));

                int targetFileIdx = 0; // 0 -> F1, 1 -> F2, 2 -> F3
                int runsCount = 0;

                if (f0List.Count > 0)
                {
                    runsCount = 1;
                    var firstItem = CountryRunRecord.Create(f0List[0], runsCount - 1, true);
                    f1RunItems.Add(firstItem);
                    fileOps++;

                    steps.Add(ExternalSortStep.CreateSnapshot(
                        stepNum++, pass, "Серия #1 ➔ F1",
                        f0List.Skip(1).Select((c, idx) => CountryRunRecord.Create(c, 0, false)),
                        f1RunItems, f2RunItems,
                        null, null, null, "➔", "F0", "F1", f0List[0], "F1", comps, fileOps,
                        $"Начало серии #1: страна «{f0List[0].Name}» летит в первый файл F1.",
                        $"Запись серии #1 в F1: {f0List[0].Name}",
                        f3: f3RunItems, isMultiWay: true));

                    for (int i = 1; i < f0List.Count; i++)
                    {
                        comps++;
                        var prev = f0List[i - 1];
                        var curr = f0List[i];
                        int cmp = prev.CompareTo(curr, sortAttr, asc);

                        bool newRunStarted = cmp > 0;
                        if (newRunStarted)
                        {
                            runsCount++;
                            targetFileIdx = (targetFileIdx + 1) % 3;
                        }

                        var item = CountryRunRecord.Create(curr, runsCount - 1, newRunStarted);
                        string target = targetFileIdx switch
                        {
                            0 => "F1",
                            1 => "F2",
                            _ => "F3"
                        };

                        if (targetFileIdx == 0) f1RunItems.Add(item);
                        else if (targetFileIdx == 1) f2RunItems.Add(item);
                        else f3RunItems.Add(item);
                        fileOps++;

                        var remF0 = f0List.Skip(i + 1).Select((c, idx) => CountryRunRecord.Create(c, 0, false));

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, newRunStarted ? $"Новая серия #{runsCount} ➔ {target}" : $"Серия #{runsCount} ➔ {target}",
                            remF0, f1RunItems, f2RunItems,
                            null, null, null, "➔", "F0", target, curr, target, comps, fileOps,
                            newRunStarted
                                ? $"Порядок нарушился («{prev.Name}» > «{curr.Name}»). Начинается серия #{runsCount} и переключаемся на следующий файл — «{curr.Name}» летит в {target}."
                                : $"Порядок сохраняется («{prev.Name}» <= «{curr.Name}»). «{curr.Name}» продолжает серию #{runsCount} в {target}.",
                            $"Запись в {target}: {curr.Name}",
                            f3: f3RunItems, isMultiWay: true));
                    }
                }

                InitialCountries.SaveToFile(f1, f1RunItems.ConvertAll(i => i.Country));
                InitialCountries.SaveToFile(f2, f2RunItems.ConvertAll(i => i.Country));
                InitialCountries.SaveToFile(f3, f3RunItems.ConvertAll(i => i.Country));

                if (runsCount <= 1)
                {
                    isSorted = true;
                    break;
                }

                // ПРОМЕЖУТОЧНЫЙ ШАГ: претенденты из трёх подфайлов (F1, F2, F3) выходят на арену
                var head1 = f1RunItems.FirstOrDefault()?.Country;
                var head2 = f2RunItems.FirstOrDefault()?.Country;
                var head3 = f3RunItems.FirstOrDefault()?.Country;
                steps.Add(ExternalSortStep.CreateSnapshot(
                    stepNum++, pass, "Переход к 3-путевому сравнению",
                    Enumerable.Empty<CountryRunRecord>(), f1RunItems, f2RunItems,
                    head1, head2, null, "3-VS", "", "", null, "Арена", comps, fileOps,
                    $"Распределение по трём файлам завершено (F1: {f1RunItems.Count}, F2: {f2RunItems.Count}, F3: {f3RunItems.Count})! " +
                    $"Первые претенденты из всех трёх файлов выходят на арену для одновременного сравнения.",
                    $"Переход к 3-путевому слиянию: {head1?.Name ?? "—"} | {head2?.Name ?? "—"} | {head3?.Name ?? "—"}",
                    f3: f3RunItems, act3: head3, animateArenaEntry: true, isMultiWay: true));

                // ФАЗА 2: 3-путевое слияние серий из F1, F2, F3 обратно в F0
                var newF0Items = new List<CountryRunRecord>();
                int i1 = 0, i2 = 0, i3 = 0;
                int mergedRunId = 0;

                while (i1 < f1RunItems.Count || i2 < f2RunItems.Count || i3 < f3RunItems.Count)
                {
                    int? targetRun1 = i1 < f1RunItems.Count ? f1RunItems[i1].RunId : null;
                    int? targetRun2 = i2 < f2RunItems.Count ? f2RunItems[i2].RunId : null;
                    int? targetRun3 = i3 < f3RunItems.Count ? f3RunItems[i3].RunId : null;
                    bool isMergedRunHeader = true;

                    while (true)
                    {
                        bool has1 = targetRun1.HasValue && i1 < f1RunItems.Count && f1RunItems[i1].RunId == targetRun1.Value;
                        bool has2 = targetRun2.HasValue && i2 < f2RunItems.Count && f2RunItems[i2].RunId == targetRun2.Value;
                        bool has3 = targetRun3.HasValue && i3 < f3RunItems.Count && f3RunItems[i3].RunId == targetRun3.Value;

                        if (!has1 && !has2 && !has3) break;

                        Country? c1 = has1 ? f1RunItems[i1].Country : null;
                        Country? c2 = has2 ? f2RunItems[i2].Country : null;
                        Country? c3 = has3 ? f3RunItems[i3].Country : null;

                        int activeCount = (has1 ? 1 : 0) + (has2 ? 1 : 0) + (has3 ? 1 : 0);

                        Country winner;
                        string winnerFile;

                        if (activeCount >= 2)
                        {
                            // Выбираем лучшего (минимального по ключу) среди активных кандидатов
                            var candidates = new List<(string File, Country Country)>(3);
                            if (c1 != null) candidates.Add(("F1", c1));
                            if (c2 != null) candidates.Add(("F2", c2));
                            if (c3 != null) candidates.Add(("F3", c3));

                            var best = candidates[0];
                            for (int k = 1; k < candidates.Count; k++)
                            {
                                comps++;
                                if (candidates[k].Country.CompareTo(best.Country, sortAttr, asc) < 0)
                                {
                                    best = candidates[k];
                                }
                            }

                            winner = best.Country;
                            winnerFile = best.File;
                        }
                        else
                        {
                            if (c1 != null) { winner = c1; winnerFile = "F1"; }
                            else if (c2 != null) { winner = c2; winnerFile = "F2"; }
                            else { winner = c3!; winnerFile = "F3"; }
                        }

                        if (winnerFile == "F1") i1++;
                        else if (winnerFile == "F2") i2++;
                        else i3++;

                        newF0Items.Add(CountryRunRecord.Create(winner, mergedRunId, isMergedRunHeader));
                        isMergedRunHeader = false;
                        fileOps++;

                        string phaseTitle = activeCount >= 2 ? "3-путевой поединок" : $"Слияние (хвост {winnerFile})";
                        string sym = activeCount >= 2 ? "MIN" : "Хвост";

                        string explain;
                        if (activeCount >= 2)
                        {
                            var parts = new List<string>();
                            if (c1 != null) parts.Add($"F1: «{c1.Name}» ({c1.GetAttributeValue(sortAttr)})");
                            if (c2 != null) parts.Add($"F2: «{c2.Name}» ({c2.GetAttributeValue(sortAttr)})");
                            if (c3 != null) parts.Add($"F3: «{c3.Name}» ({c3.GetAttributeValue(sortAttr)})");
                            explain = $"Сравниваем {activeCount} претендента ({string.Join(" | ", parts)}). Побеждает «{winner.Name}» из {winnerFile} и летит в F0!";
                        }
                        else
                        {
                            explain = $"Другие серии в этом раунде закончились. Дописываем оставшуюся «{winner.Name}» из {winnerFile} в F0.";
                        }

                        steps.Add(ExternalSortStep.CreateSnapshot(
                            stepNum++, pass, phaseTitle,
                            newF0Items, f1RunItems.Skip(i1), f2RunItems.Skip(i2),
                            c1, c2, winner, sym, winnerFile, "F0", winner, "F0", comps, fileOps,
                            explain,
                            $"3-путевое слияние ({winnerFile} ➔ F0): {winner.Name}",
                            f3: f3RunItems.Skip(i3), act3: c3, winnerFile: winnerFile, isMultiWay: true));
                    }

                    mergedRunId++;
                }

                InitialCountries.SaveToFile(f0, newF0Items.ConvertAll(i => i.Country));
                pass++;
            }

            var finalResult = InitialCountries.LoadFromFile(f0);
            var finalRunItems = finalResult.Select((c, i) => CountryRunRecord.Create(c, 0, i == 0)).ToList();

            steps.Add(ExternalSortStep.CreateSnapshot(
                stepNum++, pass - 1, "Завершено",
                finalRunItems, Enumerable.Empty<CountryRunRecord>(), Enumerable.Empty<CountryRunRecord>(),
                null, null, null, "Успех", "", "", null, "F0", comps, fileOps,
                $"Многопутевая (3-путевая) внешняя сортировка успешно завершена! Файл F0 полностью отсортирован ({finalResult.Count} записей).",
                $"Сортировка завершена. Сравнений: {comps}, дисковых операций: {fileOps}",
                f3: Enumerable.Empty<CountryRunRecord>(), isMultiWay: true));
        }

        #endregion
    }
}
