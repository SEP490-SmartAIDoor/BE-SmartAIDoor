namespace BusinessLogicLayer.ServiceContracts;

public interface INotificationService
{
    Task CheckSubscriptionExpirationsAsync();
}