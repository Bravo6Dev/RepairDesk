namespace RepairDesk.Business;

public sealed record TechnicianInput(string FullName, string Phone, string Specialization);

/// <summary>
/// <see cref="AssignedCount"/> is the number of repairs ever assigned to the technician. Active, completed and
/// average-duration figures arrive with the repair lifecycle slices. <see cref="Version"/> is the concurrency token.
/// </summary>
public sealed record TechnicianListItem(int Id, string FullName, string Phone, string Specialization, int AssignedCount, uint Version);

/// <summary><see cref="Version"/> is the row's concurrency token; send it back with the edit or delete.</summary>
public sealed record TechnicianDetail(int Id, string FullName, string Phone, string Specialization, int AssignedCount, uint Version);
