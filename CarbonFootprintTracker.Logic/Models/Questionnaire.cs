// Models/QuestionnaireModels.cs
using System;
using System.Collections.Generic;
using SQLite;
using System.Text.Json;

public enum HousingType { FamilyHome, Apartment }
public enum HousingSizeRange
{
    LessThan500,
    From500To1000,
    From1000To1500,
    From1500To2000,
    GreaterThan2000
}
public enum RenewableShare
{
    None,    // 0%
    Some,    // 1-49%
    Most,    // 50-99%
    All      // 100%
}
public enum DietType { Meat, Omnivore, Vegetarian, Vegan }

public class CarInfo
{
    public bool UsesCar { get; set; }
    public bool IsElectric { get; set; }
    public double AnnualMiles { get; set; } = 0.0;
    public double FuelEconomyMpg { get; set; } = 0.0;
}

public class QuestionnaireInput
{
    public HousingType HousingType { get; set; } = HousingType.FamilyHome;
    public HousingSizeRange HousingSize { get; set; } = HousingSizeRange.LessThan500;
    public RenewableShare RenewableShare { get; set; } = RenewableShare.None;
    public int NumberOfResidents { get; set; } = 1;
    public DietType Diet { get; set; } = DietType.Meat;
    public double BusMilesPerWeek { get; set; } = 800; 
    public CarInfo Car { get; set; } = new CarInfo();
    public double FlightMilesPerYear { get; set; } = 1000; 
}

public class QuestionnaireResponse
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int UserId { get; set; }           
    public string InputJson { get; set; }      
    public double ResultTonnes { get; set; }    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public QuestionnaireInput GetInput() => JsonSerializer.Deserialize<QuestionnaireInput>(InputJson);
}
