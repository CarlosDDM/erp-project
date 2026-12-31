namespace Erp.Application.DTOs.Requests;

public sealed record AddressRequest(
    string Street,
    string Number,
    string? Complement,
    string District,
    string City,
    string CityIbgeCode,
    string State,
    string ZipCode
);
