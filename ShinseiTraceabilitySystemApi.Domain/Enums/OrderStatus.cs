namespace ShinseiTraceabilitySystemApi.Domain.Enums;

public static class OrderStatus
{
    public const string Created = "CREATED";
    public const string MaterialFeeding = "MATERIAL_FEEDING";
    public const string Partial = "PARTIAL";
    public const string SmtRegister = "SMT_REGISTER";
    public const string SmtCompleted = "SMT_COMPLETED";
    public const string AssyRegister = "ASSY_REGISTER";
    public const string AssyFinish = "ASSY_FINISH";
    public const string OrderDelivered = "DELIVERED";
}
