using System;
using System.Collections.Generic;
using System.Linq;
using SortingLabApp.Models;

namespace SortingLabApp.Algorithms.Internal
{
    /// <summary>
    /// Быстрая сортировка по схеме Ломуто со средним опорным элементом (Quick Sort).
    /// </summary>
    public static class QuickSort
    {
        public static List<SortStep> GenerateSteps(int[] sourceArray)
        {
            var steps = new List<SortStep>();
            var arr = (int[])sourceArray.Clone();
            int n = arr.Length;
            int[] ids = Enumerable.Range(0, n).ToArray();

            long comps = 0;
            long swaps = 0;
            int stepNum = 1;
            var sortedIndices = new HashSet<int>();

            steps.Add(SortStep.CreateSnapshot(
                stepNum++, arr, ids, -1, -1, -1, StepActionType.None,
                "Начинаем быструю сортировку (схема Ломуто со средним опорным элементом)! На каждом отрезке ставим опорный элемент в конец, собираем все меньшие элементы слева и ставим опорный точно на своё место.",
                "Инициализация массива", comps, swaps));

            void QuickSortRecursive(int low, int high)
            {
                if (low >= high)
                {
                    if (low == high) sortedIndices.Add(low);
                    return;
                }

                int mid = low + (high - low) / 2;
                int pivotValue = arr[mid];

                steps.Add(SortStep.CreateSnapshot(
                    stepNum++, arr, ids, -1, -1, mid, StepActionType.Pivot,
                    $"В отрезке [{low}..{high}] выбираем средний опорный элемент: {pivotValue} на позиции [{mid}]. Перенесём его в конец [{high}], чтобы просеивать числа слева направо.",
                    $"Выбор pivot: arr[{mid}] = {pivotValue} (диапазон [{low}..{high}])",
                    comps, swaps, sortedIndices, rangeStart: low, rangeEnd: high));

                if (mid != high)
                {
                    swaps++;
                    (arr[mid], arr[high]) = (arr[high], arr[mid]);
                    (ids[mid], ids[high]) = (ids[high], ids[mid]);

                    steps.Add(SortStep.CreateSnapshot(
                        stepNum++, arr, ids, mid, high, high, StepActionType.Swap,
                        $"Переставили опорный элемент {pivotValue} в конец отрезка на позицию [{high}]. Ставим границу малых элементов wall = [{low}].",
                        $"Перенос pivot в конец: arr[{mid}] <-> arr[{high}]",
                        comps, swaps, sortedIndices, beacons: new[] { low }, rangeStart: low, rangeEnd: high));
                }

                int wall = low;

                for (int j = low; j < high; j++)
                {
                    comps++;
                    bool leq = arr[j] <= pivotValue;
                    var processed = Enumerable.Range(low, j - low);
                    var beacons = new[] { wall };

                    string cmpMsg = leq
                        ? $"Сравниваем [{j}] ({arr[j]}) с опорным {pivotValue}. Так как {arr[j]} <= {pivotValue}, отправляем его в левую команду (к границе [{wall}])."
                        : $"Сравниваем [{j}] ({arr[j]}) с опорным {pivotValue}. Так как {arr[j]} > {pivotValue}, оставляем его справа и идём дальше.";

                    steps.Add(SortStep.CreateSnapshot(
                        stepNum++, arr, ids, j, -1, high, StepActionType.Compare,
                        cmpMsg,
                        $"Сравнение: arr[{j}] = {arr[j]} с pivot = {pivotValue} (wall={wall})",
                        comps, swaps, sortedIndices, processed, beacons, low, high));

                    if (leq)
                    {
                        if (wall != j)
                        {
                            swaps++;
                            (arr[wall], arr[j]) = (arr[j], arr[wall]);
                            (ids[wall], ids[j]) = (ids[j], ids[wall]);

                            steps.Add(SortStep.CreateSnapshot(
                                stepNum++, arr, ids, wall, j, high, StepActionType.Swap,
                                $"Меняем местами [{wall}] ({arr[j]}) и [{j}] ({arr[wall]}), сдвигая границу wall на [{wall + 1}].",
                                $"Перестановка: arr[{wall}] <-> arr[{j}]",
                                comps, swaps, sortedIndices, Enumerable.Range(low, j - low + 1), new[] { wall + 1 }, low, high));
                        }
                        wall++;
                    }
                }

                if (wall != high)
                {
                    swaps++;
                    (arr[wall], arr[high]) = (arr[high], arr[wall]);
                    (ids[wall], ids[high]) = (ids[high], ids[wall]);
                    sortedIndices.Add(wall);

                    steps.Add(SortStep.CreateSnapshot(
                        stepNum++, arr, ids, wall, high, wall, StepActionType.Swap,
                        $"Проход завершён! Ставим опорный элемент {pivotValue} с позиции [{high}] на границу [{wall}] — теперь он точно на своём финальном месте!",
                        $"Установка pivot на место: arr[{wall}] <-> arr[{high}]",
                        comps, swaps, sortedIndices, Enumerable.Range(low, high - low + 1), null, low, high));
                }
                else
                {
                    sortedIndices.Add(wall);
                }

                if (wall - 1 == low) sortedIndices.Add(low);
                if (wall + 1 == high) sortedIndices.Add(high);

                string summary = $"Разделение [{low}..{high}] завершено! Опорный элемент {pivotValue} зафиксирован на [{wall}]. " +
                                 (low <= wall - 1 ? $"Левая часть [{low}..{wall - 1}] (<= {pivotValue})" : "Левая часть пуста") +
                                 ", " +
                                 (wall + 1 <= high ? $"правая часть [{wall + 1}..{high}] (> {pivotValue})." : "правая часть пуста.");

                steps.Add(SortStep.CreateSnapshot(
                    stepNum++, arr, ids, -1, -1, -1, StepActionType.Run,
                    summary,
                    $"Итог разбиения: pivot={pivotValue} на [{wall}]",
                    comps, swaps, sortedIndices, Enumerable.Range(low, high - low + 1), null, low, high));

                if (low < wall - 1) QuickSortRecursive(low, wall - 1);
                if (wall + 1 < high) QuickSortRecursive(wall + 1, high);
            }

            QuickSortRecursive(0, n - 1);

            for (int k = 0; k < n; k++) sortedIndices.Add(k);

            steps.Add(SortStep.CreateSnapshot(
                stepNum++, arr, ids, -1, -1, -1, StepActionType.Completed,
                "Превосходно! Быстрая сортировка (Ломуто) завершена. Все элементы выстроены по возрастанию!",
                $"Сортировка завершена. Всего сравнений: {comps}, перестановок: {swaps}", comps, swaps, sortedIndices));

            return steps;
        }
    }
}
