using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;


public class GoalService
{
    private readonly SQLManager<Goal> _goalDb;
    private readonly SQLManager<GoalTask> _taskDb;

  
    public GoalService()
    {
        var baseFolder = Path.Combine(Directory.GetCurrentDirectory(), "App_Data");
        if (!Directory.Exists(baseFolder)) Directory.CreateDirectory(baseFolder);

        var goalPath = Path.Combine(baseFolder, "goals");
        var taskPath = Path.Combine(baseFolder, "goaltasks");

        _goalDb = new SQLManager<Goal>(goalPath);
        _taskDb = new SQLManager<GoalTask>(taskPath);
    }


   
    public Goal CreateGoal(Goal goal)
    {
        if (goal == null) throw new ArgumentNullException(nameof(goal));
        if (goal.StartDate == default) goal.StartDate = DateTime.UtcNow.Date;
        if (goal.EndDate == default) goal.EndDate = goal.StartDate.AddDays(7);

     
        goal.CreatedAt = DateTime.UtcNow;
        goal.UpdatedAt = DateTime.UtcNow;

        _goalDb.InsertOrReplace(goal);


        var saved = FindGoalByUnique(goal.UserId, goal.Name, goal.CreatedAt);
        if (saved == null)
        {

            var all = _goalDb.GetAll();
            saved = all.OrderByDescending(g => g.CreatedAt).FirstOrDefault(g => g.UserId == goal.UserId && g.Name == goal.Name);
        }

        if (saved == null) throw new InvalidOperationException("Failed to create goal.");

        EnsureTasksForGoal(saved);

        return saved;
    }
    public void UpdateGoal(Goal goal)
    {
        if (goal == null) throw new ArgumentNullException(nameof(goal));
        goal.UpdatedAt = DateTime.UtcNow;
        _goalDb.InsertOrReplace(goal);

        EnsureTasksForGoal(goal);
    }

    public void DeleteGoal(int goalId)
    {
        var tasks = _taskDb.GetAll().Where(t => t.GoalId == goalId).ToList();
        foreach (var t in tasks) _taskDb.DeleteByPk(t.Id);

        _goalDb.DeleteByPk(goalId);
    }
    public Goal GetGoal(int id)
    {
        return _goalDb.GetByPk(id);
    }
    public List<Goal> GetGoalsForUser(string userId)
    {
        return _goalDb.GetAll().Where(g => g.UserId == userId).OrderBy(g => g.StartDate).ToList();
    }
    public List<GoalTask> GetTasksForGoal(int goalId)
    {
        return _taskDb.GetAll().Where(t => t.GoalId == goalId).OrderBy(t => t.WeekIndex).ToList();
    }

    public GoalTask ToggleTaskCompleted(int taskId, bool completed)
    {
        var t = _taskDb.GetByPk(taskId);
        if (t == null) throw new InvalidOperationException("Task not found.");

        t.IsCompleted = completed;
        t.CompletedAt = completed ? DateTime.UtcNow : (DateTime?)null;
        _taskDb.InsertOrReplace(t);
        return t;
    }

    public double CalculateProgressPercent(int goalId)
    {
        var tasks = GetTasksForGoal(goalId);
        if (tasks.Count == 0) return 0.0;
        var completed = tasks.Count(t => t.IsCompleted);
        return (double)completed / tasks.Count * 100.0;
    }

    public List<GoalSummary> GetGoalSummariesForUser(string userId)
    {
        var goals = GetGoalsForUser(userId);
        var list = new List<GoalSummary>();
        foreach (var g in goals)
        {
            var tasks = GetTasksForGoal(g.Id);
            var completed = tasks.Count(t => t.IsCompleted);
            var total = tasks.Count;
            var progress = total == 0 ? 0.0 : (double)completed / total * 100.0;

            var now = DateTime.UtcNow.Date;
            var end = g.EndDate.Date;
            var daysRemaining = (end - now).TotalDays;
            var weeksRemaining = daysRemaining > 0 ? Math.Ceiling(daysRemaining / 7.0) : 0.0;
            var totalWeeks = g.NumberOfWeeks > 0 ? g.NumberOfWeeks : ComputeWeeksFromDates(g.StartDate, g.EndDate);

            list.Add(new GoalSummary
            {
                Goal = g,
                Tasks = tasks,
                ProgressPercent = Math.Round(progress, 2),
                CompletedTasks = completed,
                TotalTasks = total,
                WeeksRemaining = (int)Math.Max(0, weeksRemaining),
                TotalWeeks = Math.Max(0, totalWeeks),
                DaysRemaining = Math.Max(0, (int)Math.Ceiling(daysRemaining))
            });
        }
        return list;
    }

 
    public void EnsureTasksForGoal(Goal goal)
    {
        if (goal == null) throw new ArgumentNullException(nameof(goal));
        // refresh goal from DB (to ensure we have Id)
        var stored = _goalDb.GetAll().FirstOrDefault(g => g.Id == goal.Id);
        if (stored == null) stored = goal;

        var desiredWeeks = stored.NumberOfWeeks > 0 ? stored.NumberOfWeeks : ComputeWeeksFromDates(stored.StartDate, stored.EndDate);
        if (desiredWeeks < 0) desiredWeeks = 0;

        var existing = GetTasksForGoal(stored.Id);
        // if existing tasks > desired, remove the excess (delete last ones)
        if (existing.Count > desiredWeeks)
        {
            var toDelete = existing.Skip(desiredWeeks).ToList();
            foreach (var d in toDelete) _taskDb.DeleteByPk(d.Id);
            existing = GetTasksForGoal(stored.Id); // refresh
        }

        // If fewer, add tasks
        if (existing.Count < desiredWeeks)
        {
            var nextIndex = existing.Count + 1;
            for (int i = nextIndex; i <= desiredWeeks; i++)
            {
                var taskName = string.IsNullOrWhiteSpace(stored.WeeklyTaskTemplate) ? $"Week {i} task" : ReplaceWeekPlaceholder(stored.WeeklyTaskTemplate, i);
                var t = new GoalTask
                {
                    GoalId = stored.Id,
                    WeekIndex = i,
                    Name = taskName,
                    IsCompleted = false,
                    CreatedAt = DateTime.UtcNow
                };
                _taskDb.InsertOrReplace(t);
            }
        }


    }

    private string ReplaceWeekPlaceholder(string template, int weekIndex)
    {
        if (string.IsNullOrEmpty(template)) return $"Week {weekIndex}";
        return template.Replace("{week}", weekIndex.ToString());
    }

    private int ComputeWeeksFromDates(DateTime start, DateTime end)
    {
        var days = (end.Date - start.Date).TotalDays;
        if (days <= 0) return 0;
        return (int)Math.Ceiling(days / 7.0);
    }

    private Goal FindGoalByUnique(string userId, string name, DateTime createdAt)
    {
        // best-effort find
        return _goalDb.GetAll().FirstOrDefault(g => g.UserId == userId && g.Name == name && g.CreatedAt == createdAt);
    }

    public static readonly Dictionary<string, double> RecommendedReductionsTonnes = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
    {
        // transport
        ["live car-free"] = 2.0,
        ["electric car"] = 2.0,
        ["change to hybrid"] = 0.9,
        ["public transport"] = 0.9,
        ["less flights"] = 0.7,

        // diet / food
        ["vegan"] = 0.9,
        ["vegetarian"] = 0.55,
        ["organic food"] = 0.4,
        ["regional local food"] = 0.4,
        ["less processed food/alcohol"] = 0.2,
        ["low carbon meals"] = 0.4,
        ["consume seasonal fresh food"] = 0.25,
        ["less animal products"] = 0.2,

        // housing / energy
        ["renewable electricity"] = 1.45,
        ["heat pump"] = 0.8,
        ["produce renewable electricity"] = 1.2,
        ["co-housing"] = 0.2,
        ["passive house"] = 0.5
    };

}

public class GoalSummary
{
    public Goal Goal { get; set; }
    public List<GoalTask> Tasks { get; set; } = new List<GoalTask>();
    public double ProgressPercent { get; set; }
    public int CompletedTasks { get; set; }
    public int TotalTasks { get; set; }
    public int DaysRemaining { get; set; }
    public int WeeksRemaining { get; set; }
    public int TotalWeeks { get; set; }
}

