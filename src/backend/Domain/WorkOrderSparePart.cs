namespace Mms.Api.Domain;

public sealed class WorkOrderSparePart
{
    private WorkOrderSparePart() { }

    public int WorkOrderId { get; private set; }
    public int SparePartId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    public static WorkOrderSparePart Create(int workOrderId, SparePart part, int quantity)
    {
        if (workOrderId <= 0 || quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        return new WorkOrderSparePart
        {
            WorkOrderId = workOrderId,
            SparePartId = part.SparePartId,
            Quantity = quantity,
            UnitPrice = part.UnitPrice
        };
    }
}
