namespace RepairDesk.Business;

public class BusinessRuleException(string arabicMessage, BusinessRuleCode code = BusinessRuleCode.General) : Exception(arabicMessage)
{
    public BusinessRuleCode Code { get; } = code;
}
