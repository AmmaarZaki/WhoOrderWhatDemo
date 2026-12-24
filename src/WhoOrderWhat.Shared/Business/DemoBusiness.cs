namespace WhoOrderWhat.Shared.Business;

/// <summary>The fictional bakery every workspace belongs to; it is the seller on invoices.</summary>
public sealed record DemoBusiness(string Name, string Address, string Email, string PhoneNumber)
{
    // The .example domain and 020 7946 0xxx numbers are reserved for fiction.
    public static readonly DemoBusiness Bakery = new(
        "Demo Bakery",
        "12 Example Lane, London",
        "hello@demobakery.example",
        "020 7946 0123");
}
