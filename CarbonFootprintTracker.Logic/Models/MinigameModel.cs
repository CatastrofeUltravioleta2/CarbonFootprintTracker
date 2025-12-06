using System;
using SQLite;
public class PlanetState
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string UserId { get; set; }
    public int PointsBalance { get; set; } = 0;

    public int PlanetHealth { get; set; } = 0;

    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

public class GameService
{
    private readonly SQLManager<PlanetState> _planetDb;
    private readonly SQLManager<Goal> _goalDb;
    private readonly SQLManager<GoalTask> _taskDb;

    private const int PlanetMaxHealth = 100;
    private const int DefaultClickPoints = 1;
    private const int MinPointsPerTask = 1;
    private const int PointsMultiplier = 100;


    public static readonly (int Cost, int HealthGain)[] SpendTiers = new (int, int)[]
    {
            (50, 5),
            (200, 25),
            (500, 70)
    };

    public GameService()
    {
        var baseFolder = Path.Combine(Directory.GetCurrentDirectory(), "App_Data");
        if (!Directory.Exists(baseFolder)) Directory.CreateDirectory(baseFolder);

        _planetDb = new SQLManager<PlanetState>(Path.Combine(baseFolder, "planetstate"));
        _goalDb = new SQLManager<Goal>(Path.Combine(baseFolder, "goals"));
        _taskDb = new SQLManager<GoalTask>(Path.Combine(baseFolder, "goaltasks"));
    }
    public PlanetState GetOrCreatePlanetState(string userId)
    {
        var all = _planetDb.GetAll();
        var p = all.FirstOrDefault(x => x.UserId == userId);
        if (p != null) return p;

        p = new PlanetState { UserId = userId, PointsBalance = 0, PlanetHealth = 0, LastUpdated = DateTime.UtcNow };
        _planetDb.InsertOrReplace(p);

        return _planetDb.GetAll().FirstOrDefault(x => x.UserId == userId) ?? p;
    }

    public void AddPoints(string userId, int pointsDelta, string reason = null)
    {
        if (pointsDelta == 0) return;

        var p = GetOrCreatePlanetState(userId);
        p.PointsBalance = Math.Max(0, p.PointsBalance + pointsDelta);
        p.LastUpdated = DateTime.UtcNow;
        _planetDb.InsertOrReplace(p);
    }


    public bool SpendPointsForHealth(string userId, int costPoints, int healthGain)
    {
        var p = GetOrCreatePlanetState(userId);
        if (p.PointsBalance < costPoints) return false;

        p.PointsBalance = Math.Max(0, p.PointsBalance - costPoints);

        p.PlanetHealth = Math.Min(PlanetMaxHealth, p.PlanetHealth + healthGain);
        p.LastUpdated = DateTime.UtcNow;
        _planetDb.InsertOrReplace(p);
        return true;
    }

}
