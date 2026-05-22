namespace Project.Domain.Enums;

public static class CalibrationRoles
{
    public const string Preparer = "Preparer";
    public const string Checker = "Checker";
    public const string Approver = "Approver";
    public static readonly string[] All = [Preparer, Checker, Approver];
}

public static class CalibrationTypes
{
    public const string Internal = "Internal";
    public const string External = "External";
    public static readonly string[] All = [Internal, External];
}

public static class CalibrationPhases
{
    public const string Plan = "Plan";
    public const string Actual = "Actual";
}

public static class CalibrationStatuses
{
    public const string Draft = "Draft";
    public const string Ongoing = "Ongoing";
    public const string Pending = "Pending";
    public const string Prepared = "Prepared";
    public const string Checked = "Checked";
    public const string Approved = "Approved";
    public const string Locked = "Locked";
}

public static class EquipmentStatuses
{
    public const string Active = "Active";
    public const string OutOfService = "Out Of Service";
    public const string Scrap = "Scrap";
    public static readonly string[] All = [Active, OutOfService, Scrap];
}

public static class OverdueDateHandlingModes
{
    public const string UseActualResultDate = "Use Actual Result Date";
    public const string UsePersistedNextCalibDate = "Use Persisted Next Calib Date";
    public static readonly string[] All = [UseActualResultDate, UsePersistedNextCalibDate];
}
