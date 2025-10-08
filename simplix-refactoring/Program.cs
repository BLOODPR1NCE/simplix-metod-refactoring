using System;
using System.Linq;

namespace LinearProgramming
{
    public enum OptimizationType
    {
        Maximize,
        Minimize
    }

    public class SimplexSolver
    {
        public static Solution Solve(double[] objectiveFunction, double[,] constraints, OptimizationType type)
        {
            ValidateInput(objectiveFunction, constraints);

            int variableCount = objectiveFunction.Length;
            int constraintCount = constraints.GetLength(0);

            var table = InitializeTable(objectiveFunction, constraints, type, variableCount, constraintCount);

            while (HasNegativeInObjectiveRow(table, constraintCount, variableCount + constraintCount))
            {
                int pivotColumn = FindPivotColumn(table, constraintCount, variableCount + constraintCount);
                int pivotRow = FindPivotRow(table, constraintCount, variableCount + constraintCount, pivotColumn);

                if (pivotRow == -1)
                {
                    throw new UnboundedSolutionException("Задача не имеет ограниченного решения");
                }

                PerformPivotOperation(table, constraintCount, variableCount + constraintCount + 1, pivotRow, pivotColumn);
            }

            return ExtractSolution(table, objectiveFunction.Length, constraintCount, type);
        }

        private static void ValidateInput(double[] objectiveFunction, double[,] constraints)
        {
            if (objectiveFunction == null)
                throw new ArgumentNullException(nameof(objectiveFunction), "Целевая функция не может быть null");

            if (constraints == null)
                throw new ArgumentNullException(nameof(constraints), "Матрица ограничений не может быть null");

            int variableCount = objectiveFunction.Length;
            int constraintCount = constraints.GetLength(0);

            for (int i = 0; i < constraintCount; i++)
            {
                if (constraints.GetLength(1) != variableCount + 1)
                {
                    throw new ArgumentException(
                        $"Несоответствие размеров входных данных. Ожидается {variableCount + 1} столбцов в ограничениях");
                }
            }
        }

        private static double[,] InitializeTable(double[] objectiveFunction, double[,] constraints,
            OptimizationType type, int variableCount, int constraintCount)
        {
            int totalColumns = variableCount + constraintCount + 1;
            var table = new double[constraintCount + 1, totalColumns];

            // Инициализация ограничений и переменных
            for (int i = 0; i < constraintCount; i++)
            {
                for (int j = 0; j < variableCount; j++)
                {
                    table[i, j] = constraints[i, j];
                }

                table[i, variableCount + i] = 1;
                table[i, totalColumns - 1] = constraints[i, variableCount];
            }

            // Инициализация целевой функции
            for (int j = 0; j < variableCount; j++)
            {
                table[constraintCount, j] = type == OptimizationType.Maximize
                    ? -objectiveFunction[j]
                    : objectiveFunction[j];
            }

            return table;
        }

        private static bool HasNegativeInObjectiveRow(double[,] table, int constraintCount, int lastColumnIndex)
        {
            for (int j = 0; j < lastColumnIndex; j++)
            {
                if (table[constraintCount, j] < 0)
                    return true;
            }
            return false;
        }

        private static int FindPivotColumn(double[,] table, int constraintCount, int lastColumnIndex)
        {
            int pivotColumn = -1;
            double minValue = 0;

            for (int j = 0; j < lastColumnIndex; j++)
            {
                if (table[constraintCount, j] < minValue)
                {
                    minValue = table[constraintCount, j];
                    pivotColumn = j;
                }
            }

            return pivotColumn;
        }

        private static int FindPivotRow(double[,] table, int constraintCount, int lastColumnIndex, int pivotColumn)
        {
            int pivotRow = -1;
            double minRatio = double.MaxValue;

            for (int i = 0; i < constraintCount; i++)
            {
                if (table[i, pivotColumn] > 0)
                {
                    double ratio = table[i, lastColumnIndex] / table[i, pivotColumn];
                    if (ratio < minRatio)
                    {
                        minRatio = ratio;
                        pivotRow = i;
                    }
                }
            }

            return pivotRow;
        }

        private static void PerformPivotOperation(double[,] table, int rowCount, int columnCount,
            int pivotRow, int pivotColumn)
        {
            double pivotElement = table[pivotRow, pivotColumn];

            // Нормализация pivot-строки
            for (int j = 0; j < columnCount; j++)
            {
                table[pivotRow, j] /= pivotElement;
            }

            // Обновление остальных строк
            for (int i = 0; i < rowCount; i++)
            {
                if (i != pivotRow)
                {
                    double factor = table[i, pivotColumn];
                    for (int j = 0; j < columnCount; j++)
                    {
                        table[i, j] -= table[pivotRow, j] * factor;
                    }
                }
            }
        }

        private static Solution ExtractSolution(double[,] table, int variableCount, int constraintCount, OptimizationType type)
        {
            var solution = new double[variableCount];

            for (int j = 0; j < variableCount; j++)
            {
                solution[j] = FindBasicVariableValue(table, constraintCount, variableCount + constraintCount, j);
            }

            double objectiveValue = table[constraintCount, variableCount + constraintCount];

            return new Solution
            {
                Variables = solution,
                ObjectiveValue = type == OptimizationType.Maximize ? objectiveValue : -objectiveValue,
                OptimizationType = type
            };
        }

        private static double FindBasicVariableValue(double[,] table, int constraintCount, int lastColumnIndex, int variableIndex)
        {
            bool isBasic = false;
            double value = 0;
            int basicRow = -1;

            for (int i = 0; i < constraintCount; i++)
            {
                if (table[i, variableIndex] == 1)
                {
                    if (!isBasic && basicRow == -1)
                    {
                        isBasic = true;
                        basicRow = i;
                        value = table[i, lastColumnIndex];
                    }
                    else
                    {
                        isBasic = false;
                        break;
                    }
                }
                else if (table[i, variableIndex] != 0)
                {
                    isBasic = false;
                    break;
                }
            }

            return isBasic ? value : 0;
        }
    }

    public class Solution
    {
        public double[] Variables { get; set; }
        public double ObjectiveValue { get; set; }
        public OptimizationType OptimizationType { get; set; }

        public void Print()
        {
            string objectiveType = OptimizationType == OptimizationType.Maximize ? "Максимальное" : "Минимальное";
            Console.WriteLine($"{objectiveType} значение целевой функции: {ObjectiveValue:F2}");

            Console.WriteLine("Значения переменных:");
            for (int i = 0; i < Variables.Length; i++)
            {
                Console.WriteLine($"x{i + 1} = {Variables[i]:F2}");
            }
        }
    }

    public class UnboundedSolutionException : Exception
    {
        public UnboundedSolutionException(string message) : base(message)
        {
        }
    }

    internal class Program
    {
        static void Main()
        {
            try
            {
                // Пример задачи максимизации
                double[] objectiveMax = { 3, 4 };
                double[,] constraintsMax = {
                    { 1, 2, 4 },
                    { 1, 1, 3 },
                    { 2, 1, 8 }
                };

                Console.WriteLine("Решение задачи максимизации:");
                var maxSolution = SimplexSolver.Solve(objectiveMax, constraintsMax, OptimizationType.Maximize);
                maxSolution.Print();

                // Пример задачи минимизации
                double[] objectiveMin = { 3, 4 };
                double[,] constraintsMin = {
                    { 1, 2, 4 },
                    { 1, 1, 3 },
                    { 2, 1, 8 }
                };

                Console.WriteLine("\nРешение задачи минимизации:");
                var minSolution = SimplexSolver.Solve(objectiveMin, constraintsMin, OptimizationType.Minimize);
                minSolution.Print();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }
    }
}