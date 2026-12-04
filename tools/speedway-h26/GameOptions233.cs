namespace SpeedwayHandling;

internal sealed record GameOptions233(bool ExactGeometry = false, bool CompactDrive = false,
    bool BoundedController = false, double NominalStepSeconds = .0025, double RiderAccuracy = 1,
    int ForecastBudget = 360, int SkipReviewEvery = 0, bool QuadraticPads = false);
