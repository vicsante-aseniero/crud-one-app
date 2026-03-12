namespace Contract.Domain.Entities;

using BuildingBlocks.Common.Models;
using Contract.Domain.Enums;

public class Address : AuditableEntity
{
    public Guid UserId { get; set; }
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public AddressType Type { get; set; } = AddressType.Home;
    public bool IsPrimary { get; set; }
}
