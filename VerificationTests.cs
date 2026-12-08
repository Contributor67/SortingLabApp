using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SortingLabApp.Algorithms.External;
using SortingLabApp.Algorithms.Internal;
using SortingLabApp.Algorithms.Strings;
using SortingLabApp.Data;
using SortingLabApp.Models;

namespace SortingLabApp
{
    public static class VerificationTests
    {
        public static void RunAllTests()
        {
            Console.WriteLine("==================================================");
            Console.WriteLine("  ЗАПУСК АВТОМАТИЧЕСКИХ ТЕСТОВ ПРАКТИЧЕСКОГО ТЗ 4");
            Console.WriteLine("==================================================");

            TestInternalSorting();
            TestExternalSorting();
            TestStringSortingAndFrequencies();

            Console.WriteLine("\n[УСПЕХ] Все алгоритмы и тесты прошли проверку на 100%!");
        }

        private static void TestInternalSorting()
        {
            Console.WriteLine("\n--- ТЕСТИРОВАНИЕ ВНУТРЕННИХ СОРТИРОВОК (Задание 1) ---");

            var testCases = new List<int[]>
            {
                new int[] { 45, 12, 89, 3, 27, 65, 18, 92, 5, 33 },
                new int[] { 10, 9, 8, 7, 6, 5, 4, 3, 2, 1 }, // обратный порядок
                new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, // уже отсортирован
                new int[] { 5, 5, 2, 2, 8, 8, 1, 1, 5, 2 },   // дубликаты
                new int[] { 42 },                             // 1 элемент
                new int[] { 99, 1 }                           // 2 элемента
            };

            var rng = new Random(12345);
            for (int r = 0; r < 15; r++)
            {
                int len = rng.Next(5, 45);
                var arr = new int[len];
                for (int k = 0; k < len; k++) arr[k] = rng.Next(1, 100);
                testCases.Add(arr);
            }

            foreach (var test in testCases)
            {
                var expected = (int[])test.Clone();
                Array.Sort(expected);

                ValidateInternalSteps("CombSort", test, expected, CombSort.GenerateSteps(test));
                ValidateInternalSteps("ShellSort", test, expected, ShellSort.GenerateSteps(test));
                ValidateInternalSteps("QuickSort", test, expected, QuickSort.GenerateSteps(test));
                ValidateInternalSteps("TimSort", test, expected, TimSort.GenerateSteps(test));
            }

            Console.WriteLine("[OK] CombSort, ShellSort, QuickSort, TimSort: сортировка и инвариант ElementIds (без наслоения) проверены.");
        }

        private static void ValidateInternalSteps(string name, int[] original, int[] expected, List<SortStep> steps)
        {
            AssertTrue(steps.Count > 0, $"{name}: шаги не пустые");
            var final = steps.Last().ArrayState;
            AssertEqual(expected, final, name);
            AssertTrue(steps.All(s => !string.IsNullOrEmpty(s.Explanation)), $"{name}: пояснения присутствуют");

            int n = original.Length;
            foreach (var step in steps)
            {
                AssertTrue(step.ElementIds.Length == n, $"{name} шаг {step.StepNumber}: длина ElementIds == {n}");
                var idSet = new HashSet<int>(step.ElementIds);
                AssertTrue(idSet.Count == n && idSet.Min() == 0 && idSet.Max() == n - 1,
                    $"{name} шаг {step.StepNumber}: ElementIds должен быть строгой перестановкой 0..{n - 1} (иначе столбцы наслаиваются)");

                // Проверяем, что каждый ElementId по-прежнему несет свое исходное значение!
                for (int slot = 0; slot < n; slot++)
                {
                    int id = step.ElementIds[slot];
                    AssertTrue(step.ArrayState[slot] == original[id],
                        $"{name} шаг {step.StepNumber}: рассинхрон значения на слоте {slot} (id={id}, ожидалось {original[id]}, получено {step.ArrayState[slot]})");
                }
            }
        }

        private static void TestExternalSorting()
        {
            Console.WriteLine("\n--- ТЕСТИРОВАНИЕ ВНЕШНЕЙ СОРТИРОВКИ (Задание 2) ---");

            var countries = InitialCountries.GetDefaultCountries();
            string testDir = Path.Combine(Path.GetTempPath(), "SortingLabApp_Tests_" + Guid.NewGuid());

            try
            {
                // Тест 1: Прямое слияние по населению (по возрастанию)
                var directSteps = ExternalSortService.ExecuteExternalSort(
                    countries, "Все континенты", "Население", true, ExternalSortMethod.DirectMerge, testDir);
                var directFinal = directSteps.Last().File0Records;
                AssertTrue(directFinal.Count == countries.Count, "Прямое слияние: сохранение количества записей");
                AssertTrue(directSteps.Any(s => s.AnimateArenaEntry && s.WinnerCountry == null),
                    "Прямое слияние: присутствует промежуточный шаг выхода на арену после распределения");
                for (int i = 0; i < directFinal.Count - 1; i++)
                {
                    AssertTrue(directFinal[i].Population <= directFinal[i + 1].Population,
                        $"Прямое слияние: порядок населения ({directFinal[i].Population} <= {directFinal[i + 1].Population})");
                }

                // Тест 2: Естественное слияние по площади (по убыванию) с фильтром по Европе
                var natSteps = ExternalSortService.ExecuteExternalSort(
                    countries, "Европа", "Площадь", false, ExternalSortMethod.NaturalMerge, testDir);
                var natFinal = natSteps.Last().File0Records;
                var europeCount = countries.Count(c => c.Continent == "Европа");
                AssertTrue(natFinal.Count == europeCount, "Естественное слияние: фильтрация по континенту корректна");
                AssertTrue(natSteps.Any(s => s.AnimateArenaEntry && s.WinnerCountry == null),
                    "Естественное слияние: присутствует промежуточный шаг выхода на арену");
                for (int i = 0; i < natFinal.Count - 1; i++)
                {
                    AssertTrue(natFinal[i].Area >= natFinal[i + 1].Area,
                        $"Естественное слияние: порядок площади по убыванию ({natFinal[i].Area} >= {natFinal[i + 1].Area})");
                }

                // Тест 3: Многопутевое (3-путевое) слияние по населению (по возрастанию) и по названию (по убыванию)
                var multiSteps = ExternalSortService.ExecuteExternalSort(
                    countries, "Все континенты", "Население", true, ExternalSortMethod.MultiWayMerge, testDir);
                var multiFinal = multiSteps.Last().File0Records;
                AssertTrue(multiFinal.Count == countries.Count, "Многопутевое слияние: сохранение количества записей");
                AssertTrue(multiSteps.Any(s => s.IsMultiWay && s.File3Items.Count > 0),
                    "Многопутевое слияние: используется 3-й вспомогательный файл F3");
                AssertTrue(multiSteps.Any(s => s.AnimateArenaEntry && s.WinnerCountry == null),
                    "Многопутевое слияние: присутствует промежуточный шаг выхода на арену");
                for (int i = 0; i < multiFinal.Count - 1; i++)
                {
                    AssertTrue(multiFinal[i].Population <= multiFinal[i + 1].Population,
                        $"Многопутевое слияние: порядок населения ({multiFinal[i].Population} <= {multiFinal[i + 1].Population})");
                }

                var multiDescSteps = ExternalSortService.ExecuteExternalSort(
                    InitialCountries.GenerateRandomCountries(40), "Все континенты", "Название", false, ExternalSortMethod.MultiWayMerge, testDir);
                var multiDescFinal = multiDescSteps.Last().File0Records;
                AssertTrue(multiDescFinal.Count == 40, "Многопутевое слияние (40 случ.): сохранение количества");
                for (int i = 0; i < multiDescFinal.Count - 1; i++)
                {
                    AssertTrue(string.Compare(multiDescFinal[i].Name, multiDescFinal[i + 1].Name, StringComparison.OrdinalIgnoreCase) >= 0,
                        $"Многопутевое слияние: порядок названий по убыванию");
                }

                Console.WriteLine("[OK] Внешняя сортировка (прямое, естественное и многопутевое 3-путевое слияние) работает безупречно.");
            }
            finally
            {
                if (Directory.Exists(testDir))
                {
                    try { Directory.Delete(testDir, true); } catch { }
                }
            }
        }

        private static void TestStringSortingAndFrequencies()
        {
            Console.WriteLine("\n--- ТЕСТИРОВАНИЕ СОРТИРОВКИ СЛОВ И БЕНЧМАРКА (Задание 3) ---");

            string sample = "Alice was beginning to get very tired of sitting by her sister on the bank and of having nothing to do alice alice sister";
            string[] tokens = TextGenerator.Tokenize(sample);

            var expected = (string[])tokens.Clone();
            Array.Sort(expected, StringComparer.Ordinal);

            // 1. StringQuickSort
            var quickArr = (string[])tokens.Clone();
            StringQuickSort.Sort(quickArr);
            AssertEqual(expected, quickArr, "StringQuickSort");

            // 2. MsdRadixSort (English + large)
            var radixArr = (string[])tokens.Clone();
            MsdRadixSort.Sort(radixArr);
            AssertEqual(expected, radixArr, "MsdRadixSort");

            string largeEng = TextGenerator.GenerateText(1000);
            var largeTokens = TextGenerator.Tokenize(largeEng);
            var largeQuick = (string[])largeTokens.Clone();
            var largeRadix = (string[])largeTokens.Clone();
            StringQuickSort.Sort(largeQuick);
            MsdRadixSort.Sort(largeRadix);
            AssertEqual(largeQuick, largeRadix, "Large English QuickSort == MsdRadixSort");

            // 3. MsdRadixSort с кириллицей (более 15 слов, проверка ветки R-1)
            string rusSample = "яблоко арбуз банан вишня груша дыня ежевика земляника инжир киви лимон манго нектарин персик слива черешня абрикос брусника виноград";
            var rusTokens = TextGenerator.Tokenize(rusSample);
            var rusExpected = (string[])rusTokens.Clone();
            Array.Sort(rusExpected, StringComparer.Ordinal);
            var rusRadix = (string[])rusTokens.Clone();
            MsdRadixSort.Sort(rusRadix);
            AssertEqual(rusExpected, rusRadix, "MsdRadixSort (Cyrillic)");

            // 4. Частотный анализ
            var freqs = TextGenerator.CountFrequenciesFromSorted(radixArr);
            AssertTrue(freqs.Count > 0, "Частотный список не пустой");
            var aliceEntry = freqs.FirstOrDefault(f => f.Word == "alice");
            AssertTrue(aliceEntry != null && aliceEntry.Count == 3, $"Слово 'alice' встретилось 3 раза (факт: {aliceEntry?.Count})");

            // 5. Проверка реального времени бенчмарка до 2 000 000 слов (словарь из нескольких тысяч слов)
            Console.WriteLine($"[INFO] Размер словаря TextGenerator: {TextGenerator.DictionarySize:N0} уникальных слов");
            int[] sizes = { 1000, 10000, 100000, 500000, 1000000, 2000000 };
            foreach (int sz in sizes)
            {
                string txt = TextGenerator.GenerateText(sz);
                string[] t = txt.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var q = (string[])t.Clone();
                var r = (string[])t.Clone();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                StringQuickSort.Sort(q);
                sw.Stop();
                double qMs = sw.Elapsed.TotalMilliseconds;
                sw.Restart();
                MsdRadixSort.Sort(r);
                sw.Stop();
                double rMs = sw.Elapsed.TotalMilliseconds;
                AssertEqual(q, r, $"Bench_{sz}");
                Console.WriteLine($"[BENCH] N={sz,7} | QuickSort={qMs,8:F2} ms | MsdRadixSort={rMs,8:F2} ms | Faster={(rMs < qMs ? "MSD RadixSort" : "QuickSort")}");
            }

            Console.WriteLine("[OK] StringQuickSort, MsdRadixSort (ASCII + кириллица) и частотный анализ работают с высокой точностью.");
        }

        private static void AssertEqual<T>(T[] expected, T[] actual, string name)
        {
            if (expected.Length != actual.Length)
            {
                throw new Exception($"[{name}] Несовпадение длины: ожидалось {expected.Length}, получено {actual.Length}");
            }
            for (int i = 0; i < expected.Length; i++)
            {
                if (!Equals(expected[i], actual[i]))
                {
                    throw new Exception($"[{name}] Ошибка на позиции [{i}]: ожидалось '{expected[i]}', получено '{actual[i]}'");
                }
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception($"[ПРОВАЛ АССЕРТА]: {message}");
            }
        }
    }
}
