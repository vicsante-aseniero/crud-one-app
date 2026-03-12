namespace Contract.Domain.Entities;

using BuildingBlocks.Common.Models;
using Contract.Domain.Enums;

public class Phone : AuditableEntity
{
    public Guid UserId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "+1";
    public PhoneType Type { get; set; } = PhoneType.Mobile;
    public bool IsPrimary { get; set; }
}
