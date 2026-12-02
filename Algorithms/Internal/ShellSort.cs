using System;
using System.Collections.Generic;
using System.Linq;
using SortingLabApp.Models;

namespace SortingLabApp.Algorithms.Internal
{
    /// <summary>
    /// Сортировка методом Шелла (Shell Sort).
    /// </summary>
    public static class ShellSort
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

            steps.Add(SortStep.CreateSnapshot(
                stepNum++, arr, ids, -1, -1, -1, StepActionType.None,
                "Начинаем сортировку Шелла! Алгоритм будет наводить порядок сначала крупными шагами, а потом мелкими.",
                "Инициализация массива", comps, swaps));

            for (int gap = n / 2; gap > 0; gap /= 2)
            {
                steps.Add(SortStep.CreateSnapshot(
                    stepNum++, arr, ids, -1, -1, -1, StepActionType.Gap,
                    gap > 1
                        ? $"Выбираем шаг группировки gap = {gap}. Сортируем подпоследовательности элементов, перешагивая через {gap} позиций."
                        : "Шаг уменьшился до gap = 1! Теперь выполняется финальная сортировка вставками на почти упорядоченном массиве.",
                    $"Установка интервала gap = {gap}", comps, swaps));

                for (int i = gap; i < n; i++)
                {
                    int temp = arr[i];
                    int j = i;

                    HashSet<int> BuildProcessed(int curJ)
                    {
                        var proc = new HashSet<int>();
                        if (gap == 1)
                        {
                            // На финальном проходе (gap = 1) весь уже пройденный префикс [0..i] кроме текущей позиции — бирюзовый
                            for (int p = 0; p <= i; p++)
                            {
                                if (p != curJ) proc.Add(p);
                            }
                            return proc;
                        }

                        for (int prevI = gap; prevI < i; prevI++)
                        {
                            if (prevI % gap == i % gap) continue;
                            for (int p = prevI; p >= 0; p -= gap) proc.Add(p);
                        }
                        for (int k = curJ + gap; k <= i; k += gap) proc.Add(k);
                        return proc;
                    }

                    HashSet<int> BuildChainBeacons(int curJ)
                    {
                        var beacons = new HashSet<int>();
                        if (gap == 1)
                        {
                            // При gap = 1 подсвечиваем маяком только исходную позицию i, откуда взяли элемент, пока он шагает влево
                            if (curJ < i) beacons.Add(i);
                            return beacons;
                        }

                        for (int k = curJ - gap; k >= 0; k -= gap) beacons.Add(k);
                        return beacons;
                    }

                    steps.Add(SortStep.CreateSnapshot(
                        stepNum++, arr, ids, i, -1, -1, StepActionType.Assign,
                        $"Берем элемент на позиции [{i}] со значением {temp}. Будем продвигать его влево в цепочке с шагом {gap}.",
                        $"Выбор элемента для вставки: arr[{i}] = {temp}",
                        comps, swaps, processed: BuildProcessed(j), beacons: BuildChainBeacons(j)));

                    while (j >= gap)
                    {
                        comps++;
                        int compIdx = j - gap;
                        bool needSwap = arr[compIdx] > arr[j];
                        var proc = BuildProcessed(j);
                        var beacons = BuildChainBeacons(j);

                        string cmpMsg = $"Сравниваем элементы на позициях [{compIdx}] (число {arr[compIdx]}) и [{j}] (число {arr[j]}).";
                        if (needSwap)
                        {
                            cmpMsg += $" Так как {arr[compIdx]} > {arr[j]}, меняем их местами (продвигаем {arr[j]} влево на шаг {gap}).";
                        }
                        else
                        {
                            cmpMsg += $" Так как {arr[compIdx]} <= {arr[j]}, порядок в цепочке верный — место для числа {arr[j]} найдено на позиции [{j}]!";
                        }

                        steps.Add(SortStep.CreateSnapshot(
                            stepNum++, arr, ids, compIdx, j, -1, StepActionType.Compare,
                            cmpMsg,
                            $"Сравнение: arr[{compIdx}] = {arr[compIdx]} с arr[{j}] = {arr[j]}",
                            comps, swaps, processed: proc, beacons: beacons));

                        if (!needSwap)
                        {
                            break;
                        }

                        swaps++;
                        (arr[j], arr[compIdx]) = (arr[compIdx], arr[j]);
                        (ids[j], ids[compIdx]) = (ids[compIdx], ids[j]);

                        steps.Add(SortStep.CreateSnapshot(
                            stepNum++, arr, ids, compIdx, j, -1, StepActionType.Swap,
                            $"Переместили {arr[compIdx]} влево на позицию [{compIdx}], а {arr[j]} сдвинули вправо на позицию [{j}].",
                            $"Сдвиг (обмен с шагом {gap}): arr[{compIdx}] <-> arr[{j}]",
                            comps, swaps, processed: proc, beacons: beacons));

                        j -= gap;
                    }
                }
            }

            var allSorted = new HashSet<int>();
            for (int i = 0; i < n; i++) allSorted.Add(i);

            steps.Add(SortStep.CreateSnapshot(
                stepNum++, arr, ids, -1, -1, -1, StepActionType.Completed,
                "Отлично! Сортировка методом Шелла завершена. Все элементы расположены строго по возрастанию!",
                $"Сортировка завершена. Всего сравнений: {comps}, перестановок/записей: {swaps}", comps, swaps, allSorted));

            return steps;
        }
    }
}
