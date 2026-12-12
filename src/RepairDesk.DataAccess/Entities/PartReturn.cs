namespace RepairDesk.DataAccess.Entities;

/// <summary>A quantity of a used part to put back into stock when a repair is cancelled.</summary>
public readonly record struct PartReturn(SparePart Part, int Quantity);
