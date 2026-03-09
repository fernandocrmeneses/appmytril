namespace Mytril.Identity.Domain.Enums;

public enum OutboxStatusEnum
{
    Pending,
    Processing,
    Processed,
    Failed
}
