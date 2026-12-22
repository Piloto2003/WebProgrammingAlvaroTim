using System.ComponentModel.DataAnnotations;

namespace MyHotels.Data.Entities;

public class Address
{
    public int Id { get; set; }

    [StringLength(150)]
    public string? Street { get; set; }

    [StringLength(100)]
    public string? Locality { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(20)]
    public string? PostalCode { get; set; }

    [StringLength(100)]
    public string? Country { get; set; }
}
