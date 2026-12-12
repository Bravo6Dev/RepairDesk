namespace RepairDesk.Business;

/// <summary>A violated business rule. <see cref="Exception.Message"/> is Arabic and safe to show to the user.</summary>
public class BusinessRuleException(string arabicMessage) : Exception(arabicMessage)
{
}
