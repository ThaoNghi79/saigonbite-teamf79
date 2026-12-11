namespace SaigonBite.Domain
{
    public enum OrderStatus
    {
        Pending,
        Accepted,
        Preparing,
        Ready,
        PickedUp,
        Delivered,
        DeliveryFailed,
        Rejected,
        Cancelled
    }

    public enum HubStatus
    {
        Active,
        Closing,
        Archived
    }

    public enum PaymentMethod
    {
        OnlinePayment,
        COD
    }

    public enum PaymentStatus
    {
        Awaiting,
        Paid,
        Failed
    }

    public enum RefundStatus
    {
        None,
        RefundRequired,
        Refunded
    }

    public enum Decision
    {
        Accepted,
        Rejected
    }

    public enum DeliveryOutcome
    {
        Delivered,
        Failed
    }

    public enum UserRole
    {
        Customer,
        KitchenStaff,
        Admin,
        Manager
    }
}
