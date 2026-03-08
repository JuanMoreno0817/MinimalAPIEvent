namespace Itm.Booking.Api.DTOs
{
    public record BookingRequestDTO(int EventId, int Tickets, string DiscountCode);
}
