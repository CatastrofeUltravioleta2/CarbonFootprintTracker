using System;
using System.Collections.Generic;

public class FootprintComponent
{
    public string Key { get; set; } = "";
    public double TonnesPerYear { get; set; } = 0.0;
}

public class FootprintResult
{
    public Dictionary<string, FootprintComponent> Components { get; } = new Dictionary<string, FootprintComponent>();

    public double TotalTonnes
    {
        get
        {
            double s = 0.0;
            foreach (var c in Components.Values) s += c.TonnesPerYear;
            return s;
        }
    }
}

public class FootprintCalculator
{
    private const double Baseline = 15.32;

    private const double ApartmentAdj = -0.51;

    private static readonly Dictionary<HousingSizeRange, double> HousingSizeAdj = new()
    {
        { HousingSizeRange.LessThan500, 0.0 },
        { HousingSizeRange.From500To1000, -0.23 },
        { HousingSizeRange.From1000To1500, 0.0 },
        { HousingSizeRange.From1500To2000, 0.99 },
        { HousingSizeRange.GreaterThan2000, 0.99 }
    };

    private static readonly Dictionary<RenewableShare, double> RenewableAdj = new()
    {
        { RenewableShare.None, 0.0 },
        { RenewableShare.Some, -1.39 },
        { RenewableShare.Most, -4.17 },
        { RenewableShare.All, -5.56 }
    };

    private const double PerExtraResident = 2.96;

    private static readonly Dictionary<DietType, double> DietAdj = new()
    {
        { DietType.Meat, 0.0 },
        { DietType.Omnivore, -0.68 },
        { DietType.Vegetarian, -1.76 },
        { DietType.Vegan, -2.29 }
    };

    private const double BusCoeff = 0.003125;

    private const double CarCoeffPerGallonTonnes = 0.009;

    private const double FlightCoeffPerMile = 0.0002;

    public FootprintResult Calculate(QuestionnaireInput inpt)
    {
        var r = new FootprintResult();

        double total = 0.0;

        double housingTypeAdj = 0.0;
        if (inpt.HousingType == HousingType.Apartment) housingTypeAdj = ApartmentAdj;
        r.Components["housing_type"] = new FootprintComponent { Key = "housing_type", TonnesPerYear = housingTypeAdj };
        total += housingTypeAdj;

        var sizeAdj = HousingSizeAdj.ContainsKey(inpt.HousingSize) ? HousingSizeAdj[inpt.HousingSize] : 0.0;
        r.Components["housing_size"] = new FootprintComponent { Key = "housing_size", TonnesPerYear = sizeAdj };
        total += sizeAdj;

        var renewAdj = RenewableAdj.ContainsKey(inpt.RenewableShare) ? RenewableAdj[inpt.RenewableShare] : 0.0;
        r.Components["renewables"] = new FootprintComponent { Key = "renewables", TonnesPerYear = renewAdj };
        total += renewAdj;

        var residentsAdj = (Math.Max(1, inpt.NumberOfResidents) - 1) * PerExtraResident;
        r.Components["residents"] = new FootprintComponent { Key = "residents", TonnesPerYear = residentsAdj };
        total += residentsAdj;

        var dietAdj = DietAdj.ContainsKey(inpt.Diet) ? DietAdj[inpt.Diet] : 0.0;
        r.Components["diet"] = new FootprintComponent { Key = "diet", TonnesPerYear = dietAdj };
        total += dietAdj;

        var busAdj = (inpt.BusMilesPerWeek - 800.0) * BusCoeff;
        r.Components["bus"] = new FootprintComponent { Key = "bus", TonnesPerYear = Math.Round(busAdj, 5) };
        total += busAdj;

        double carAdj = 0.0;
        if (inpt.Car != null && inpt.Car.UsesCar)
        {
            if (inpt.Car.IsElectric)
            {
                carAdj = 0.0;
            }
            else
            {
                var mpg = inpt.Car.FuelEconomyMpg;
                if (mpg <= 0) mpg = 40.0;
                carAdj = (inpt.Car.AnnualMiles / mpg) * CarCoeffPerGallonTonnes;
            }
        }
        r.Components["car"] = new FootprintComponent { Key = "car", TonnesPerYear = Math.Round(carAdj, 5) };
        total += carAdj;

        var flightAdj = (inpt.FlightMilesPerYear - 1000.0) * FlightCoeffPerMile;
        r.Components["flights"] = new FootprintComponent { Key = "flights", TonnesPerYear = Math.Round(flightAdj, 5) };
        total += flightAdj;

        total += Baseline;

        r.Components["total"] = new FootprintComponent { Key = "total", TonnesPerYear = Math.Round(total, 4) };

        return r;
    }
}
