namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class RefreshToken : BaseEntity
{
    public string Token { get; set; }
    public string UserId { get; set; }
    public DateTime ExpiryDate { get; set; }
    public bool IsRevoked { get; set; }
}
