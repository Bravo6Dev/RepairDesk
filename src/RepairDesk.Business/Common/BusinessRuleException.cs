namespace RepairDesk.Business;

/// <summary>A violated business rule. <see cref="Exception.Message"/> is Arabic and safe to show to the user.</summary>
public class BusinessRuleException(string arabicMessage, BusinessRuleCode code = BusinessRuleCode.General) : Exception(arabicMessage)
{
    public BusinessRuleCode Code { get; } = code;
}
