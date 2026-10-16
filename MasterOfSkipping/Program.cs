using System;

const int SemesterDays = 100;

int totalPleasure = 0;

for (int day = 1; day <= SemesterDays; day++)
{
    // Один пирожок в день приносит 1 удовольствие
    totalPleasure += 1;  
}

double averagePleasure = (double)totalPleasure / SemesterDays;

Console.WriteLine($"Общее удовольствие: {totalPleasure}");
Console.WriteLine($"Среднее удовольствие: {averagePleasure}");
