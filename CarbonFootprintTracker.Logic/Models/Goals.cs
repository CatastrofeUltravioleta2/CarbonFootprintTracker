using System;
using SQLite;


/// <summary>
/// Represents a SMART goal with additional metadata for tracking.
/// </summary>
public class Goal
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    // Ownership (now string-based token)
    public string UserId { get; set; }

    // Basic info
    public string Name { get; set; }                // Friendly name
    public string Description { get; set; }         // Longer description

    // SMART fields (5 text inputs)
    public string Specific { get; set; }
    public string Measurable { get; set; }
    public string Achievable { get; set; }
    public string Relevant { get; set; }
    public string Timebound { get; set; }

    // Time range
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public double ReductionTonnes { get; set; }

    public int NumberOfWeeks { get; set; }
    public string WeeklyTaskTemplate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class GoalTask
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int GoalId { get; set; }

    public int WeekIndex { get; set; }

    public string Name { get; set; }


    public bool IsCompleted { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

