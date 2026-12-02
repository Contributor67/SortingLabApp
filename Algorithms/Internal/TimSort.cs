using System;
using System.Collections.Generic;
using System.Linq;
using SortingLabApp.Models;

namespace SortingLabApp.Algorithms.Internal
{
    /// <summary>
    /// Сортировка Тимсорт (Tim Sort).
    /// </summary>
    public static class TimSort
    {
        private static int CalculateMinRun(int n)
        {
            if (n <= 16) return Math.Max(3, n / 2);
            return Math.Clamp(n / 4, 4, 8);
        }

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

            int minRun = CalculateMinRun(n);

            steps.Add(SortStep.CreateSnapshot(
                stepNum++, arr, ids, -1, -1, -1, StepActionType.None,
                $"Начинаем Тимсорт! Рассчитали базовый размер серии minrun = {minRun}. " +
                $"Алгоритм сначала разобьет массив на удобные блоки по {minRun} элементов и отсортирует их вставками, " +
                $"а затем аккуратно сольет блоки вместе.",
                $"Инициализация Тимсорт: n = {n}, minrun = {minRun}", comps, swaps));

            // Фаза 1: Сортировка каждого блока minRun простыми вставками
            for (int start = 0; start < n; start += minRun)
            {
                int end = Math.Min(start + minRun - 1, n - 1);

                steps.Add(SortStep.CreateSnapshot(
                    stepNum++, arr, ids, start, end, -1, StepActionType.Run,
                    $"Берем блок элементов от позиции [{start}] до [{end}] и сортируем его быстрыми вставками.",
                    $"Сортировка блока [{start}..{end}] вставками",
                    comps, swaps, sortedIndices, rangeStart: start, rangeEnd: end));

                for (int i = start + 1; i <= end; i++)
                {
                    int key = arr[i];
                    int j = i - 1;

                    steps.Add(SortStep.CreateSnapshot(
                        stepNum++, arr, ids, i, -1, -1, StepActionType.Assign,
                        $"Выбираем карточку с числом {key} на позиции [{i}] и ищем для нее место слева в текущем блоке.",
                        $"Вставка: берем ключ arr[{i}] = {key}",
                        comps, swaps, sortedIndices, rangeStart: start, rangeEnd: end));

                    while (j >= start)
                    {
                        comps++;
                        bool needSwap = arr[j] > arr[j + 1];

                        string cmpMsg = $"Сравниваем ключ {arr[j + 1]} на позиции [{j + 1}] с числом {arr[j]} на позиции [{j}].";
                        if (needSwap)
                        {
                            cmpMsg += $" Так как {arr[j]} > {arr[j + 1]}, меняем их местами — сдвигаем {arr[j + 1]} левее.";
                        }
                        else
                        {
                            cmpMsg += $" Число {arr[j]} <= {arr[j + 1]}. Место для {arr[j + 1]} найдено на позиции [{j + 1}].";
                        }

                        steps.Add(SortStep.CreateSnapshot(
                            stepNum++, arr, ids, j, j + 1, -1, StepActionType.Compare,
                            cmpMsg,
                            $"Сравнение: arr[{j}] = {arr[j]} с arr[{j + 1}] = {arr[j + 1]}",
                            comps, swaps, sortedIndices, rangeStart: start, rangeEnd: end));

                        if (!needSwap) break;

                        swaps++;
                        (arr[j + 1], arr[j]) = (arr[j], arr[j + 1]);
                        (ids[j + 1], ids[j]) = (ids[j], ids[j + 1]);

                        steps.Add(SortStep.CreateSnapshot(
                            stepNum++, arr, ids, j, j + 1, -1, StepActionType.Swap,
                            $"Переместили {arr[j]} на позицию [{j}], а {arr[j + 1]} подвинулось вправо на [{j + 1}].",
                            $"Обмен при вставке: arr[{j}] <-> arr[{j + 1}]",
                            comps, swaps, sortedIndices, rangeStart: start, rangeEnd: end));

                        j--;
                    }
                }
            }

            // Фаза 2: Слияние отсортированных блоков (без дублирования ID элементов)
            for (int size = minRun; size < n; size *= 2)
            {
                steps.Add(SortStep.CreateSnapshot(
                    stepNum++, arr, ids, -1, -1, -1, StepActionType.Gap,
                    $"Фаза слияния: объединяем соседние отсортированные блоки размером {size} в блоки размером {size * 2}.",
                    $"Слияние блоков размером {size}", comps, swaps, sortedIndices));

                for (int left = 0; left < n; left += 2 * size)
                {
                    int mid = left + size - 1;
                    int right = Math.Min(left + 2 * size - 1, n - 1);

                    if (mid >= right) continue;

                    steps.Add(SortStep.CreateSnapshot(
                        stepNum++, arr, ids, left, right, mid, StepActionType.Run,
                        $"Сливаем два соседних упорядоченных блока: [{left}..{mid}] и [{mid + 1}..{right}].",
                        $"Слияние диапазонов [{left}..{mid}] и [{mid + 1}..{right}]",
                        comps, swaps, sortedIndices, rangeStart: left, rangeEnd: right));

                    int pL = left;
                    int pR = mid + 1;

                    while (pL < pR && pR <= right)
                    {
                        comps++;
                        int valL = arr[pL];
                        int valR = arr[pR];
                        var mergeProcessed = Enumerable.Range(left, pL - left);

                        bool takeLeft = valL <= valR;
                        steps.Add(SortStep.CreateSnapshot(
                            stepNum++, arr, ids, pL, pR, -1, StepActionType.Compare,
                            takeLeft
                                ? $"Сравниваем головы блоков: [{pL}] ({valL}) и [{pR}] ({valR}). Число {valL} <= {valR}, оно уже стоит на своем месте [{pL}]!"
                                : $"Сравниваем головы блоков: [{pL}] ({valL}) и [{pR}] ({valR}). Число {valR} меньше — переносим его на позицию [{pL}]!",
                            $"Слияние (сравнение): arr[{pL}]={valL} vs arr[{pR}]={valR}",
                            comps, swaps, sortedIndices, processed: mergeProcessed, rangeStart: left, rangeEnd: right));

                        if (takeLeft)
                        {
                            pL++;
                        }
                        else
                        {
                            int moveVal = arr[pR];
                            int moveId = ids[pR];
                            for (int shift = pR; shift > pL; shift--)
                            {
                                arr[shift] = arr[shift - 1];
                                ids[shift] = ids[shift - 1];
                            }
                            arr[pL] = moveVal;
                            ids[pL] = moveId;
                            swaps++;

                            steps.Add(SortStep.CreateSnapshot(
                                stepNum++, arr, ids, pL, pR, -1, StepActionType.Swap,
                                $"Вставили {moveVal} на позицию [{pL}], а оставшуюся часть левого блока сдвинули на 1 шаг вправо.",
                                $"Слияние (перенос): {moveVal} из [{pR}] ➔ [{pL}]",
                                comps, swaps, sortedIndices, processed: mergeProcessed, rangeStart: left, rangeEnd: right));

                            pL++;
                            pR++;
                        }
                    }
                }
            }

            for (int k = 0; k < n; k++) sortedIndices.Add(k);

            steps.Add(SortStep.CreateSnapshot(
                stepNum++, arr, ids, -1, -1, -1, StepActionType.Completed,
                "Успех! Тимсорт завершил работу. Все блоки слились в единый полностью упорядоченный массив!",
                $"Сортировка завершена. Всего сравнений: {comps}, перестановок/записей: {swaps}", comps, swaps, sortedIndices));

            return steps;
        }
    }
}
